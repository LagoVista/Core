using System;

namespace LagoVista.Core.Security
{
    public class SignedRequestValidationKey
    {
        public string AppKey { get; set; }
        // Authoritative metadata from the published app, not the signed request.
        public string AppDefinitionKey { get; set; }
        public string PublishedAppKey { get; set; }
        public string SourceDeploymentKey { get; set; }
        public string KeyId { get; set; }
        public string Algorithm { get; set; }
        public string KeyMaterialFormat { get; set; }
        public string PublicKeyMaterial { get; set; }
        public string Status { get; set; }

        public bool MatchesCaller(string callerId)
        {
            return !String.IsNullOrWhiteSpace(callerId) &&
                String.Equals(AppKey, callerId, StringComparison.OrdinalIgnoreCase);
        }

        public SignedRequestValidationKey()
        {
            AppKey = String.Empty;
            KeyId = String.Empty;
            Algorithm = SignedRequestSignatureAlgorithms.RsaPssSha256;
            KeyMaterialFormat = SignedRequestKeyMaterialFormats.RsaXml;
            PublicKeyMaterial = String.Empty;
            Status = SignedRequestValidationKeyStatuses.Active;
        }
    }
}
