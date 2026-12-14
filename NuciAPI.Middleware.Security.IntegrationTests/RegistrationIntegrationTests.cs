using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class RegistrationIntegrationTests
    {
        [Test]
        public async Task Given_BlacklistRegisteredViaParams_When_SendingFromBlockedCountry_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationBlacklist("IS", "XX")
                .StartAsync();
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "success", CountryCode = "IS" };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_WhitelistRegisteredViaParams_When_SendingFromPermittedCountry_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO", "DE")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_ScannerAndReplayRegisteredTwice_When_SendingValidRequest_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .ConfigureServices(services =>
                {
                    services.AddNuciApiScannerProtection();
                    services.AddNuciApiReplayProtection();
                })
                .WithScannerProtection()
                .WithHeaderValidation()
                .WithReplayProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_ScannerRegisteredWithoutAddCallButWithMemoryCache_When_SendingForbidden_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_WhitelistRegisteredWithoutSettingsSingleton_When_Starting_Then_FailsToBuildPipeline()
        {
            // The whitelist middleware requires GeolocationWhitelistSettings in DI;
            // registering only the lookup (via the builder default) is not enough.
            TestServerBuilder builder = new();
            builder.ConfigureServices(services => services.AddSingleton<IGeolocationLookup>(new StubGeolocationLookup()));

            Assert.That(
                async () => await builder.WithGeolocationWhitelistMiddlewareOnly().StartAsync(),
                Throws.Exception);
        }

        [Test]
        public void Given_NullServices_When_RegisteringExtensions_Then_ThrowsArgumentNullException()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationBlacklist(null!, "IS"),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationWhitelist(null!, "RO"),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationBlacklist(null!, new GeolocationBlacklistSettings()),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationWhitelist(null!, new GeolocationWhitelistSettings()),
                    Throws.ArgumentNullException);
            });
        }

        [Test]
        public void Given_NullSettings_When_RegisteringExtensions_Then_ThrowsArgumentNullException()
        {
            ServiceCollection services = [];

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => services.AddNuciApiGeolocationBlacklist((GeolocationBlacklistSettings)null!),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => services.AddNuciApiGeolocationWhitelist((GeolocationWhitelistSettings)null!),
                    Throws.ArgumentNullException);
            });
        }

        [Test]
        public async Task Given_DefaultSettings_When_SendingFromAnyCountryThroughBlacklist_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationBlacklist(new GeolocationBlacklistSettings())
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_DefaultSettings_When_SendingThroughWhitelist_Then_ReturnsForbiddenBecauseNoCountryPermitted()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist(new GeolocationWhitelistSettings())
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase(0, Description = "ZeroCacheDuration")]
        [TestCase(-1, Description = "NegativeCacheDuration")]
        public async Task Given_NonPositiveLookupCacheDuration_When_StartingWhitelistPipeline_Then_FailsToBuildPipeline(int seconds)
        {
            TestServerBuilder builder = new TestServerBuilder()
                .WithGeolocationWhitelist(new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    LookupCacheDuration = TimeSpan.FromSeconds(seconds),
                });

            Assert.That(
                async () => await builder.StartAsync(),
                Throws.Exception);
        }

        [TestCase(0, Description = "ZeroCacheDuration")]
        [TestCase(-5, Description = "NegativeCacheDuration")]
        public async Task Given_NonPositiveLookupCacheDuration_When_StartingBlacklistPipeline_Then_FailsToBuildPipeline(int seconds)
        {
            TestServerBuilder builder = new TestServerBuilder()
                .WithGeolocationBlacklist(new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    LookupCacheDuration = TimeSpan.FromSeconds(seconds),
                });

            Assert.That(
                async () => await builder.StartAsync(),
                Throws.Exception);
        }
    }
}
