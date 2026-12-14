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
    public sealed class GeolocationBlacklistMiddlewareTests
    {
        [Test]
        public async Task Given_NonBlockedCountry_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.40"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_BlockedCountry_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });
            DefaultHttpContext context = CreateContext("198.51.100.41");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_CachedCountryDecision_When_InvokeAsync_Then_DoesNotLookupAgain()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });

            await middleware.InvokeAsync(CreateContext("198.51.100.42"));
            await middleware.InvokeAsync(CreateContext("198.51.100.42"));

            lookup.Verify(value => value.GetGeolocation("198.51.100.42", default), Times.Once);
        }

        [Test]
        public async Task Given_UnsuccessfulLookup_When_InvokeAsync_Then_InvokesNextDelegateByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.43"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_UnsuccessfulLookupAndPermittingOnFailure_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => wasInvoked = true,
                CreatePermittingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.43");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
        }

        [Test]
        public async Task Given_UnsuccessfulLookupAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.43", default))
                .ReturnsAsync(new GeolocationResult { Status = "fail" });
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.43");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_CachedBlockedCountry_When_InvokeAsync_Then_DoesNotLookupAgain()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => { });

            await middleware.InvokeAsync(CreateContext("198.51.100.50"));
            await middleware.InvokeAsync(CreateContext("198.51.100.50"));

            lookup.Verify(value => value.GetGeolocation("198.51.100.50", default), Times.Once);
        }

        [Test]
        public async Task Given_NullCountryCode_When_InvokeAsync_Then_InvokesNextDelegateByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.51", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = null! });
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.51"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_EmptyCountryCodeAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.52", default))
                .ReturnsAsync(new GeolocationResult { Status = "success", CountryCode = string.Empty });
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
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
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = CreateContext("198.51.100.53");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_LookupThrowsHttpRequestException_When_InvokeAsync_Then_InvokesNextDelegateByDefault()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.54", default))
                .ThrowsAsync(new System.Net.Http.HttpRequestException("boom"));
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

            await middleware.InvokeAsync(CreateContext("198.51.100.54"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_LookupThrowsInvalidOperationExceptionAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = new();
            lookup.Setup(value => value.GetGeolocation("198.51.100.55", default))
                .ThrowsAsync(new System.InvalidOperationException("boom"));
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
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
        public async Task Given_MissingClientIpAddress_When_InvokeAsync_Then_InvokesNextDelegateByDefault(string? forwardedFor)
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);
            DefaultHttpContext context = new();

            if (forwardedFor is not null)
            {
                context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            }

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_MissingClientIpAddressAndBlockingOnFailure_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("RO");
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(
                lookup.Object,
                () => { },
                CreateBlockingOnFailureSettings());
            DefaultHttpContext context = new();

            context.Request.Headers["X-Forwarded-For"] = "   ";

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_LowercaseBlockedCodeConfiguration_When_InvokeAsync_Then_ReturnsForbidden()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            GeolocationBlacklistMiddleware middleware = new(
                _ =>
                {
                    return Task.CompletedTask;
                },
                lookup.Object,
                new MemoryCache(new MemoryCacheOptions()),
                new GeolocationBlacklistSettings { BlockedCountryCodes = ["is"] });
            DefaultHttpContext context = CreateContext("198.51.100.56");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_BlockedCountry_When_InvokeAsync_Then_DoesNotInvokeNextDelegate()
        {
            Mock<IGeolocationLookup> lookup = CreateLookup("IS");
            bool wasInvoked = false;
            GeolocationBlacklistMiddleware middleware = CreateMiddleware(lookup.Object, () => wasInvoked = true);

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
                () => new GeolocationBlacklistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("IS").Object,
                    null!,
                    new GeolocationBlacklistSettings { BlockedCountryCodes = ["IS"] }),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullSettings_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationBlacklistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("IS").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    null!),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullBlockedCountryCodes_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationBlacklistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("IS").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationBlacklistSettings { BlockedCountryCodes = null! }),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullNextDelegate_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new GeolocationBlacklistMiddleware(
                    null!,
                    CreateLookup("IS").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationBlacklistSettings { BlockedCountryCodes = ["IS"] }),
                Throws.ArgumentNullException);

        [Test]
        [TestCase(0)]
        [TestCase(-1)]
        public void Given_NonPositiveLookupCacheDuration_When_ConstructingMiddleware_Then_ThrowsArgumentOutOfRangeException(int seconds)
            => Assert.That(
                () => new GeolocationBlacklistMiddleware(
                    _ => Task.CompletedTask,
                    CreateLookup("IS").Object,
                    new MemoryCache(new MemoryCacheOptions()),
                    new GeolocationBlacklistSettings
                    {
                        BlockedCountryCodes = ["IS"],
                        LookupCacheDuration = TimeSpan.FromSeconds(seconds),
                    }),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());

        private static GeolocationBlacklistMiddleware CreateMiddleware(
            IGeolocationLookup lookup,
            Action nextAction)
            => CreateMiddleware(
                lookup,
                nextAction,
                new GeolocationBlacklistSettings { BlockedCountryCodes = ["IS"] });

        private static GeolocationBlacklistMiddleware CreateMiddleware(
            IGeolocationLookup lookup,
            Action nextAction,
            GeolocationBlacklistSettings settings)
            => new(
                _ =>
                {
                    nextAction();
                    return Task.CompletedTask;
                },
                lookup,
                new MemoryCache(new MemoryCacheOptions()),
                settings);

        private static GeolocationBlacklistSettings CreateBlockingOnFailureSettings()
            => new()
            {
                BlockedCountryCodes = ["IS"],
                AreRequestsPermittedWhenLookupFails = false,
            };

        private static GeolocationBlacklistSettings CreatePermittingOnFailureSettings()
            => new()
            {
                BlockedCountryCodes = ["IS"],
                AreRequestsPermittedWhenLookupFails = true,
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