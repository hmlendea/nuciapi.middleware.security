using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NuciAPI.Middleware;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class ReplayProtectionIntegrationTests
    {
        [Test]
        public async Task Given_FirstRequest_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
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
        public async Task Given_DuplicateRequest_When_SendingTwice_Then_SecondReturnsConflictNamingRequestId()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));
            string body = await second.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That(body, Does.Contain(requestId));
                Assert.That(body, Does.Contain("already been processed"));
            });
        }

        [Test]
        public async Task Given_TriplicateRequest_When_SendingThrice_Then_AllSubsequentReturnConflict()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));
            HttpResponseMessage third = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That(third.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            });
        }

        [Test]
        public async Task Given_SameRequestIdAndClientButDifferentPath_When_Sending_Then_AllowsBoth()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/resource-alpha", ipAddress, requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/resource-beta", ipAddress, requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [Test]
        public async Task Given_SameRequestIdAndPathButDifferentClient_When_Sending_Then_AllowsBoth()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, clientId: "IlarionPintilie", requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, clientId: "solaire_of_astora", requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [Test]
        public async Task Given_SameRequestIdDifferentClientAndPath_When_Sending_Then_AllowsBoth()
        {
            using TestApplication application = await BuildAsync();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/resource-alpha", TestHttpRequests.NextIpAddress(), clientId: "client-123", requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/resource-beta", TestHttpRequests.NextIpAddress(), clientId: "client-456", requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [Test]
        public async Task Given_DifferentRequestIdsSameClientAndPath_When_Sending_Then_AllowsBoth()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [Test]
        public async Task Given_DuplicateFromDifferentIp_When_Sending_Then_StillReturnsConflict()
        {
            using TestApplication application = await BuildAsync();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress(), requestId: requestId));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress(), requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            });
        }

        [TestCase(-6)]
        [TestCase(-10)]
        [TestCase(-60)]
        [TestCase(-1440)]
        public async Task Given_ExpiredTimestamp_When_Sending_Then_ReturnsBadRequestSayingExpired(int minutes)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(minutes));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("expired"));
            });
        }

        [TestCase(6)]
        [TestCase(10)]
        [TestCase(60)]
        [TestCase(1440)]
        public async Task Given_FutureTimestamp_When_Sending_Then_ReturnsBadRequestSayingExpired(int minutes)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(minutes));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("expired"));
            });
        }

        [Test]
        public async Task Given_TimestampFourMinutesInPast_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(-4));

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_TimestampFourMinutesInFuture_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/api/health",
                TestHttpRequests.NextIpAddress(),
                timestamp: DateTimeOffset.UtcNow.AddMinutes(4));

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_ExpiredRequest_When_ResentWithFreshTimestampSameRequestId_Then_ComputesFreshnessFromNewTimestamp()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage expired = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId, timestamp: DateTimeOffset.UtcNow.AddMinutes(-6)));
            HttpResponseMessage fresh = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId));

            Assert.Multiple(() =>
            {
                Assert.That(expired.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(fresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            });
        }

        [TestCase("2026-04-20T19:47:31+03:00", Description = "OffsetTimestampRecentAtRuntimeIsDynamic")]
        [TestCase("2026-04-20T16:47:31Z", Description = "UtcTimestamp")]
        public async Task Given_OlderTimestampInNonCurrentFormat_When_Sending_Then_HeaderValidationPassesButReplayRejectsAsExpired(string timestamp)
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
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("expired"));
            });
        }

        [Test]
        public async Task Given_DuplicateWithLaterTimestamp_When_Resending_Then_StillReturnsConflict()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId, timestamp: DateTimeOffset.UtcNow));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId, timestamp: DateTimeOffset.UtcNow.AddMinutes(1)));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            });
        }

        [Test]
        public async Task Given_DuplicateConcurrentRequests_When_SendingInParallel_Then_ExactlyOneSucceeds()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            string requestId = TestHttpRequests.CreateRequestId();
            List<Task<HttpResponseMessage>> tasks = [];

            for (int index = 0; index < 20; index++)
            {
                tasks.Add(application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/api/health", ipAddress, requestId: requestId)));
            }

            HttpResponseMessage[] responses = await Task.WhenAll(tasks);

            Assert.Multiple(() =>
            {
                Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
                Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(19));
                Assert.That(responses.All(response => response.StatusCode != HttpStatusCode.InternalServerError), Is.True);
            });

            foreach (HttpResponseMessage response in responses)
            {
                response.Dispose();
            }
        }

        [Test]
        public async Task Given_ManyDistinctConcurrentRequests_When_SendingInParallel_Then_AllSucceed()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            List<Task<HttpResponseMessage>> tasks = [];

            for (int index = 0; index < 20; index++)
            {
                tasks.Add(application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/api/health", ipAddress)));
            }

            HttpResponseMessage[] responses = await Task.WhenAll(tasks);

            Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(20));

            foreach (HttpResponseMessage response in responses)
            {
                response.Dispose();
            }
        }

        [Test]
        public async Task Given_InvalidHeaderRequest_When_SendingThroughHeaderValidationAndReplay_Then_FailsValidationBeforeReplay()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Remove(NuciApiHeaderNames.ClientId);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("missing"));
            });
        }

        [Test]
        public async Task Given_ReplayBeforeHeaderValidation_When_TimestampCannotBeParsed_Then_FailsWithUnhandledFormatError()
        {
            // Header validation is registered after replay protection here on purpose:
            // the replay middleware parses the timestamp before validation can reject it.
            using TestApplication application = await new TestServerBuilder()
                .WithReplayProtection()
                .WithHeaderValidation()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, TestHttpRequests.CreateRequestId());
            request.Headers.Add(NuciApiHeaderNames.Timestamp, "garbage");

            Assert.That(
                async () => await application.Client.SendAsync(request),
                Throws.InstanceOf<FormatException>());
        }

        [Test]
        public async Task Given_ReplayBeforeHeaderValidationAndMissingClientId_When_Sending_Then_HeaderValidationStillReportsMissingHeader()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithReplayProtection()
                .WithHeaderValidation()
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add(NuciApiHeaderNames.RequestId, TestHttpRequests.CreateRequestId());
            request.Headers.Add(NuciApiHeaderNames.Timestamp, DateTimeOffset.UtcNow.ToString("O"));

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain("missing"));
            });
        }

        [Test]
        public async Task Given_PostWithBody_When_SendingValidRequest_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/items", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent("{\"name\":\"example\"}");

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
                .WithReplayProtection()
                .StartAsync();
    }
}
