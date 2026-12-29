using LagoVista.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace LagoVista.Core.Security
{
    public sealed class SignedRequestPublicKeyRefreshWorker : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;

        public SignedRequestPublicKeyRefreshWorker(IServiceProvider services)
            : this(services, Task.Delay) { }

        public SignedRequestPublicKeyRefreshWorker(IServiceProvider services, Func<TimeSpan, CancellationToken, Task> delay)
        {
            _services = services;
            _delay = delay;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Never block host startup on Config Server or resolve its dependencies in the constructor.
            await Task.Yield();
            var cadence = TimeSpan.FromSeconds(60 + new Random(Guid.NewGuid().GetHashCode()).Next(-5, 6));
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var settings = _services.GetService<IConfigServerClientSettings>();
                    if (settings == null || String.IsNullOrWhiteSpace(settings.PublicKeySetUrl))
                        return;

                    var refresh = _services.GetRequiredService<ISignedRequestPublicKeyRefreshService>();
                    await refresh.RefreshAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception)
                {
                    _services.GetService<ISignedRequestKeyDiagnostics>()?.Write("public-key-cache-worker", "status=unavailable");
                }

                try
                {
                    await _delay(cadence, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    public static class SignedRequestPublicKeyCacheRegistration
    {
        public static void AddSharedSignedRequestPublicKeyCache(this IServiceCollection services)
        {
            services.TryAddSingleton<SignedRequestPublicKeySetResolver>(sp => new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet()));
            services.TryAddSingleton<ISignedRequestPublicKeySetStore>(sp => sp.GetRequiredService<SignedRequestPublicKeySetResolver>());
            services.TryAddSingleton<ISignedRequestValidationKeyResolver>(sp => sp.GetRequiredService<SignedRequestPublicKeySetResolver>());
            services.TryAddSingleton<ISignedRequestPublicKeySetClient, SignedRequestPublicKeySetHttpClient>();
            services.TryAddSingleton<ISignedRequestPublicKeyRefreshService, SignedRequestPublicKeyRefreshService>();
            services.TryAddSingleton<ISignedRequestValidatorService, SignedRequestValidatorService>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, SignedRequestPublicKeyRefreshWorker>());
        }
    }
}
