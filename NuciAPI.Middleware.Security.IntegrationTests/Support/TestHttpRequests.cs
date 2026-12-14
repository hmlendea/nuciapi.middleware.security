using System;
using System.Net.Http;
using System.Threading;
using NuciAPI.Middleware;

namespace NuciAPI.Middleware.Security.IntegrationTests.Support
{
    internal static class TestHttpRequests
    {
        private static int ipAddressCounter;

        public static string NextIpAddress()
        {
            int value = Interlocked.Increment(ref ipAddressCounter) % 500;

            if (value < 250)
            {
                return $"198.51.100.{value + 1}";
            }

            return $"203.0.113.{value - 249}";
        }

        public static string CreateRequestId()
            => Guid.NewGuid().ToString().ToUpperInvariant();

        public static HttpRequestMessage Create(string path, string ipAddress, string method = "GET")
        {
            HttpRequestMessage request = new(new HttpMethod(method), path);
            request.Headers.Add("X-Forwarded-For", ipAddress);

            return request;
        }

        public static HttpRequestMessage CreateWithoutIpAddress(string path, string method = "GET")
            => new(new HttpMethod(method), path);

        public static HttpRequestMessage CreateValid(
            string path,
            string ipAddress,
            string? clientId = null,
            string? requestId = null,
            DateTimeOffset? timestamp = null)
        {
            HttpRequestMessage request = Create(path, ipAddress);
            AddValidHeaders(request, clientId, requestId, timestamp);

            return request;
        }

        public static void AddValidHeaders(
            HttpRequestMessage request,
            string? clientId = null,
            string? requestId = null,
            DateTimeOffset? timestamp = null)
        {
            request.Headers.Add(NuciApiHeaderNames.ClientId, clientId ?? "client-123");
            request.Headers.Add(NuciApiHeaderNames.RequestId, requestId ?? CreateRequestId());
            request.Headers.Add(NuciApiHeaderNames.Timestamp, (timestamp ?? DateTimeOffset.UtcNow).ToString("O"));
        }
    }
}
