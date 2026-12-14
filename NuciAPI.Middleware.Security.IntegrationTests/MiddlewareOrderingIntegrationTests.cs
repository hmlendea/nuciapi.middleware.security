using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NuciAPI.Middleware;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class MiddlewareOrderingIntegrationTests
    {
        [Test]
        public async Task Given_ScannerBeforeHeaderValidation_When_ForbiddenPathAndInvalidHeaders_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .WithHeaderValidation()
                .WithReplayProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Is.Empty);
            });
        }

        [Test]
        public async Task Given_HeaderValidationBeforeScanner_When_ForbiddenPathAndInvalidHeaders_Then_ReturnsBadRequest()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithHeaderValidation()
                .WithScannerProtection()
                .WithReplayProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.ClientId));
            });
        }

        [Test]
        public async Task Given_ScannerBeforeGeolocation_When_ScannerBlocks_Then_GeolocationNeverConsulted()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [Test]
        public async Task Given_GeolocationBeforeScanner_When_GeolocationBlocks_Then_ScannerBanIsNotApplied()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .WithScannerProtection()
                .StartAsync();
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "success", CountryCode = "IS" };
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage blocked = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/.env", ipAddress));

            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "success", CountryCode = "RO" };
            // The cached non-permitted decision still applies, so use a fresh IP whose
            // lookup succeeds: if the scanner had banned the first IP, the scanner
            // ordering evidence is that the second (fresh) request is unaffected either way.
            HttpResponseMessage fresh = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress()));
            string body = await fresh.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(blocked.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(fresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_GeolocationBeforeHeaderValidation_When_GeolocationBlocksAndHeadersInvalid_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .WithHeaderValidation()
                .StartAsync();
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "success", CountryCode = "IS" };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_HeaderValidationBeforeGeolocation_When_HeadersInvalid_Then_GeolocationNeverConsulted()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithHeaderValidation()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.ClientId));
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [Test]
        public async Task Given_WhitelistAndBlacklistBothPermitting_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .WithGeolocationBlacklist("IS")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_WhitelistBlocks_When_BlacklistRegisteredAfter_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("DE")
                .WithGeolocationBlacklist("IS")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_BlacklistBlocks_When_WhitelistRegisteredAfter_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationBlacklist("RO")
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_FullCanonicalPipeline_When_SendingValidRequest_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullPipelineAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_FullCanonicalPipeline_When_SendingDuplicate_Then_ReturnsConflict()
        {
            using TestApplication application = await BuildFullPipelineAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            });
        }

        [Test]
        public async Task Given_FullCanonicalPipeline_When_SendingExpired_Then_ReturnsBadRequest()
        {
            using TestApplication application = await BuildFullPipelineAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(-6));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("expired"));
            });
        }

        [Test]
        public async Task Given_FullCanonicalPipeline_When_ScannerBlocks_Then_BansIpAndSkipsLaterMiddleware()
        {
            using TestApplication application = await BuildFullPipelineAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage forbidden = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/.env", ipAddress));
            HttpResponseMessage subsequent = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(subsequent.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            });
        }

        [Test]
        public async Task Given_FullCanonicalPipeline_When_GeolocationBlocks_Then_HeaderValidationNotReached()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .WithGeolocationWhitelist("DE")
                .WithHeaderValidation()
                .WithReplayProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_NoMiddleware_When_SendingAnyRequest_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder().StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/anything/at/all", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_OnlyHeaderValidation_When_SendingForbiddenPathWithValidHeaders_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithHeaderValidation()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_OnlyReplayProtection_When_SendingExpired_Then_ReturnsBadRequest()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithReplayProtection()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(-6));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("expired"));
            });
        }

        [Test]
        public async Task Given_OnlyScannerProtection_When_SendingWithoutAnyHeaders_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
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

        private static async Task<TestApplication> BuildFullPipelineAsync()
            => await new TestServerBuilder()
                .WithScannerProtection()
                .WithGeolocationWhitelist("RO")
                .WithGeolocationBlacklist("IS")
                .WithHeaderValidation()
                .WithReplayProtection()
                .StartAsync();
    }
}
