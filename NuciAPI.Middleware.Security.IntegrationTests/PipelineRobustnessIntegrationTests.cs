using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class PipelineRobustnessIntegrationTests
    {
        [TestCase("GET", "/api/health", Description = "Get")]
        [TestCase("POST", "/api/health", Description = "Post")]
        [TestCase("PUT", "/api/health", Description = "Put")]
        [TestCase("DELETE", "/api/health", Description = "Delete")]
        [TestCase("PATCH", "/api/health", Description = "Patch")]
        [TestCase("HEAD", "/api/health", Description = "Head")]
        [TestCase("OPTIONS", "/api/health", Description = "Options")]
        public async Task Given_NonRootPath_When_SendingWithMethod_Then_ReturnsEndpointResponse(string method, string path)
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());
            request.Method = new HttpMethod(method);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("GET", Description = "Get")]
        [TestCase("POST", Description = "Post")]
        [TestCase("PUT", Description = "Put")]
        [TestCase("DELETE", Description = "Delete")]
        [TestCase("PATCH", Description = "Patch")]
        public async Task Given_RootPathWithBody_When_SendingWithSafeVerb_Then_ReturnsEndpointResponse(string method)
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = new HttpMethod(method);
            request.Content = new StringContent("{\"value\":1}");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("HEAD", Description = "Head")]
        [TestCase("OPTIONS", Description = "Options")]
        [TestCase("TRACE", Description = "Trace")]
        public async Task Given_RootPath_When_SendingWithUnsafeVerbAndBody_Then_ReturnsForbidden(string method)
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = new HttpMethod(method);
            request.Content = new StringContent("x");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_LargeBody_When_SendingPost_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/items", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent(new string('a', 100_000));

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_BinaryBody_When_SendingPost_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/items", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new ByteArrayContent([0, 1, 2, 255, 254, 0]);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_RootPostWithLargeBody_When_Sending_Then_ScannerReadsBodyAndStillReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent(new string('b', 50_000));

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [TestCase("text/plain", Description = "TextPlain")]
        [TestCase("application/json", Description = "Json")]
        [TestCase("application/octet-stream", Description = "OctetStream")]
        public async Task Given_ContentTypes_When_SendingPost_Then_ReturnsEndpointResponse(string mediaType)
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/items", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent("data", Encoding.UTF8, mediaType);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_LongPath_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            string path = "/api/" + new string('a', 2000);
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_LongForbiddenLookingPathSuffix_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            string path = "/api/" + new string('a', 500) + "/health";
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_ManyQueryParameters_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildFullAsync();
            string query = "/api/health?" + string.Join("&", Enumerable.Range(0, 50).Select(index => $"p{index}=v{index}"));
            HttpRequestMessage request = TestHttpRequests.CreateValid(query, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [TestCase("?q=%20%20", Description = "EncodedSpaces")]
        [TestCase("?q=hello+world", Description = "PlusEncodedSpace")]
        [TestCase("?q=%E2%9C%93", Description = "EncodedUnicode")]
        public async Task Given_EncodedQueryValues_When_Sending_Then_ReturnsEndpointResponse(string suffix)
        {
            using TestApplication application = await BuildFullAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health" + suffix, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task Given_ConcurrentDistinctClients_When_SendingInParallel_Then_AllSucceed()
        {
            using TestApplication application = await BuildFullAsync();
            List<Task<HttpResponseMessage>> tasks = [];

            for (int index = 0; index < 30; index++)
            {
                tasks.Add(application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress())));
            }

            HttpResponseMessage[] responses = await Task.WhenAll(tasks);

            Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(30));

            foreach (HttpResponseMessage response in responses)
            {
                response.Dispose();
            }
        }

        [Test]
        public async Task Given_ConcurrentMixedValidAndInvalid_When_SendingInParallel_Then_EachClassifiedCorrectly()
        {
            using TestApplication application = await BuildFullAsync();
            List<Task<HttpResponseMessage>> valid = [];
            List<Task<HttpResponseMessage>> invalid = [];

            for (int index = 0; index < 10; index++)
            {
                valid.Add(application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress())));

                HttpRequestMessage bad = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
                bad.Headers.Remove("X-Client-ID");
                invalid.Add(application.Client.SendAsync(bad));
            }

            HttpResponseMessage[] validResponses = await Task.WhenAll(valid);
            HttpResponseMessage[] invalidResponses = await Task.WhenAll(invalid);

            Assert.Multiple(() =>
            {
                Assert.That(validResponses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(10));
                Assert.That(invalidResponses.Count(response => response.StatusCode == HttpStatusCode.BadRequest), Is.EqualTo(10));
            });

            foreach (HttpResponseMessage response in validResponses.Concat(invalidResponses))
            {
                response.Dispose();
            }
        }

        [Test]
        public async Task Given_ConcurrentForbiddenPathsFromDistinctIps_When_SendingInParallel_Then_AllForbidden()
        {
            using TestApplication application = await BuildFullAsync();
            List<Task<HttpResponseMessage>> tasks = [];

            for (int index = 0; index < 15; index++)
            {
                tasks.Add(application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/.env", TestHttpRequests.NextIpAddress())));
            }

            HttpResponseMessage[] responses = await Task.WhenAll(tasks);

            Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.Forbidden), Is.EqualTo(15));

            foreach (HttpResponseMessage response in responses)
            {
                response.Dispose();
            }
        }

        [Test]
        public async Task Given_CustomEndpointBody_When_SendingValidRequest_Then_EndpointBodyReturnedVerbatim()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithHeaderValidation()
                .WithEndpoint("custom-payload-123")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("custom-payload-123"));
            });
        }

        [Test]
        public async Task Given_CustomEndpointBody_When_ScannerBlocks_Then_BodyIsEmptyNotEndpointBody()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .WithEndpoint("custom-payload-123")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/.env", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Is.Empty);
            });
        }

        [Test]
        public async Task Given_CustomEndpointBody_When_HeaderValidationFails_Then_BodyIsErrorMessageNotEndpointBody()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithHeaderValidation()
                .WithEndpoint("custom-payload-123")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.Create("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body, Is.Not.EqualTo("custom-payload-123"));
                Assert.That(body, Is.Not.Empty);
            });
        }

        [Test]
        public async Task Given_SequentialIndependentRequests_When_SendingMany_Then_AllSucceed()
        {
            using TestApplication application = await BuildFullAsync();

            for (int index = 0; index < 25; index++)
            {
                HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
                HttpResponseMessage response = await application.Client.SendAsync(request);
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"iteration {index}");
                response.Dispose();
            }
        }

        private static async Task<TestApplication> BuildFullAsync()
            => await new TestServerBuilder()
                .WithScannerProtection()
                .WithGeolocationWhitelist("RO")
                .WithGeolocationBlacklist("IS")
                .WithHeaderValidation()
                .WithReplayProtection()
                .StartAsync();
    }
}
