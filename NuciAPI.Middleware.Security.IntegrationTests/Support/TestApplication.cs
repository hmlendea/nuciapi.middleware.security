using System;
using System.Net.Http;
using Microsoft.Extensions.Hosting;

namespace NuciAPI.Middleware.Security.IntegrationTests.Support
{
    internal sealed class TestApplication : IDisposable
    {
        private readonly IHost host;

        public TestApplication(IHost host, HttpClient client, StubGeolocationLookup geolocation)
        {
            this.host = host;
            Client = client;
            Geolocation = geolocation;
        }

        public HttpClient Client { get; }

        public StubGeolocationLookup Geolocation { get; }

        public void Dispose()
        {
            Client.Dispose();
            host.StopAsync().GetAwaiter().GetResult();
            host.Dispose();
        }
    }
}
