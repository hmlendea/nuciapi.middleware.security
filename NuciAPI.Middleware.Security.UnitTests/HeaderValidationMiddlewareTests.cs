using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NuciAPI.Middleware.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class HeaderValidationMiddlewareTests
    {
        [Test]
        public async Task Given_ValidHeaders_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });

            await middleware.InvokeAsync(CreateValidContext());

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public void Given_ShortClientId_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.ClientId] = "abc";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void Given_LowercaseRequestId_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.RequestId] = Guid.NewGuid().ToString();

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void Given_InvalidTimestamp_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = "not-a-timestamp";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public async Task Given_TimestampWithOffsetAndFractionalSeconds_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = "2026-04-20T19:47:31.1399715+03:00";

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_UtcTimestampWithFractionalSeconds_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = "2026-04-20T16:43:12.7720000Z";

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public void Given_NullNextDelegate_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new HeaderValidationMiddleware(null!),
                Throws.ArgumentNullException);

        [Test]
        public void Given_MissingClientIdHeader_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers.Remove(NuciApiHeaderNames.ClientId);

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void Given_MissingRequestIdHeader_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers.Remove(NuciApiHeaderNames.RequestId);

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void Given_MissingTimestampHeader_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers.Remove(NuciApiHeaderNames.Timestamp);

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public async Task Given_ClientIdOfExactlyFourCharacters_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.ClientId] = "abcd";

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public void Given_NonGuidRequestId_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.RequestId] = "NOT-A-VALID-GUID";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        public void Given_MixedCaseRequestId_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.RequestId] = "550E8400-E29B-41D4-a716-446655440000";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        [TestCase("")]
        [TestCase("  ")]
        [TestCase("   ")]
        public void Given_ShortOrWhitespaceClientId_When_InvokeAsync_Then_ThrowsBadHttpRequestException(string clientId)
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.ClientId] = clientId;

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        [Test]
        [TestCase("{00000000-0000-0000-0000-000000000001}")]
        [TestCase("00000000000000000000000000000001")]
        [TestCase("00000000-0000-0000-0000-000000000001")]
        public async Task Given_GuidRequestIdInAcceptedFormat_When_InvokeAsync_Then_InvokesNextDelegate(string requestId)
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.RequestId] = requestId;

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        [TestCase("2026-04-20")]
        [TestCase("2026-04-20T19:47:31Z")]
        [TestCase("2026-04-20 19:47:31")]
        public async Task Given_ParseableTimestamp_When_InvokeAsync_Then_InvokesNextDelegate(string timestamp)
        {
            bool wasInvoked = false;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = timestamp;

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public void Given_AllHeadersInvalid_When_InvokeAsync_Then_ThrowsClientIdExceptionFirst()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = new();

            BadHttpRequestException? exception = Assert.ThrowsAsync<BadHttpRequestException>(
                async () => await middleware.InvokeAsync(context));

            Assert.That(exception!.Message, Does.Contain(NuciApiHeaderNames.ClientId));
        }

        [Test]
        public void Given_OnlyRequestIdInvalid_When_InvokeAsync_Then_ExceptionMentionsRequestId()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.RequestId] = "NOT-A-GUID";

            BadHttpRequestException? exception = Assert.ThrowsAsync<BadHttpRequestException>(
                async () => await middleware.InvokeAsync(context));

            Assert.That(exception!.Message, Does.Contain(NuciApiHeaderNames.RequestId));
        }

        [Test]
        public void Given_OnlyTimestampInvalid_When_InvokeAsync_Then_ExceptionMentionsTimestamp()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = "nope";

            BadHttpRequestException? exception = Assert.ThrowsAsync<BadHttpRequestException>(
                async () => await middleware.InvokeAsync(context));

            Assert.That(exception!.Message, Does.Contain(NuciApiHeaderNames.Timestamp));
        }

        [Test]
        public void Given_InvalidHeaders_When_InvokeAsync_Then_DoesNotInvokeNextDelegate()
        {
            int invocationCount = 0;
            HeaderValidationMiddleware middleware = new(_ =>
            {
                invocationCount += 1;
                return Task.CompletedTask;
            });
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.ClientId] = "abc";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
            Assert.That(invocationCount, Is.Zero);
        }

        [Test]
        public void Given_WhitespaceTimestamp_When_InvokeAsync_Then_ThrowsBadHttpRequestException()
        {
            HeaderValidationMiddleware middleware = new(_ => Task.CompletedTask);
            DefaultHttpContext context = CreateValidContext();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = "   ";

            Assert.ThrowsAsync<BadHttpRequestException>(async () => await middleware.InvokeAsync(context));
        }

        private static DefaultHttpContext CreateValidContext()
        {
            DefaultHttpContext context = new();
            context.Request.Headers[NuciApiHeaderNames.ClientId] = "client-123";
            context.Request.Headers[NuciApiHeaderNames.RequestId] = Guid.NewGuid().ToString().ToUpperInvariant();
            context.Request.Headers[NuciApiHeaderNames.Timestamp] = DateTimeOffset.UtcNow.ToString("O");

            return context;
        }
    }
}