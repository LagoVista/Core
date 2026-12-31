using LagoVista.Core.Security;
using Newtonsoft.Json;
using NUnit.Framework;
using System;
using System.Security.Cryptography;

namespace LagoVista.Core.Tests.Security.SignedRequests
{
    [TestFixture]
    public class VerifiedAppDefinitionTests
    {
        [TestCase("web", "web", "dev", "dev")]
        [TestCase("api", "api", "dev", "dev-api")]
        [TestCase("web", "web", "live", "live-web")]
        [TestCase("dev", null, null, null)]
        public void MetadataComesFromVerifiedKey(string caller, string definition, string deployment, string published)
        {
            using var rsa = RSA.Create();
            using var other = RSA.Create();
            rsa.KeySize = 2048;
            other.KeySize = 2048;
            var publicKey = SignedRequestRsaXmlSerializer.ToXmlString(rsa.ExportParameters(false), false);
            var entry = new SignedRequestPublicKeyEntry
            {
                AppKey = definition ?? caller, KeyId = "signing-key", PublicKeyMaterial = publicKey,
                AppDefinitionKey = definition, SourceDeploymentKey = deployment, PublishedAppKey = published,
                SourceEnvironment = "dev"
            };
            // A legacy response has no definition or source-deployment properties.
            if (definition == null)
                entry = JsonConvert.DeserializeObject<SignedRequestPublicKeyEntry>(
                    JsonConvert.SerializeObject(new { AppKey = caller, KeyId = "signing-key",
                        PublicKeyMaterial = publicKey }));
            var resolver = new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet
            {
                Keys = new[] { entry, new SignedRequestPublicKeyEntry
                {
                    AppKey = "other-web", KeyId = "other-key", AppDefinitionKey = "web",
                    SourceDeploymentKey = "live",
                    PublicKeyMaterial = SignedRequestRsaXmlSerializer.ToXmlString(other.ExportParameters(false), false)
                } }
            });
            SignedRequestValidationResult Validate(string app, string key, RSA signer, bool tamper = false)
            {
                var headers = new SignedRequestHeaderBuilder().BuildHeaders(new SignedRequestHeaderBuildContext
                {
                    Profile = SignedRequestCanonicalProfile.ServiceHttpV1, AppKey = app,
                    RequestId = "59B328E9E6D249999BA864CE153B5F5E", DateUtc = DateTimeOffset.UtcNow,
                    Version = "1", SigningKeyId = key, Method = "POST", PathAndQuery = "/test",
                    PrivateKeyMaterial = SignedRequestRsaXmlSerializer.ToXmlString(signer.ExportParameters(true), true),
                    Body = new byte[] { 1 }
                });
                return new SignedRequestValidator().Validate(new SignedRequestValidationContext
                {
                    Profile = SignedRequestCanonicalProfile.ServiceHttpV1, Headers = headers,
                    Method = "POST", PathAndQuery = tamper ? "/changed" : "/test",
                    ValidationKeyResolver = resolver
                });
            }
            var valid = Validate(caller, "signing-key", rsa);
            Assert.That(valid.Successful, Is.True, valid.ErrorMessage);
            Assert.That(valid.AppDefinitionKey, Is.EqualTo(definition));
            Assert.That(valid.SourceDeploymentKey, Is.EqualTo(deployment));
            Assert.That(valid.PublishedAppKey, Is.EqualTo(published));
            if (published != null && published != caller)
                Assert.That(Validate(published, "signing-key", rsa).Successful, Is.False);
            foreach (var denied in new[] {
                Validate(caller, "signing-key", other),
                Validate("unknown", "signing-key", rsa),
                Validate((definition ?? caller) + "-other", "signing-key", rsa),
                Validate("other-web", "signing-key", rsa),
                Validate("other-web", "other-key", rsa),
                Validate(caller, "signing-key", rsa, true) })
            {
                Assert.That(denied.Successful, Is.False);
                Assert.That(denied.AppDefinitionKey, Is.Null);
                Assert.That(denied.SourceDeploymentKey, Is.Null);
                Assert.That(denied.PublishedAppKey, Is.Null);
            }
        }
    }
}
