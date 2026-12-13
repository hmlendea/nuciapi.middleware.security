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
    public sealed class GeolocationWhitelistMiddlewareCacheTests
    {
        [Test]
        public async Task GivenPermittedLookup_WhenInvokeAsync_ThenCachesPermittedDecisionForConfiguredDuration()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.60", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = "RO" });
            RecordingMemoryCache cache = new();
            GeolocationWhitelistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    LookupCacheDuration = TimeSpan.FromMinutes(8),
                });

            await middleware.InvokeAsync(CreateContext("198.51.100.60"));

            RecordingMemoryCache.CacheEntrySnapshot entry = cache.GetEntry("nuciapi.middleware.geolocation-whitelist:198.51.100.60");
            Assert.Multiple(() =>
            {
                Assert.That(entry.Value, Is.True);
                Assert.That(entry.AbsoluteExpirationRelativeToNow, Is.EqualTo(TimeSpan.FromMinutes(8)));
            });
        }

        [Test]
        public async Task GivenForbiddenLookup_WhenInvokeAsync_ThenCachesForbiddenDecision()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.61", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = "IS" });
            RecordingMemoryCache cache = new();
            GeolocationWhitelistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] });

            await middleware.InvokeAsync(CreateContext("198.51.100.61"));

            Assert.That(
                cache.GetEntry("nuciapi.middleware.geolocation-whitelist:198.51.100.61").Value,
                Is.False);
        }

        [Test]
        public async Task GivenFailedLookup_WhenInvokeAsync_ThenDoesNotCacheDecision()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.62", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            RecordingMemoryCache cache = new();
            GeolocationWhitelistMiddleware middleware = new(
                _ => Task.CompletedTask,
                lookup.Object,
                cache,
                new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] });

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
