using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NuciAPI.Middleware.Security;
using NuciAPI.Middleware.UnitTests.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class ReplayProtectionMiddlewareCacheTests
    {
        [Test]
        public async Task GivenAcceptedRequest_WhenInvokeAsync_ThenCachesNonceForAllowedSkew()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext("/orders");

            await middleware.InvokeAsync(context);

            string expectedKey = $"nonce:{context.Request.Headers[NuciApiHeaderNames.ClientId]}:{context.Request.Headers[NuciApiHeaderNames.RequestId]}:/orders";
            RecordingMemoryCache.CacheEntrySnapshot entry = cache.GetEntry(expectedKey);
            Assert.Multiple(() =>
            {
                Assert.That(entry.Value, Is.True);
                Assert.That(entry.AbsoluteExpirationRelativeToNow, Is.EqualTo(TimeSpan.FromMinutes(5)));
            });
        }

        [Test]
        public async Task GivenAcceptedRequest_WhenInvokeAsync_ThenNonceKeyIncludesPath()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext("/invoices");

            await middleware.InvokeAsync(context);

            Assert.That(cache.Entries, Has.Count.EqualTo(1));
            Assert.That(cache.Entries.Keys, Has.Some.EndsWith("/invoices"));
        }

        [Test]
        public void GivenTimestampJustInsidePositiveSkewBoundary_WhenInvokeAsync_ThenDoesNotThrow()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext(
                "/orders",
                timestamp: DateTimeOffset.UtcNow.AddMinutes(-4).AddSeconds(-30));

            Assert.DoesNotThrowAsync(() => middleware.InvokeAsync(context));
        }

        [Test]
        public void GivenTimestampJustBeyondPositiveSkewBoundary_WhenInvokeAsync_ThenThrowsBadHttpRequestException()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext(
                "/orders",
                timestamp: DateTimeOffset.UtcNow.AddMinutes(-5).AddSeconds(-10));

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void GivenTimestampJustBeyondNegativeSkewBoundary_WhenInvokeAsync_ThenThrowsBadHttpRequestException()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext(
                "/orders",
                timestamp: DateTimeOffset.UtcNow.AddMinutes(5).AddSeconds(10));

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void GivenExpiredTimestamp_WhenInvokeAsync_ThenDoesNotRecordNonce()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext(
                "/orders",
                timestamp: DateTimeOffset.UtcNow.AddHours(-1));

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
            Assert.That(cache.Entries, Is.Empty);
        }

        [Test]
        public void GivenMalformedTimestamp_WhenInvokeAsync_ThenThrowsFormatException()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => Task.CompletedTask, cache);
            DefaultHttpContext context = CreateContext("/orders", rawTimestamp: "not-a-timestamp");

            Assert.ThrowsAsync<FormatException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void GivenThrowingNextDelegate_WhenInvokeAsync_ThenNonceRemainsCached()
        {
            RecordingMemoryCache cache = new();
            ReplayProtectionMiddleware middleware = new(_ => throw new InvalidOperationException("downstream"), cache);
            DefaultHttpContext context = CreateContext("/orders");

            Assert.ThrowsAsync<InvalidOperationException>(async () => await middleware.InvokeAsync(context));
            Assert.That(cache.Entries, Has.Count.EqualTo(1));
        }

        private static DefaultHttpContext CreateContext(
            string path,
            DateTimeOffset? timestamp = null,
            string? rawTimestamp = null)
        {
            DefaultHttpContext context = new();
            context.Request.Path = path;
            context.Request.Headers[NuciApiHeaderNames.ClientId] = "client-123";
            context.Request.Headers[NuciApiHeaderNames.RequestId] = Guid.NewGuid().ToString().ToUpperInvariant();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = rawTimestamp ?? (timestamp ?? DateTimeOffset.UtcNow).ToString("O");

            return context;
        }
    }
}