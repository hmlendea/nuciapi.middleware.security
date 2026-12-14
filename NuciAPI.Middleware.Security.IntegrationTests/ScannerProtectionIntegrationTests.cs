using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class ScannerProtectionIntegrationTests
    {
        [TestCase("/.env")]
        [TestCase("/wp-config.php")]
        [TestCase("/.git/config")]
        [TestCase("/robots.txt")]
        [TestCase("/.aws/credentials")]
        [TestCase("/backup.zip")]
        [TestCase("/database.sql")]
        [TestCase("/wp-admin/")]
        [TestCase("/phpinfo.php")]
        [TestCase("/.htpasswd")]
        [TestCase("/config.json")]
        [TestCase("/credentials.json")]
        [TestCase("/heapdump")]
        [TestCase("/actuator/env")]
        public async Task Given_ForbiddenPath_When_Sending_Then_ReturnsForbiddenWithEmptyBody(string path)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Is.Empty);
            });
        }

        [TestCase("/api/health")]
        [TestCase("/mcp")]
        [TestCase("/api/users/123")]
        [TestCase("/robots")]
        [TestCase("/wp-admin")]
        [TestCase("/wp-admin/users")]
        [TestCase("/app")]
        [TestCase("/app/x")]
        [TestCase("/env2")]
        [TestCase("/configx")]
        [TestCase("/graphqlx")]
        [TestCase("/.env/")]
        [TestCase("/healthz")]
        [TestCase("/api/health?verbose=true")]
        public async Task Given_SafePath_When_Sending_Then_ReturnsEndpointResponse(string path)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("/%2Eenv", Description = "EncodedDot")]
        [TestCase("/%252eenv", Description = "DoubleEncodedDot")]
        [TestCase("/.ENV", Description = "UppercaseExtension")]
        [TestCase("/WP-ADMIN/", Description = "UppercasePath")]
        [TestCase("/api/../.env", Description = "TraversalThenEnv")]
        [TestCase("/%2e%2e/.env", Description = "EncodedTraversal")]
        [TestCase("/foo/.env", Description = "NestedEnv")]
        [TestCase("/core/.env", Description = "CoreNestedEnv")]
        [TestCase("/x/.git/y", Description = "NestedGit")]
        public async Task Given_EncodedOrCasedForbiddenPath_When_Sending_Then_ReturnsForbidden(string path)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase("?file=../../../etc/passwd", Description = "PathTraversalFile")]
        [TestCase("?file%EF%BC%9D../../../etc/passwd", Description = "FullwidthEqualsTraversal")]
        [TestCase("?raw??", Description = "RawDoubleQuestionMark")]
        [TestCase("?rest_route=/wp/v2/users", Description = "WordPressRestRouteUsers")]
        [TestCase("?rest_route=/batch/v1", Description = "WordPressRestRouteBatch")]
        [TestCase("?XDEBUG_SESSION_START=phpstorm", Description = "XdebugSession")]
        [TestCase("?page=gravitysmtp-settings", Description = "GravitySmtpSettings")]
        [TestCase("?app_vl=1.2.3", Description = "AppVlAlone")]
        [TestCase("?app_vl=", Description = "AppVlEmpty")]
        public async Task Given_ForbiddenQueryPattern_When_Sending_Then_ReturnsForbidden(string queryString)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/search" + queryString,
                TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase("?app_vl=1.2.3&other=x", Description = "AppVlWithTrailingParam")]
        [TestCase("?other=x&app_vl=1.2.3", Description = "AppVlWithLeadingParam")]
        [TestCase("?q=hello", Description = "OrdinaryQuery")]
        [TestCase("?file=readme.txt", Description = "OrdinaryFileParam")]
        public async Task Given_SafeQueryPattern_When_Sending_Then_ReturnsEndpointResponse(string queryString)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(
                "/search" + queryString,
                TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("Mozilla/5.0 Chrome/143.0.0.0 Safari/537.36", Description = "Chrome143")]
        [TestCase("InternetMeasurement/1.0", Description = "InternetMeasurement")]
        [TestCase("OAI-SearchBot/1.0", Description = "OaiSearchBot")]
        [TestCase("SecurityScanner/2.0", Description = "SecurityScanner")]
        [TestCase("securityscanner/9.9", Description = "LowercaseSecurityScanner")]
        [TestCase("BOT Chrome/143.0.0.0 extra", Description = "ForbiddenKeywordInsideValue")]
        public async Task Given_ForbiddenUserAgent_When_Sending_Then_ReturnsForbidden(string userAgent)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.UserAgent.ParseAdd(userAgent);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase("Mozilla/5.0 Chrome/120.0.0.0", Description = "OlderChrome")]
        [TestCase("MyApp/1.0 (Linux; compatible)", Description = "CustomClient")]
        [TestCase("curl/8.0", Description = "Curl")]
        public async Task Given_SafeUserAgent_When_Sending_Then_ReturnsEndpointResponse(string userAgent)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.UserAgent.ParseAdd(userAgent);

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_MissingUserAgentAndSafePath_When_Sending_Then_ReturnsEndpointResponse()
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
        public async Task Given_ForbiddenClientHints_When_Sending_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add("sec-ch-ua", "\".Not/A)Brand\";v=\"99\"");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_ForbiddenClientHintsInLowercase_When_Sending_Then_ReturnsForbidden()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add("Sec-CH-UA", "\".not/a)brand\";v=\"99\"");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase("oai-searchbot(at)openai.com", Description = "Exact")]
        [TestCase("OAI-SEARCHBOT(AT)OPENAI.COM", Description = "Uppercase")]
        public async Task Given_ForbiddenFromHeader_When_Sending_Then_ReturnsForbidden(string fromHeader)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add("From", fromHeader);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_SafeFromHeader_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());
            request.Headers.Add("From", "IlarionPintilie@example.com");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("formerlying.com", Description = "ExactHost")]
        [TestCase("mail.uber-uk.online", Description = "KnownBadHost")]
        [TestCase("tor-exit-read-me.dfri.se", Description = "TorExitDfri")]
        [TestCase("any.subdomain.dfri.se", Description = "SubdomainDfri")]
        [TestCase("tor-exit-node.example.com", Description = "TorDashExit")]
        [TestCase("someexit-tor.example.net", Description = "ExitDashTor")]
        [TestCase("1.exit.tor.network.org", Description = "ExitDotTor")]
        public async Task Given_ForbiddenResolvedHostname_When_Sending_Then_ReturnsForbidden(string hostname)
        {
            using TestApplication application = await BuildAsync(hostname);
            HttpRequestMessage request = TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_EmptyHostnameResolution_When_Sending_Then_ReturnsEndpointResponse()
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
        public async Task Given_SafeHostnameResolution_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync("client.example.com");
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
        public async Task Given_ForbiddenRequest_When_Sending_Then_BansIpAddressForSubsequentSafeRequest()
        {
            using TestApplication application = await BuildAsync();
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
        public async Task Given_BannedIpAddress_When_SendingOtherForbiddenPath_Then_StillForbidden()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            HttpResponseMessage first = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/.env", ipAddress));
            HttpResponseMessage second = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/wp-config.php", ipAddress));

            Assert.Multiple(() =>
            {
                Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            });
        }

        [Test]
        public async Task Given_BannedIpAddress_When_SendingFromDifferentIp_Then_DifferentIpUnaffected()
        {
            using TestApplication application = await BuildAsync();
            string bannedIp = TestHttpRequests.NextIpAddress();
            HttpResponseMessage forbidden = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/.env", bannedIp));
            HttpResponseMessage otherClient = await application.Client.SendAsync(
                TestHttpRequests.CreateValid("/api/health", TestHttpRequests.NextIpAddress()));
            string body = await otherClient.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(otherClient.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_ManySafeRequestsFromSameIp_When_Sending_Then_AllSucceed()
        {
            using TestApplication application = await BuildAsync();
            string ipAddress = TestHttpRequests.NextIpAddress();
            List<HttpResponseMessage> responses = [];

            for (int index = 0; index < 10; index++)
            {
                HttpResponseMessage response = await application.Client.SendAsync(
                    TestHttpRequests.CreateValid("/api/health", ipAddress));
                responses.Add(response);
            }

            Assert.That(responses.All(response => response.StatusCode == HttpStatusCode.OK), Is.True);

            foreach (HttpResponseMessage response in responses)
            {
                response.Dispose();
            }
        }

        [TestCase("HEAD", Description = "Head")]
        [TestCase("OPTIONS", Description = "Options")]
        [TestCase("TRACE", Description = "Trace")]
        [TestCase("CONNECT", Description = "Connect")]
        public async Task Given_RootRequestWithUnsafeVerb_When_Sending_Then_ReturnsForbidden(string method)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = new HttpMethod(method);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [TestCase("GET", Description = "GetEmptyRoot")]
        [TestCase("POST", Description = "PostEmptyRoot")]
        [TestCase("PUT", Description = "PutEmptyRoot")]
        [TestCase("DELETE", Description = "DeleteEmptyRoot")]
        [TestCase("PATCH", Description = "PatchEmptyRoot")]
        public async Task Given_RootRequestWithoutBodyOrQuery_When_Sending_Then_ReturnsForbidden(string method)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = new HttpMethod(method);

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        [Test]
        public async Task Given_RootPostWithBody_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent("{\"ok\":true}");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_RootGetWithQuery_When_Sending_Then_ReturnsEndpointResponse()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/?search=something", TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [Test]
        public async Task Given_RootPutWithBody_When_Sending_Then_ReturnsEndpointResponseAndPreservesBodyForEndpoint()
        {
            using TestApplication application = await new TestServerBuilder()
                .WithScannerProtection()
                .WithEndpoint("endpoint")
                .StartAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Put;
            request.Content = new StringContent("payload");

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("endpoint"));
            });
        }

        [TestCase("GET", "/api/health", Description = "GetSafe")]
        [TestCase("POST", "/api/health", Description = "PostSafe")]
        [TestCase("PUT", "/api/health", Description = "PutSafe")]
        [TestCase("DELETE", "/api/health", Description = "DeleteSafe")]
        [TestCase("PATCH", "/api/health", Description = "PatchSafe")]
        public async Task Given_SafeVerbsOnNonRootPath_When_Sending_Then_ReturnsEndpointResponse(string method, string path)
        {
            using TestApplication application = await BuildAsync();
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

        [Test]
        public async Task Given_ForbiddenPathWithSafeMethodPost_When_Sending_Then_StillReturnsForbidden()
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid("/.env", TestHttpRequests.NextIpAddress());
            request.Method = HttpMethod.Post;
            request.Content = new StringContent("x=1");

            HttpResponseMessage response = await application.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        private static async Task<TestApplication> BuildAsync(string? hostname = null)
        {
            TestServerBuilder builder = new TestServerBuilder().WithScannerProtection();

            if (hostname is not null)
            {
                builder.WithHostnameResolver(_ => [hostname]);
            }

            return await builder.StartAsync();
        }
    }
}
