using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class GeolocationBlacklistIntegrationTests
    {
        [TestCase("IS", Description = "BlockedCountryUppercase")]
        [TestCase("is", Description = "BlockedCountryLowercase")]
        [TestCase("Is", Description = "BlockedCountryMixedCase")]
        public async Task Given_BlockedCountry_When_Sending_Then_ReturnsForbiddenWithEmptyBody(string countryCode)
        {
            using TestApplication application = await BuildAsync("IS");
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

        [TestCase("RO", Description = "AllowedCountry")]
        [TestCase("DE", Description = "AnotherAllowedCountry")]
        [TestCase("", Description = "EmptyCountryCode")]
        public async Task Given_UnblockedCountry_When_Sending_Then_ReturnsEndpointResponse(string countryCode)
        {
            using TestApplication application = await BuildAsync("IS");
            application.Geolocation.ResultFactory = _ => Result(countryCode);
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("is", Description = "LowercaseConfiguration")]
        [TestCase("  IS  ", Description = "PaddedConfiguration")]
        public async Task Given_BlockedCountryConfiguredInDifferentCase_When_Sending_Then_ReturnsForbidden(string configuration)
        {
            using TestApplication application = await BuildAsync(configuration);
            application.Geolocation.ResultFactory = _ => Result("IS");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_MultipleBlockedCountries_When_SendingFromSecondBlockedCountry_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync("IS", "RU", "CN");
            application.Geolocation.ResultFactory = _ => Result("CN");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_EmptyBlockedCountryList_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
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
        public async Task Given_DuplicateBlockedCountries_When_Sending_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync("IS", "IS", "is");
            application.Geolocation.ResultFactory = _ => Result("IS");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_FailedLookup_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "fail", CountryCode = "IS" };
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(permitOnFailure ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        }

        [TestCase(true, Description = "PermittingOnFailure")]
        [TestCase(false, Description = "BlockingOnFailure")]
        public async Task Given_NullLookupResult_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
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
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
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
        public async Task Given_EmptyCountryCode_When_Sending_Then_UsesFailureSetting(bool permitOnFailure)
        {
            using TestApplication application = await BuildAsync(
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    AreRequestsPermittedWhenLookupFails = permitOnFailure,
                });
            application.Geolocation.ResultFactory = _ => Result(string.Empty);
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
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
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
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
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
            using TestApplication application = await BuildAsync("IS");
            application.Geolocation.ExceptionFactory = _ => new ArgumentException("boom");
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            Assert.That(
                async () => await application.Client.SendAsync(request),
                Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public async Task Given_BlockedCountry_When_SendingTwiceFromSameIp_Then_LooksUpOnlyOnce()
        {
            using TestApplication application = await BuildAsync("IS");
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
        public async Task Given_UnblockedCountry_When_SendingTwiceFromSameIp_Then_LooksUpOnlyOnce()
        {
            using TestApplication application = await BuildAsync("IS");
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
        public async Task Given_FailedLookup_When_SendingTwiceFromSameIp_Then_DoesNotCacheFailureAndUsesCurrentSetting()
        {
            using TestApplication application = await BuildAsync("IS");
            application.Geolocation.ResultFactory = _ => new GeolocationResult { Status = "fail" };
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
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
        public async Task Given_BlockedCountry_When_SendingFromDifferentIp_Then_LooksUpEachIp()
        {
            using TestApplication application = await BuildAsync("IS");
            application.Geolocation.ResultFactory = _ => Result("IS");
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress()));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress()));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Given_ShortCacheDuration_When_WaitingBeyondDuration_Then_LooksUpAgain()
        {
            using TestApplication application = await BuildAsync(
                new GeolocationBlacklistSettings
                {
                    BlockedCountryCodes = ["IS"],
                    LookupCacheDuration = TimeSpan.FromMilliseconds(50),
                });
            application.Geolocation.ResultFactory = _ => Result("IS");
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));
            await Task.Delay(150);
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.Create("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(application.Geolocation.LookupCount, Is.EqualTo(2));
            });
        }

        private static GeolocationResult Result(string countryCode)
            => new() { Status = "success", CountryCode = countryCode };

        private static async Task<TestApplication> BuildAsync(params string[] blockedCountryCodes)
            => await new TestServerBuilder()
                .WithGeolocationBlacklist(blockedCountryCodes)
                .StartAsync();

        private static async Task<TestApplication> BuildAsync(GeolocationBlacklistSettings settings)
            => await new TestServerBuilder()
                .WithGeolocationBlacklist(settings)
                .StartAsync();
    }
}
