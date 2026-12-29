using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace LagoVista.Core.Security
{
    public interface ISignedRequestPublicKeyCacheFreshness
    {
        TimeSpan? SuccessfulRefreshAge { get; }
        bool IsFresh { get; }
    }

    public class SignedRequestPublicKeyRefreshService : ISignedRequestPublicKeyRefreshService, ISignedRequestPublicKeyCacheFreshness
    {
        public static readonly TimeSpan MaximumCacheAge = TimeSpan.FromMinutes(10);
        public static readonly TimeSpan MinimumRefreshInterval = TimeSpan.FromSeconds(5);

        private readonly ISignedRequestPublicKeySetClient _client;
        private readonly ISignedRequestPublicKeySetStore _store;
        private readonly ISignedRequestKeyDiagnostics _diagnostics;
        private readonly Func<TimeSpan> _elapsed;
        private readonly SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);
        private long _lastSuccessTicks = -1;
        private TimeSpan _lastAttempt;
        private SignedRequestPublicKeyRefreshResult _lastResult;

        public SignedRequestPublicKeyRefreshService(ISignedRequestPublicKeySetClient client, ISignedRequestPublicKeySetStore store)
            : this(client, store, null) { }

        public SignedRequestPublicKeyRefreshService(ISignedRequestPublicKeySetClient client, ISignedRequestPublicKeySetStore store,
            ISignedRequestKeyDiagnostics diagnostics)
            : this(client, store, diagnostics, null) { }

        public SignedRequestPublicKeyRefreshService(ISignedRequestPublicKeySetClient client, ISignedRequestPublicKeySetStore store,
            ISignedRequestKeyDiagnostics diagnostics, Func<TimeSpan> elapsed)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _diagnostics = diagnostics;
            var clock = Stopwatch.StartNew();
            _elapsed = elapsed ?? (() => clock.Elapsed);
        }

        public TimeSpan? SuccessfulRefreshAge
        {
            get
            {
                var last = Interlocked.Read(ref _lastSuccessTicks);
                return last < 0 ? (TimeSpan?)null : _elapsed() - TimeSpan.FromTicks(last);
            }
        }

        public bool IsFresh
        {
            get
            {
                var age = SuccessfulRefreshAge;
                return age.HasValue && age.Value >= TimeSpan.Zero && age.Value < MaximumCacheAge;
            }
        }

        public async Task<SignedRequestPublicKeyRefreshResult> RefreshAsync(CancellationToken cancellationToken)
        {
            await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                // A single global cooldown also bounds traffic from distinct unknown callers.
                if (_lastResult != null && _elapsed() - _lastAttempt < MinimumRefreshInterval)
                    return _lastResult;

                try
                {
                    var keySet = await _client.FetchAsync(cancellationToken).ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    _store.Update(keySet);
                    Interlocked.Exchange(ref _lastSuccessTicks, _elapsed().Ticks);
                    _lastResult = SignedRequestPublicKeyRefreshResult.Success(keySet.Version);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    _lastResult = SignedRequestPublicKeyRefreshResult.FromError("public_key_refresh_cancelled", "Public key refresh cancelled.");
                    throw;
                }
                catch (Exception)
                {
                    _lastResult = SignedRequestPublicKeyRefreshResult.FromError("public_key_refresh_failed", "Public key refresh failed.");
                }
                finally
                {
                    _lastAttempt = _elapsed();
                }

                var age = SuccessfulRefreshAge;
                _diagnostics?.Write("public-key-cache-refresh",
                    $"success={_lastResult.Successful} status={(IsFresh ? "fresh" : age.HasValue ? "stale" : "unavailable")} ageSeconds={(age.HasValue ? age.Value.TotalSeconds.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) : "unknown")}");
                return _lastResult;
            }
            finally
            {
                _refreshLock.Release();
            }
        }
    }
}
