using System;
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
        public async Task Given_UnsuccessfulLookup_When_InvokeAsync_Then_ReturnsForbiddenByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.43");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_UnsuccessfulLookupAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.43");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_CachedForbiddenCountry_When_InvokeAsync_Then_DoesNotLookupAgain()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });

            await middleware.InvokeAsync(CreateContext("198.51.100.50"));
            await middleware.InvokeAsync(CreateContext("198.51.100.50"));

            lookup.Verify(value => value.GetGeolocation("198.51.100.50", default), Times.Once);
        }

        [Test]
        public async Task Given_NullCountryCode_When_InvokeAsync_Then_ReturnsForbiddenByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.51", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = null! });
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.51");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_EmptyCountryCodeAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.52", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = string.Empty });
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.52");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_NullLookupResultAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.53", default))
                .ReturnsAsync((GeolocationResult)null!);
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.53");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_LookupThrowsHttpRequestException_When_InvokeAsync_Then_ReturnsForbiddenByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.54", default))
                .ThrowsAsync(new System.Net.Http.HttpRequestException("boom"));
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.54");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_LookupThrowsInvalidOperationExceptionAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.55", default))
                .ThrowsAsync(new System.InvalidOperationException("boom"));
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.55");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public async Task Given_MissingClientIpAddress_When_InvokeAsync_Then_ReturnsForbidden(string? forwardedFor)
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = new();

            if (forwardedFor is not null)
            {
                context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            }

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_LowercasePermittedCodeConfiguration_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            bool wasInvoked = false;
            GeolocationWhitelistMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                lookup.Object,
                new MemoryCache(new MemoryCacheOptions()),
                new GeolocationWhitelistSettings { PermittedCountryCodes = ["ro"] });

            await middleware.InvokeAsync(CreateContext("198.51.100.56"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_NonPermittedCountry_When_InvokeAsync_Then_DoesNotInvokeNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            bool wasInvoked = false;
            GeolocationWhitelistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.57"));

            Assert.That(wasInvoked, Is.False);
        }

        [Test]
        public void Given_NullGeolocationLookup_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => CreateMiddleware(null!, () => { }),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullMemoryCache_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationWhitelistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("RO").Object,
                    null!,
                    new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] }),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullSettings_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationWhitelistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("RO").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    null!),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullPermittedCountryCodes_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationWhitelistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("RO").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationWhitelistSettings { PermittedCountryCodes = null! }),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullNextDelegate_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationWhitelistMiddleware(
                    null!,
                    CreateLookup("RO").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] }),
                Throws.ArgumentNullException);

        [Test]
        [TestCase(0)]
        [TestCase(-1)]
        public void Given_NonPositiveLookupCacheDuration_When_ConstructingMiddleware_Then_ThrowsArgumentOutOfRangeException(int seconds)
            => Assert.That(
                () => new GeolocationWhitelistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("RO").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationWhitelistSettings
                    {
                        PermittedCountryCodes = ["RO"],
                        LookupCacheDuration = TimeSpan.FromSeconds(seconds),
                    }),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());

        private static GeolocationWhitelistMiddleware CreateMiddleware(
            IGeolocationLookup lookup,
            Action nextAction)
            => CreateMiddleware(
                lookup,
                nextAction,
                new GeolocationWhitelistSettings { PermittedCountryCodes = ["RO"] });

        private static GeolocationWhitelistMiddleware CreateMiddleware(
            IGeolocationLookup lookup,
            Action nextAction,
            GeolocationWhitelistSettings settings)
            => new(
                _ =>
                {
                    nextAction();
                    return Task.CompletedTask;
                },
                lookup,
                new MemoryCache(new MemoryCacheOptions()),
                settings);

        private static GeolocationWhitelistSettings CreateBlockingOnFailureSettings()
            => new()
            {
                PermittedCountryCodes = ["RO"],
                AreRequestsPermittedWhenLookupFails = false,
            };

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