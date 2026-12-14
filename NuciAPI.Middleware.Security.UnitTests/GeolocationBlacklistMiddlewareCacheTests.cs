using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Moq;
using NuciAPI.Middleware.Security;
using NuciAPI.Middleware.UnitTests.Security;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class GeolocationBlacklistMiddlewareCacheTests
    {
        [Test]
        public async Task GivenNotBlockedLookup_WhenInvokeAsync_ThenCachesNotBlockedDecisionForConfiguredDuration()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.60", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = "RO" });
            RecordingMemoryCache cache = new();
            GeolocationBlacklistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    LookupCacheDuration = TimeSpan.FromMinutes(8),
                });

            await middleware.InvokeAsync(CreateContext("198.51.100.60"));

            RecordingMemoryCache.CacheEntrySnapshot entry = cache.GetEntry("nuciapi.middleware.geolocation-blacklist:198.51.100.60");
            Assert.Multiple(() =>
            {
                Assert.That(entry.Value, Is.False);
                Assert.That(entry.AbsoluteExpirationRelativeToNow, Is.EqualTo(TimeSpan.FromMinutes(8)));
            });
        }

        [Test]
        public async Task GivenBlockedLookup_WhenInvokeAsync_ThenCachesBlockedDecision()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.61", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = "IS" });
            RecordingMemoryCache cache = new();
            GeolocationBlacklistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationBlacklistSettings { BlockedCountryCodes = ["IS"] });

            await middleware.InvokeAsync(CreateContext("198.51.100.61"));

            Assert.That(
                cache.GetEntry("nuciapi.middleware.geolocation-blacklist:198.51.100.61").Value,
                Is.True);
        }

        [Test]
        public async Task GivenFailedLookup_WhenInvokeAsync_ThenDoesNotCacheDecision()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.62", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            RecordingMemoryCache cache = new();
            GeolocationBlacklistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationBlacklistSettings { BlockedCountryCodes = ["IS"] });

            await middleware.InvokeAsync(CreateContext("198.51.100.62"));

            Assert.That(cache.Entries, Is.Empty);
        }

        private static DefaultHttpContext CreateContext(string ipAddress)
        {
            DefaultHttpContext context = new();
            context.Request.Headers["X-Forwarded-For"] = ipAddress;
            return context;
        }
    }
}