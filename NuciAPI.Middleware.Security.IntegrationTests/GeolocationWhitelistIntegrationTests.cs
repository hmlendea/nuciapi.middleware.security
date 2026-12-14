using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class GeolocationWhitelistIntegrationTests
    {
        [TestCase("RO", Description = "UppercasePermitted")]
        [TestCase("ro", Description = "LowercasePermitted")]
        [TestCase("Ro", Description = "MixedCasePermitted")]
        public async Task Given_PermittedCountry_When_Sending_Then_ReturnsEndpointResponse(string countryCode)
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ResultFactory = _ => Result(countryCode);
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(1));
            });
        }

        [TestCase("DE", Description = "UppercaseConfiguration")]
        [TestCase("de", Description = "LowercaseConfiguration")]
        [TestCase("  DE  ", Description = "PaddedConfiguration")]
        public async Task Given_PermittedCountryConfiguredInDifferentCase_When_Sending_Then_ReturnsEndpointResponse(string configuration)
        {
            using TestApplication application = await BuildAsync(configuration);
            application.Geolocation.ResultFactory = _ => Result("DE");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("IS", Description = "NonPermitted")]
        [TestCase("US", Description = "AnotherNonPermitted")]
        [TestCase("", Description = "EmptyCountryCode")]
        public async Task Given_NonPermittedCountry_When_Sending_Then_ReturnsForbiddenWithEmptyBody(string countryCode)
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ResultFactory = _ => Result(countryCode);
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Is.Empty);
            });
        }

        [Test]
        public async Task Given_MultiplePermittedCountries_When_SendingFromSecondPermittedCountry_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync("RO", "DE", "FR");
            application.Geolocation.ResultFactory = _ => Result("FR");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_EmptyPermittedCountryList_When_Sending_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_DuplicatePermittedCountries_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync("RO", "RO", "ro");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [TestCase("fail", Description = "FailStatusPermittingOnFailure")]
        [TestCase("FAIL", Description = "UppercaseFailStatus")]
        public async Task Given_FailedLookupWithPermittingOnFailure_When_Sending_Then_ReturnsEndpointResponse(string status)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = true,
                });
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = status, CountryCode = null! };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("fail", Description = "FailStatusBlockingByDefault")]
        [TestCase("error", Description = "ErrorStatus")]
        [TestCase("", Description = "EmptyStatus")]
        public async Task Given_FailedLookupByDefault_When_Sending_Then_ReturnsForbidden(string status)
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = status, CountryCode = "RO" };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_FailedLookupExplicitlyBlocking_When_Sending_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = false,
                });
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "fail" };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_NullLookupResult_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ResultFactory = _ => null;
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_NullCountryCode_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "success", CountryCode = null! };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_WhitespaceCountryCode_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ResultFactory = _ => Result("   ");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_LookupThrowsHttpRequestException_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ExceptionFactory = _ => new HttpRequestException("boom");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_LookupThrowsInvalidOperationException_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ExceptionFactory = _ => new InvalidOperationException("boom");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_LookupThrowsOtherException_When_Sending_Then_PropagatesUnhandled()
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ExceptionFactory = _ => new ArgumentException("boom");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            Assert.That(
                async () => await application.Client.SendAsync(request),
                Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public async Task Given_PermittedCountry_When_SendingTwiceFromSameIp_Then_LooksUpOnlyOnce()
        {
            using TestApplication application = await BuildAsync("RO");
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task Given_NonPermittedCountry_When_SendingTwiceFromSameIp_Then_LooksUpOnlyOnceAndBlocksBoth()
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ResultFactory = _ => Result("IS");
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task Given_FailedLookup_When_SendingTwiceFromSameIp_Then_DoesNotCacheFailure()
        {
            using TestApplication application = await BuildAsync("RO");
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "fail" };
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_DifferentIpAddresses_When_Sending_Then_LooksUpEachOnce()
        {
            using TestApplication application = await BuildAsync("RO");
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress()));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress()));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_ShortCacheDuration_When_WaitingBeyondDuration_Then_LooksUpAgain()
        {
            using TestApplication application = await BuildAsync(
                new GeolocationWhitelistSettings
                {
                    PermittedCountryCodes = ["RO"],
                    LookupCacheDuration = TimeSpan.FromMilliseconds(50),
                });
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
            await Task.Delay(150);
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_PermittedPathVariations_When_Sending_Then_AllReachEndpoint()
        {
            using TestApplication application = await BuildAsync("RO");
            string ipAddress = TestHttpRequests.NextIpAddress();
            string[] paths = ["/api/health", "/mcp", "/api/users/1?verbose=true"];

            foreach (string path in paths)
            {
                HttpRequestMessage request = TestHttpRequests.Create(path, ipAddress);
                HttpResponseMessage response = await application.Client.SendAsync(request);
                string body = await response.Content.ReadAsStringAsync();

                Assert.Multiple(() =>
                {
                    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), path);
                    Assert.That(body, Is.EqualTo("endpoint"), path);
                });
            }
        }

        private static GeolocationResult Result(string countryCode)
            => new() { Status = "success", CountryCode = countryCode };

        private static async Task<TestApplication> BuildAsync(params string[] permittedCountryCodes)
            => await new TestServerBuilder()
                .WithGeolocationWhitelist(permittedCountryCodes)
                .StartAsync();

        private static async Task<TestApplication> BuildAsync(GeolocationWhitelistSettings settings)
            => await new TestServerBuilder()
                .WithGeolocationWhitelist(settings)
                .StartAsync();
    }
}
