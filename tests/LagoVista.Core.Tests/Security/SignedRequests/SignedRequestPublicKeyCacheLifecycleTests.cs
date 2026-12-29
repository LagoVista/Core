using LagoVista.Core.Interfaces;
using LagoVista.Core.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LagoVista.Core.Tests.Security.SignedRequests
{
    [TestFixture]
    public class SignedRequestPublicKeyCacheLifecycleTests
    {
        private sealed class Client : ISignedRequestPublicKeySetClient
        {
            public int Calls;
            public Func<CancellationToken, Task<SignedRequestPublicKeySet>> Fetch;
            public Task<SignedRequestPublicKeySet> FetchAsync(CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref Calls);
                return Fetch(cancellationToken);
            }
        }

        private sealed class Settings : IConfigServerClientSettings
        {
            public string PublicKeySetUrl => "https://config.example";
            public string AppKey => "receiver";
            public string Environment => "dev";
            public string AuthorizationToken => "";
        }

        private static SignedRequestPublicKeySet Set(string metadata, bool includeKey = true)
        {
            var set = new SignedRequestPublicKeySet { Version = metadata };
            if (includeKey)
                set.Keys.Add(new SignedRequestPublicKeyEntry { AppKey = "caller", KeyId = "key", AppDefinitionKey = metadata, SourceDeploymentKey = metadata });
            return set;
        }

        [Test]
        public async Task RefreshReplacesKnownMetadataAndRemovedKeysAndNeverExtendsFreshnessOnFailure()
        {
            var now = TimeSpan.Zero;
            var client = new Client { Fetch = _ => Task.FromResult(Set("initial")) };
            var store = new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet());
            var cache = new SignedRequestPublicKeyRefreshService(client, store, null, () => now);
            Assert.That(cache.IsFresh, Is.False);
            Assert.That(cache.SuccessfulRefreshAge, Is.Null);
            Assert.That((await cache.RefreshAsync(CancellationToken.None)).Successful, Is.True);
            Assert.That(cache.IsFresh, Is.True);
            Assert.That(store.Resolve("caller", "key", SignedRequestSignatureAlgorithms.RsaPssSha256).AppDefinitionKey, Is.EqualTo("initial"));

            now += TimeSpan.FromMinutes(1);
            client.Fetch = _ => Task.FromResult(Set("updated"));
            await cache.RefreshAsync(CancellationToken.None);
            Assert.That(store.Resolve("caller", "key", SignedRequestSignatureAlgorithms.RsaPssSha256).SourceDeploymentKey, Is.EqualTo("updated"));

            now += TimeSpan.FromMinutes(1);
            client.Fetch = _ => Task.FromResult(Set("removed", false));
            await cache.RefreshAsync(CancellationToken.None);
            Assert.That(store.Resolve("caller", "key", SignedRequestSignatureAlgorithms.RsaPssSha256), Is.Null);

            now += TimeSpan.FromMinutes(9);
            client.Fetch = _ => Task.FromException<SignedRequestPublicKeySet>(new InvalidOperationException("sensitive example"));
            var failure = await cache.RefreshAsync(CancellationToken.None);
            Assert.That(failure.Successful, Is.False);
            Assert.That(failure.ErrorMessage, Does.Not.Contain("sensitive"));
            Assert.That(cache.SuccessfulRefreshAge, Is.EqualTo(TimeSpan.FromMinutes(9)));
            Assert.That(cache.IsFresh, Is.True);
            now += TimeSpan.FromMinutes(1);
            Assert.That(cache.IsFresh, Is.False);
            client.Fetch = _ => Task.FromResult(Set("recovered"));
            await cache.RefreshAsync(CancellationToken.None);
            Assert.That(cache.IsFresh, Is.True);
            Assert.That(store.Current.Version, Is.EqualTo("recovered"));
        }

        [Test]
        public async Task ConcurrentRefreshesCoalesceAndCooldownBoundsDistinctMisses()
        {
            var now = TimeSpan.Zero;
            var gate = new TaskCompletionSource<SignedRequestPublicKeySet>(TaskCreationOptions.RunContinuationsAsynchronously);
            var client = new Client { Fetch = _ => gate.Task };
            var store = new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet());
            var cache = new SignedRequestPublicKeyRefreshService(client, store, null, () => now);
            var calls = Enumerable.Range(0, 30).Select(_ => cache.RefreshAsync(CancellationToken.None)).ToArray();
            Assert.That(client.Calls, Is.EqualTo(1));
            gate.SetResult(Set("initial"));
            await Task.WhenAll(calls);
            Assert.That(client.Calls, Is.EqualTo(1));
            await cache.RefreshAsync(CancellationToken.None);
            Assert.That(client.Calls, Is.EqualTo(1));
            now += SignedRequestPublicKeyRefreshService.MinimumRefreshInterval;
            await cache.RefreshAsync(CancellationToken.None);
            Assert.That(client.Calls, Is.EqualTo(2));
        }

        [Test]
        public void CancellationDoesNotPopulateOrExtendCache()
        {
            var client = new Client { Fetch = token => { token.ThrowIfCancellationRequested(); throw new OperationCanceledException(); } };
            var store = new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet());
            var cache = new SignedRequestPublicKeyRefreshService(client, store);
            using (var cancellation = new CancellationTokenSource())
            {
                client.Fetch = _ => { cancellation.Cancel(); return Task.FromResult(Set("cancelled")); };
                Assert.ThrowsAsync<OperationCanceledException>(async () => await cache.RefreshAsync(cancellation.Token));
                Assert.That(cache.SuccessfulRefreshAge, Is.Null);
                Assert.That(store.Current.Keys, Is.Empty);
            }
        }

        [Test]
        public async Task WorkerFetchesInitiallyAndPeriodicallyAndStopsWithCancellation()
        {
            var now = TimeSpan.Zero;
            var client = new Client { Fetch = _ => Task.FromResult(Set("initial")) };
            var store = new SignedRequestPublicKeySetResolver(new SignedRequestPublicKeySet());
            var cache = new SignedRequestPublicKeyRefreshService(client, store, null, () => now);
            var services = new ServiceCollection();
            services.AddSingleton<IConfigServerClientSettings>(new Settings());
            services.AddSingleton<ISignedRequestPublicKeyRefreshService>(cache);
            services.AddSharedSignedRequestPublicKeyCache();
            services.AddSharedSignedRequestPublicKeyCache();
            using (var provider = services.BuildServiceProvider())
            {
                Assert.That(provider.GetServices<IHostedService>().OfType<SignedRequestPublicKeyRefreshWorker>().Count(), Is.EqualTo(1));
                var first = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var next = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var periodic = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                int delays = 0;
                using (var worker = new SignedRequestPublicKeyRefreshWorker(provider, async (duration, token) =>
                {
                    Assert.That(duration.TotalSeconds, Is.InRange(55, 65));
                    if (Interlocked.Increment(ref delays) == 1)
                    {
                        first.TrySetResult(true);
                        await next.Task;
                        now += duration;
                        client.Fetch = _ => Task.FromResult(Set("periodic"));
                    }
                    else
                    {
                        periodic.TrySetResult(true);
                        await Task.Delay(Timeout.Infinite, token);
                    }
                }))
                {
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    {
                        await worker.StartAsync(timeout.Token);
                        Assert.That(await Task.WhenAny(first.Task, Task.Delay(5000)), Is.SameAs(first.Task));
                        Assert.That(store.Current.Version, Is.EqualTo("initial"));
                        next.TrySetResult(true);
                        Assert.That(await Task.WhenAny(periodic.Task, Task.Delay(5000)), Is.SameAs(periodic.Task));
                        Assert.That(store.Current.Version, Is.EqualTo("periodic"));
                        await worker.StopAsync(timeout.Token);
                        Assert.That(client.Calls, Is.EqualTo(2));
                    }
                }
            }
        }
    }
}
