using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using NuciAPI.Middleware;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class HeaderValidationIntegrationTests
    {
        [TestCase(null, Description = "Missing")]
        [TestCase("", Description = "Empty")]
        [TestCase(" ", Description = "SingleSpace")]
        [TestCase("   ", Description = "Whitespace")]
        [TestCase("a", Description = "OneCharacter")]
        [TestCase("ab", Description = "TwoCharacters")]
        [TestCase("abc", Description = "ThreeCharacters")]
        public async Task Given_InvalidClientId_When_SendingRequest_Then_ReturnsBadRequestNamingClientIdHeader(string? clientId)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            if (clientId is not null)
            {
                request.Headers.Add(NuciApiHeaderNames.ClientId, clientId);
            }

            request.Headers.Add(NuciApiHeaderNames.RequestId, TestHttpRequests.CreateRequestId());
            request.Headers.Add(NuciApiHeaderNames.Timestamp, DateTimeOffset.UtcNow.ToString("O"));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.ClientId));
                Assert.That(body, Does.Not.Contain(NuciApiHeaderNames.RequestId));
            });
        }

        [TestCase("abcd", Description = "ExactlyFourCharacters")]
        [TestCase("1234", Description = "Numeric")]
        [TestCase("a b c d", Description = "ContainsSpaces")]
        [TestCase("client-123", Description = "TypicalIdentifier")]
        [TestCase("IlarionPintilie", Description = "PersonalName")]
        [TestCase("solaire_of_astora", Description = "UnderscoreName")]
        public async Task Given_ValidClientId_When_SendingRequest_Then_ReturnsEndpointResponse(string clientId)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                clientId: clientId);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase(null, Description = "Missing")]
        [TestCase("", Description = "Empty")]
        [TestCase("   ", Description = "Whitespace")]
        [TestCase("not-a-guid", Description = "NotAGuid")]
        [TestCase("550E8400-E29B-41D4-A716-44665544000", Description = "TruncatedGuid")]
        [TestCase("550E8400-E29B-41D4-A716-4466554400000", Description = "OverlongGuid")]
        [TestCase("550e8400-e29b-41d4-a716-446655440000", Description = "LowercaseGuid")]
        [TestCase("550E8400-E29B-41D4-a716-446655440000", Description = "MixedCaseGuid")]
        [TestCase("00000000-0000-0000-0000-00000000000G", Description = "NonHexCharacter")]
        public async Task Given_InvalidRequestId_When_SendingRequest_Then_ReturnsBadRequestNamingRequestIdHeader(string? requestId)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");

            if (requestId is not null)
            {
                request.Headers.Add(NuciApiHeaderNames.RequestId, requestId);
            }

            request.Headers.Add(NuciApiHeaderNames.Timestamp, DateTimeOffset.UtcNow.ToString("O"));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.RequestId));
            });
        }

        [TestCase("00000000-0000-0000-0000-000000000001", Description = "ZeroHeavyUppercase")]
        [TestCase("{00000000-0000-0000-0000-000000000001}", Description = "BracedGuid")]
        [TestCase("00000000000000000000000000000001", Description = "32DigitGuid")]
        [TestCase("550E8400E29B41D4A716446655440000", Description = "32DigitUppercaseLetters")]
        public async Task Given_RequestIdInAcceptedFormat_When_SendingRequest_Then_ReturnsEndpointResponse(string requestId)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                requestId: requestId);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase(null, Description = "Missing")]
        [TestCase("", Description = "Empty")]
        [TestCase("   ", Description = "Whitespace")]
        [TestCase("not-a-timestamp", Description = "Garbage")]
        [TestCase("2026-13-40T99:99:99Z", Description = "OutOfRangeValues")]
        [TestCase("12345", Description = "BareNumber")]
        public async Task Given_InvalidTimestamp_When_SendingRequest_Then_ReturnsBadRequestNamingTimestampHeader(string? timestamp)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, TestHttpRequests.CreateRequestId());

            if (timestamp is not null)
            {
                request.Headers.Add(NuciApiHeaderNames.Timestamp, timestamp);
            }

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.Timestamp));
            });
        }

        [TestCase("2026-04-20T19:47:31.1399715+03:00", Description = "OffsetWithFractionalSeconds")]
        [TestCase("2026-04-20T16:43:12.7720000Z", Description = "UtcWithFractionalSeconds")]
        [TestCase("2026-04-20T16:47:31Z", Description = "UtcWithoutFraction")]
        [TestCase("2026-04-20T19:47:31+03:00", Description = "OffsetWithoutFraction")]
        [TestCase("2026-04-20 19:47:31", Description = "SpaceSeparated")]
        public async Task Given_ParseableTimestamp_When_SendingRequestWithoutReplayProtection_Then_ReturnsEndpointResponse(string timestamp)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, TestHttpRequests.CreateRequestId());
            request.Headers.Add(NuciApiHeaderNames.Timestamp, timestamp);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_AllHeadersMissing_When_SendingRequest_Then_ClientIdErrorWins()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.ClientId));
            });
        }

        [Test]
        public async Task Given_InvalidRequestIdAndTimestamp_When_SendingRequest_Then_RequestIdErrorWins()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, "not-a-guid");
            request.Headers.Add(NuciApiHeaderNames.Timestamp, "not-a-timestamp");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(NuciApiHeaderNames.RequestId));
                Assert.That(body, Does.Not.Contain(NuciApiHeaderNames.Timestamp));
            });
        }

        [Test]
        public async Task Given_InvalidRequestAfterValidRequest_When_SendingInvalidRequest_Then_DoesNotAffectSubsequentValidRequest()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpRequestMessage first = TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId);
            HttpResponseMessage firstResponse = await application.Client.SendAsync(first);

            HttpRequestMessage invalid = TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId);
            invalid.Headers.Remove(NuciApiHeaderNames.ClientId);
            HttpResponseMessage invalidResponse = await application.Client.SendAsync(invalid);

            HttpRequestMessage second = TestHttpRequests.CreateValid("/api/health", ipAddress);

            // No replay protection is registered in this fixture, so a missing header
            // is the only rejection and the same identifier may be reused freely.
            HttpResponseMessage secondResponse = await application.Client.SendAsync(second);

            Assert.Multiple(() =>
            {
                Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(invalidResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(secondResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [Test]
        public async Task Given_DuplicateHeaderValues_When_SendingRequest_Then_FirstValidatesAsJoinedValue()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "second-client");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Is.EqualTo("endpoint"));
        }

        [Test]
        public async Task Given_LowercaseHeaderNames_When_SendingRequest_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add("x-client-id", "client-123");
            request.Headers.Add("x-request-id", TestHttpRequests.CreateRequestId());
            request.Headers.Add("x-timestamp", DateTimeOffset.UtcNow.ToString("O"));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        private static async Task<TestApplication> BuildAsync()
            => await new TestServerBuilder()
                .WithHeaderValidation()
                .StartAsync();
    }
}
