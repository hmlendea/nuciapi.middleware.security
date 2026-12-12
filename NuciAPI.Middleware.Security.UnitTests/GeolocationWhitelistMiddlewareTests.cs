using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using NuciAPI.Middleware.Security;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class GeolocationWhitelistMiddlewareTests
    {
        [Test]
        public async Task Given_PermittedCountry_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            bool wasInvoked = false;
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.40"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_NonPermittedCountry_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.41");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_CachedCountryDecision_When_InvokeAsync_Then_DoesNotLookupAgain()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });

            await middleware.InvokeAsync(CreateContext("198.51.100.42"));
            await middleware.InvokeAsync(CreateContext("198.51.100.42"));

            lookup.Verify(value => value.GetGeolocation("198.51.100.42", default), Times.Once);
        }

        [Test]
        public async Task Given_UnsuccessfulLookup_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.43");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        private static GeolocationWhitelistMiddleware CreateMiddleware(
            IGeolocationLookup lookup,
            System.Action nextAction)
            => new(
                _ =>
                {
                    nextAction();
                    return Task.CompletedTask;
                },
                lookup,
                new MemoryCache(new MemoryCacheOptions()),
                new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] });

        private static Mock<IGeolocationLookup> CreateLookup(string countryCode)
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation(It.IsAny<string>(), default))
                .ReturnsAsync(new GeolocationResult
                {
                    Status = "success",
                    CountryCode = countryCode,
                });

            return lookup;
        }

        private static DefaultHttpContext CreateContext(string ipAddress)
        {
            DefaultHttpContext context = new();
            context.Request.Headers["X-Forwarded-For"] = ipAddress;
            return context;
        }
    }
}