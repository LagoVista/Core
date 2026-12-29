using System;
using System.Threading;
using System.Threading.Tasks;

namespace LagoVista.Core.Security
{
    public class SignedRequestValidatorService : ISignedRequestValidatorService
    {
        private readonly ISignedRequestValidationKeyResolver _validationKeyResolver;
        private readonly ISignedRequestPublicKeyRefreshService _publicKeyRefreshService;
        private readonly SignedRequestValidator _validator;
        private readonly ISignedRequestKeyDiagnostics _diagnostics;

        public SignedRequestValidatorService(ISignedRequestValidationKeyResolver validationKeyResolver, ISignedRequestPublicKeyRefreshService publicKeyRefreshService, ISignedRequestKeyDiagnostics diagnostics = null)
        {
            _validationKeyResolver = validationKeyResolver ?? throw new ArgumentNullException(nameof(validationKeyResolver));
            _publicKeyRefreshService = publicKeyRefreshService ?? throw new ArgumentNullException(nameof(publicKeyRefreshService));
            _validator = new SignedRequestValidator();
            _diagnostics = diagnostics;
        }

        public SignedRequestValidationResult ValidateRuntimeInstanceV1(SignedRequestValidationContext context)
        {
            return ValidateRuntime(context, SignedRequestCanonicalProfile.RuntimeInstanceV1);
        }

        public SignedRequestValidationResult ValidateRuntimeInstanceHttpV1(SignedRequestValidationContext context)
        {
            return ValidateRuntime(context, SignedRequestCanonicalProfile.RuntimeInstanceHttpV1);
        }

        public async Task<SignedRequestValidationResult> ValidateServiceHttpV1Async(SignedRequestValidationContext context, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (context.Profile != SignedRequestCanonicalProfile.ServiceHttpV1) throw new InvalidOperationException("ValidateServiceHttpV1Async requires a ServiceHttpV1 validation context.");

            // A request-scoped authoritative resolver can claim a caller namespace.
            // It must never fall back to the shared key set for a claimed caller.
            if (context.AuthoritativeKeyResolver != null)
            {
                var caller = SignedRequestHeaders.GetOptional(context.Headers, SignedRequestHeaders.AppKey);
                if (context.AuthoritativeKeyResolver.HandlesCaller(caller))
                {
                    var keyId = SignedRequestHeaders.GetOptional(context.Headers, SignedRequestHeaders.SigningKeyId);
                    var algorithm = SignedRequestSignatureAlgorithms.Normalize(SignedRequestHeaders.GetOptional(context.Headers, SignedRequestHeaders.SignatureAlgorithm));
                    if (String.IsNullOrWhiteSpace(keyId) || algorithm != SignedRequestSignatureAlgorithms.RsaPssSha256)
                        return SignedRequestValidationResult.FromError("validation_key_not_found", "Authoritative signing key could not be resolved.");

                    cancellationToken.ThrowIfCancellationRequested();
                    var key = await context.AuthoritativeKeyResolver.ResolveAsync(caller, keyId, algorithm, cancellationToken).ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    if (key == null || !String.Equals(key.AppKey, caller, StringComparison.OrdinalIgnoreCase))
                        return SignedRequestValidationResult.FromError("validation_key_not_found", "Authoritative signing key could not be resolved.");

                    return _validator.Validate(CreateContext(context, SignedRequestCanonicalProfile.ServiceHttpV1,
                        new SingleRequestKeyResolver(caller, keyId, algorithm, key)));
                }
            }

            // Authoritative per-request and runtime paths do not use the shared cache.
            var freshness = _publicKeyRefreshService as ISignedRequestPublicKeyCacheFreshness;
            if (freshness != null && !freshness.IsFresh)
            {
                await _publicKeyRefreshService.RefreshAsync(cancellationToken).ConfigureAwait(false);
                if (!freshness.IsFresh)
                    return SharedCacheUnavailable(freshness);
            }

            var serviceContext = CreateContext(context, SignedRequestCanonicalProfile.ServiceHttpV1, _validationKeyResolver);
            var result = _validator.Validate(serviceContext);
            if (result.Successful || !String.Equals(result.ErrorCode, "validation_key_not_found", StringComparison.OrdinalIgnoreCase))
            {
                return result;
            }

            _diagnostics?.Write("validation-key-miss", "shared signing key not found");
            var refresh = await _publicKeyRefreshService.RefreshAsync(cancellationToken).ConfigureAwait(false);
            _diagnostics?.Write(refresh.Successful ? "key-refresh-succeeded" : "key-refresh-failed",
                refresh.Successful ? "refresh succeeded" : "refresh unavailable");
            if (freshness != null && !freshness.IsFresh)
                return SharedCacheUnavailable(freshness);

            serviceContext = CreateContext(context, SignedRequestCanonicalProfile.ServiceHttpV1, _validationKeyResolver);
            var retry = _validator.Validate(serviceContext);
            _diagnostics?.Write("key-validation-retry", $"success={retry.Successful} errorCode={retry.ErrorCode}");
            return retry;
        }

        private SignedRequestValidationResult SharedCacheUnavailable(ISignedRequestPublicKeyCacheFreshness freshness)
        {
            var age = freshness.SuccessfulRefreshAge;
            _diagnostics?.Write("public-key-cache-validation", age.HasValue ? "status=stale" : "status=unavailable");
            return SignedRequestValidationResult.FromError("public_key_cache_unavailable", "Shared signing keys are unavailable or stale.");
        }

        private sealed class SingleRequestKeyResolver : ISignedRequestValidationKeyResolver
        {
            private readonly string _caller, _keyId, _algorithm;
            private readonly SignedRequestValidationKey _key;

            public SingleRequestKeyResolver(string caller, string keyId, string algorithm, SignedRequestValidationKey key)
            {
                _caller = caller;
                _keyId = keyId;
                _algorithm = algorithm;
                _key = key;
            }

            public SignedRequestValidationKey Resolve(string appKey, string keyId, string algorithm)
            {
                return String.Equals(appKey, _caller, StringComparison.OrdinalIgnoreCase) &&
                    String.Equals(keyId, _keyId, StringComparison.OrdinalIgnoreCase) &&
                    String.Equals(algorithm, _algorithm, StringComparison.OrdinalIgnoreCase) ? _key : null;
            }
        }

        private SignedRequestValidationResult ValidateRuntime(SignedRequestValidationContext context, SignedRequestCanonicalProfile profile)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (context.Profile != profile) throw new InvalidOperationException($"Runtime validation requires a {profile} validation context.");

            var runtimeContext = CreateContext(context, profile, null);
            return _validator.Validate(runtimeContext);
        }

        private static SignedRequestValidationContext CreateContext(SignedRequestValidationContext source, SignedRequestCanonicalProfile profile, ISignedRequestValidationKeyResolver validationKeyResolver)
        {
            return new SignedRequestValidationContext
            {
                Profile = profile,
                Headers = source.Headers,
                Key1 = source.Key1,
                Key2 = source.Key2,
                ValidationKeyResolver = validationKeyResolver,
                Method = source.Method,
                PathAndQuery = source.PathAndQuery,
                BodySha256 = source.BodySha256,
                MaxClockSkew = source.MaxClockSkew,
                ValidateTimestamp = source.ValidateTimestamp
            };
        }
    }
}
