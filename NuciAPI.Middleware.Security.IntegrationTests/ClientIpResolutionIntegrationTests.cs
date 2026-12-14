using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class ClientIpResolutionIntegrationTests
    {
        [Test]
        public async Task Given_NoForwardingHeaders_When_PermittedCountryLookup_Then_ReturnsForbiddenAndNeverLooksUp()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateWithoutIpAddress("/api/health");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Is.Empty);
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [Test]
        public async Task Given_NoForwardingHeaders_When_BlockedCountryLookup_Then_PermitsByDefaultAndNeverLooksUp()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationBlacklist("IS")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateWithoutIpAddress("/api/health");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [Test]
        public async Task Given_NoForwardingHeadersAndBlockingOnFailure_When_BlockedCountryLookup_Then_ReturnsForbidden()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationBlacklist(new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    AreRequestsPermittedWhenLookupFails = false,
                })
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateWithoutIpAddress("/api/health");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [TestCase("198.51.100.10", "198.51.100.10", Description = "SingleIp")]
        [TestCase("198.51.100.11, 10.0.0.1, 192.168.0.1", "198.51.100.11", Description = "ChainUsesFirstAddress")]
        [TestCase(" 198.51.100.12 , 10.0.0.2 ", "198.51.100.12", Description = "ChainWithWhitespace")]
        [TestCase("2001:db8::1", "2001:db8::1", Description = "IPv6Address")]
        [TestCase("::ffff:198.51.100.13", "::ffff:198.51.100.13", Description = "IPv4MappedIPv6Address")]
        [TestCase("198.51.100.14:8080", "198.51.100.14", Description = "AddressWithPort")]
        public async Task Given_ForwardedForValue_When_LookingUpGeolocation_Then_UsesResolvedAddress(
            string forwardedFor, string expectedAddress)
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", forwardedFor);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { expectedAddress }));
            });
        }

        [TestCase("X-Real-IP", "198.51.100.20", Description = "XRealIp")]
        [TestCase("True-Client-IP", "198.51.100.21", Description = "TrueClientIp")]
        [TestCase("Forwarded", "for=198.51.100.22", Description = "ForwardedForValue")]
        [TestCase("Forwarded", "for=\"[2001:db8::2]\"", Description = "ForwardedQuotedIpv6")]
        [TestCase("Forwarded", "For=198.51.100.23;proto=https", Description = "ForwardedKeyCaseAndExtraParameters")]
        [TestCase("Forwarded", "for=unknown, for=198.51.100.24", Description = "ForwardedUnknownThenKnown")]
        [TestCase("Forwarded", "for=\"198.51.100.25\"", Description = "ForwardedQuotedIpv4")]
        public async Task Given_AlternativeForwardingHeader_When_LookingUpGeolocation_Then_UsesResolvedAddress(
            string headerName, string headerValue)
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateWithoutIpAddress("/api/health");
            request.Headers.Add(headerName, headerValue);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task Given_GarbageForwardedForAndValidXRealIp_When_LookingUpGeolocation_Then_FallsThroughToXRealIp()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", "garbage");
            request.Headers.Add("X-Real-IP", "198.51.100.30");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { "198.51.100.30" }));
            });
        }

        [Test]
        public async Task Given_EmptyForwardedForAndValidXRealIp_When_LookingUpGeolocation_Then_FallsThroughToXRealIp()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", string.Empty);
            request.Headers.Add("X-Real-IP", "198.51.100.31");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { "198.51.100.31" }));
            });
        }

        [Test]
        public async Task Given_ValidForwardedForAndValidXRealIp_When_LookingUpGeolocation_Then_UsesForwardedFor()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", "198.51.100.32");
            request.Headers.Add("X-Real-IP", "198.51.100.33");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { "198.51.100.32" }));
            });
        }

        [TestCase("   ", Description = "Whitespace")]
        [TestCase("unknown", Description = "UnknownPlaceholder")]
        [TestCase("garbage", Description = "Garbage")]
        [TestCase(", ,", Description = "EmptyChainEntries")]
        [TestCase("999.999.999.999", Description = "OutOfRangeAddress")]
        public async Task Given_UnusableForwardedFor_When_PermittedCountryLookup_Then_ReturnsForbiddenAndNeverLooksUp(string forwardedFor)
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", forwardedFor);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.Zero);
            });
        }

        [TestCase("garbage, 198.51.100.40", "198.51.100.40", Description = "GarbageThenValid")]
        [TestCase("unknown, 198.51.100.41", "198.51.100.41", Description = "UnknownThenValid")]
        [TestCase(", 198.51.100.42", "198.51.100.42", Description = "EmptyThenValid")]
        [TestCase("999.999.999.999, 198.51.100.43", "198.51.100.43", Description = "InvalidThenValid")]
        public async Task Given_ChainWithUnusableFirstEntry_When_LookingUpGeolocation_Then_UsesFirstUsableAddress(
            string forwardedFor, string expectedAddress)
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", forwardedFor);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { expectedAddress }));
            });
        }

        [Test]
        public async Task Given_TwoForwardedForHeaderValues_When_LookingUpGeolocation_Then_CombinesIntoOneChain()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithGeolocationWhitelist("RO")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", "198.51.100.50");
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", "198.51.100.51");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.Lookups, Is.EqualTo(new[] { "198.51.100.50" }));
            });
        }

        [Test]
        public async Task Given_MappedIPv4BannedAddress_When_ScannerBanApplies_Then_OnlyBlocksSameMappedForm()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .StartAsync();
            HttpRequestMessage scannerRequest = TestHttpRequests.Create("/.env", "::ffff:198.51.100.62");
            HttpResponseMessage scannerResponse = await application.Client.SendAsync(scannerRequest);

            HttpRequestMessage mappedRequest = TestHttpRequests.Create("/api/health", "::ffff:198.51.100.62");
            HttpResponseMessage mappedResponse = await application.Client.SendAsync(mappedRequest);

            HttpRequestMessage plainRequest = TestHttpRequests.Create("/api/health", "198.51.100.62");
            HttpResponseMessage plainResponse = await application.Client.SendAsync(plainRequest);

            Assert.Multiple(() =>
            {
                Assert.That(scannerResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(mappedResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(plainResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }
    }
}
