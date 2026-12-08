using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NuciAPI.Middleware;
using NuciAPI.Middleware.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class MiddlewarePipelineIntegrationTests
    {
        private IHost host = null!;
        private HttpClient client = null!;

        [SetUp]
        public async Task SetUp()
        {
            host = await new HostBuilder()
                .ConfigureWebHost(webHostBuilder => webHostBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddNuciApiScannerProtection();
                        services.AddNuciApiReplayProtection();
                    })
                    .Configure(application =>
                    {
                        application.Use(async (context, next) =>
                        {
                            try
                            {
                                await next(context);
                            }
                            catch (BadHttpRequestException exception)
                            {
                                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                                await context.Response.WriteAsync(exception.Message);
                            }
                            catch (RequestAlreadyProcessedException exception)
                            {
                                context.Response.StatusCode = StatusCodes.Status409Conflict;
                                await context.Response.WriteAsync(exception.Message);
                            }
                        });

                        application.UseNuciApiScannerProtection();
                        application.UseNuciApiHeaderValidation();
                        application.UseNuciApiReplayProtection();
                        application.Run(async context => await context.Response.WriteAsync("endpoint"));
                    }))
                .StartAsync();

            client = host.GetTestClient();
        }

        [TearDown]
        public async Task TearDown()
        {
            client.Dispose();
            await host.StopAsync();
            host.Dispose();
        }

        [Test]
        public async Task Given_ValidRequest_When_SendingThroughPipeline_Then_ReturnsEndpointResponse()
        {
            HttpResponseMessage response = await SendValidRequestAsync("198.51.100.40");

            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_MissingClientId_When_SendingThroughPipeline_Then_ReturnsBadRequest()
        {
            HttpRequestMessage request = BuildRequest("198.51.100.41", "/api/health");
            request.Headers.Add(NuciApiHeaderNames.RequestId, CreateRequestId(41));
            request.Headers.Add(NuciApiHeaderNames.Timestamp, DateTimeOffset.UtcNow.ToString("O"));

            HttpResponseMessage response = await client.SendAsync(request);

            await AssertBadRequestAsync(response, "X-Client-ID");
        }

        [Test]
        public async Task Given_InvalidRequestId_When_SendingThroughPipeline_Then_ReturnsBadRequest()
        {
            HttpRequestMessage request = BuildRequest("198.51.100.42", "/api/health");
            AddValidClientIdAndTimestamp(request);
            request.Headers.Add(NuciApiHeaderNames.RequestId, "not-a-guid");

            HttpResponseMessage response = await client.SendAsync(request);

            await AssertBadRequestAsync(response, NuciApiHeaderNames.RequestId);
        }

        [Test]
        public async Task Given_ExpiredRequest_When_SendingThroughPipeline_Then_ReturnsBadRequest()
        {
            HttpRequestMessage request = BuildValidRequest(
                "198.51.100.43",
                "/api/health",
                CreateRequestId(43),
                DateTimeOffset.UtcNow.AddMinutes(-6));

            HttpResponseMessage response = await client.SendAsync(request);

            await AssertBadRequestAsync(response, "expired");
        }

        [Test]
        public async Task Given_DuplicateRequest_When_SendingThroughPipeline_Then_ReturnsConflict()
        {
            HttpRequestMessage firstRequest = BuildValidRequest(
                "198.51.100.44", "/api/health", CreateRequestId(44), DateTimeOffset.UtcNow);
            HttpResponseMessage firstResponse = await client.SendAsync(firstRequest);

            HttpRequestMessage duplicateRequest = BuildValidRequest(
                "198.51.100.44", "/api/health", CreateRequestId(44), DateTimeOffset.UtcNow);
            HttpResponseMessage duplicateResponse = await client.SendAsync(duplicateRequest);

            string body = await duplicateResponse.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(duplicateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
                Assert.That(body, Does.Contain(CreateRequestId(44)));
            });
        }

        [Test]
        public async Task Given_ForbiddenPath_When_SendingThroughPipeline_Then_BansIpAndBlocksSubsequentRequest()
        {
            HttpRequestMessage forbiddenRequest = BuildRequest("198.51.100.45", "/.env");
            HttpResponseMessage forbiddenResponse = await client.SendAsync(forbiddenRequest);

            HttpResponseMessage subsequentResponse = await client.SendAsync(
                BuildValidRequest("198.51.100.45", "/api/health", CreateRequestId(45), DateTimeOffset.UtcNow));

            Assert.Multiple(() =>
            {
                Assert.That(forbiddenResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(subsequentResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            });
        }

        [Test]
        public async Task Given_ForbiddenUserAgent_When_SendingThroughPipeline_Then_ReturnsForbidden()
        {
            HttpRequestMessage request = BuildValidRequest(
                "198.51.100.46", "/api/health", CreateRequestId(46), DateTimeOffset.UtcNow);
            request.Headers.UserAgent.ParseAdd("SecurityScanner/2.0");

            HttpResponseMessage response = await client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_McpEndpoint_When_SendingThroughPipeline_Then_ReturnsEndpointResponse()
        {
            HttpResponseMessage response = await SendValidRequestAsync("198.51.100.47", "/mcp");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_RobotsEndpoint_When_SendingThroughPipeline_Then_ReturnsForbidden()
        {
            HttpRequestMessage request = BuildRequest("198.51.100.48", "/robots.txt");

            HttpResponseMessage response = await client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        private async Task<HttpResponseMessage> SendValidRequestAsync(
            string ipAddress,
            string path = "/api/health")
        {
            HttpRequestMessage request = BuildValidRequest(
                ipAddress,
                path,
                CreateRequestId(GetRequestIdValue(ipAddress)),
                DateTimeOffset.UtcNow);

            return await client.SendAsync(request);
        }

        private static HttpRequestMessage BuildValidRequest(
            string ipAddress,
            string path,
            string requestId,
            DateTimeOffset timestamp)
        {
            HttpRequestMessage request = BuildRequest(ipAddress, path);
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, requestId);
            request.Headers.Add(NuciApiHeaderNames.Timestamp, timestamp.ToString("O"));
            return request;
        }

        private static HttpRequestMessage BuildRequest(string ipAddress, string path)
        {
            HttpRequestMessage request = new(HttpMethod.Get, path);
            request.Headers.Add("X-Forwarded-For", ipAddress);
            return request;
        }

        private static void AddValidClientIdAndTimestamp(HttpRequestMessage request)
        {
            request.Headers.Add(NuciApiHeaderNames.ClientId, "client-123");
            request.Headers.Add(NuciApiHeaderNames.Timestamp, DateTimeOffset.UtcNow.ToString("O"));
        }

        private static int GetRequestIdValue(string ipAddress)
            => int.Parse(ipAddress[(ipAddress.LastIndexOf('.') + 1)..]);

        private static string CreateRequestId(int value)
            => $"00000000-0000-0000-0000-0000000000{value:00}";

        private static async Task AssertBadRequestAsync(HttpResponseMessage response, string expectedBodyPart)
        {
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Does.Contain(expectedBodyPart));
            });
        }
    }
}
