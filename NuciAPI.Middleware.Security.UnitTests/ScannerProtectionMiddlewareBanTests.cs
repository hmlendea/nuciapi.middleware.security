using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NuciAPI.Middleware.UnitTests.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.UnitTests
{
    [TestFixture]
    public sealed class ScannerProtectionMiddlewareBanTests
    {
        [Test]
        public async Task Given_ForbiddenPath_When_InvokeAsync_Then_CachesBannedIpAddressForKey()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.70", "/.env");

            await middleware.InvokeAsync(context);

            RecordingMemoryCache.CacheEntrySnapshot entry = memoryCache.GetEntry("nuciapi.middleware.banned-ip:198.51.100.70");
            Assert.Multiple(() =>
            {
                Assert.That(entry.Value, Is.True);
                Assert.That(entry.AbsoluteExpirationRelativeToNow, Is.EqualTo(TimeSpan.FromHours(10)));
            });
        }

        [Test]
        public async Task Given_ForbiddenPath_When_InvokeAsync_Then_BanAppliesOnlyToTheOffendingIpAddress()
        {
            RecordingMemoryCache memoryCache = new();
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache);

            await middleware.InvokeAsync(CreateContext("198.51.100.71", "/.env"));
            await middleware.InvokeAsync(CreateContext("198.51.100.72", "/api/health"));

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_PreBannedIpAddress_When_InvokeAsync_Then_DoesNotBanAgainOrEvaluateRequest()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);

            await middleware.InvokeAsync(CreateContext("198.51.100.73", "/.env"));
            int entryCountAfterFirstBan = memoryCache.Entries.Count;

            DefaultHttpContext context = CreateContext("198.51.100.73", "/.env");
            await middleware.InvokeAsync(context);

            Assert.Multiple(() =>
            {
                Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
                Assert.That(memoryCache.Entries, Has.Count.EqualTo(entryCountAfterFirstBan));
            });
        }

        [Test]
        public async Task Given_MissingClientIpAddress_When_InvokeAsync_Then_DoesNotCacheBan()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = new();
            context.Request.Path = "/.env";

            await middleware.InvokeAsync(context);

            Assert.Multiple(() =>
            {
                Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
                Assert.That(memoryCache.Entries, Is.Empty);
            });
        }

        [Test]
        [TestCase("/%2Eenv")]
        [TestCase("/%2e%65%6E%76")]
        [TestCase("/.ENV")]
        [TestCase("/.Env")]
        public async Task Given_UrlEncodedForbiddenPath_When_InvokeAsync_Then_BlocksRequest(string path)
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.74", path);

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase("/.github/workflows/ci.yml")]
        [TestCase("/.github/workflows/release.yml")]
        public async Task Given_ExactPathWithLookalikeSuffix_When_InvokeAsync_Then_BlocksRequest(string path)
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.75", path);

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase("/health")]
        [TestCase("/api/users/198.51.100.1")]
        [TestCase("/assets/app.css")]
        public async Task Given_OrdinaryPath_When_InvokeAsync_Then_DoesNotCacheBan(string path)
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);

            await middleware.InvokeAsync(CreateContext("198.51.100.76", path));

            Assert.That(memoryCache.Entries, Is.Empty);
        }

        [Test]
        public async Task Given_RootPostRequestWithQueryButNoBody_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            RecordingMemoryCache memoryCache = new();
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.77", "/");
            context.Request.Method = HttpMethods.Post;
            context.Request.QueryString = new QueryString("?action=ping");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_RootRequestWithContentLengthZero_When_InvokeAsync_Then_BlocksRequest()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.78", "/");
            context.Request.Method = HttpMethods.Post;
            context.Request.Body = new MemoryStream();
            context.Request.ContentLength = 0;

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_SecondHostnameIsForbidden_When_InvokeAsync_Then_BlocksRequest()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(
                _ => Task.CompletedTask,
                memoryCache,
                _ => new List<string> { "safe.example.com", "tor-exit-node.example.com" });

            DefaultHttpContext context = CreateContext("198.51.100.79", "/api/health");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_NullHostnameList_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            RecordingMemoryCache memoryCache = new();
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache,
                _ => null!);

            DefaultHttpContext context = CreateContext("198.51.100.80", "/api/health");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_ForbiddenPathBody_When_InvokeAsync_Then_DoesNotInvokeNextDelegate()
        {
            RecordingMemoryCache memoryCache = new();
            int invocationCount = 0;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    invocationCount += 1;
                    return Task.CompletedTask;
                },
                memoryCache);

            await middleware.InvokeAsync(CreateContext("198.51.100.81", "/.env"));

            Assert.That(invocationCount, Is.Zero);
        }

        [Test]
        public async Task Given_ForbiddenUserAgentWithDifferentCase_When_InvokeAsync_Then_BlocksRequest()
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.82", "/api/health");
            context.Request.Headers["User-Agent"] = "oaI-SeArcHbOt/1.0";

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase("?rest_route=/wp/v2/users")]
        [TestCase("?rest_route=/wp/v2/users/")]
        [TestCase("?page=gravitysmtp-settings")]
        public async Task Given_ForbiddenQueryPattern_When_InvokeAsync_Then_BlocksRequest(string queryString)
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.83",
                "/search",
                queryString: new QueryString(queryString));

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase("?file=../../etc/passwd")]
        [TestCase("?other=x&file=../../etc/passwd")]
        public async Task Given_FileTraversalQuery_When_InvokeAsync_Then_BlocksRequest(string queryString)
        {
            RecordingMemoryCache memoryCache = new();
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.84",
                "/download",
                queryString: new QueryString(queryString));

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_ForbiddenPathWithQueryString_When_InvokeAsync_Then_InvokesNextDelegateForSafeQuery()
        {
            RecordingMemoryCache memoryCache = new();
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.85",
                "/api/health",
                queryString: new QueryString("?verbose=true"));

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_EmptyPath_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            RecordingMemoryCache memoryCache = new();
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.86", string.Empty);

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        private static DefaultHttpContext CreateContext(
            string ipAddress,
            string path,
            string method = "GET",
            QueryString queryString = default,
            string? body = null)
        {
            DefaultHttpContext context = new();
            context.Request.Method = method;
            context.Request.Path = path;
            context.Request.QueryString = queryString;
            context.Request.Headers["X-Forwarded-For"] = ipAddress;

            if (body is not null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                context.Request.Body = new MemoryStream(bytes);
                context.Request.ContentLength = bytes.Length;
            }

            return context;
        }
    }
}
