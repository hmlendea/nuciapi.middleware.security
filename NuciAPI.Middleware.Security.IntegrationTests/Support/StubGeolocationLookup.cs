using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NuciWeb.Geolocation;

namespace NuciAPI.Middleware.Security.IntegrationTests.Support
{
    internal sealed class StubGeolocationLookup : IGeolocationLookup
    {
        private readonly Lock syncRoot = new();
        private readonly List<string> lookups = [];

        public Func<string, GeolocationResult?> ResultFactory { get; set; }
            = _ => new GeolocationResult { Status = "success", CountryCode = "RO" };

        public Func<string, Exception?>? ExceptionFactory { get; set; }

        public int LookupCount
        {
            get
            {
                lock (syncRoot)
                {
                    return lookups.Count;
                }
            }
        }

        public IReadOnlyList<string> Lookups
        {
            get
            {
                lock (syncRoot)
                {
                    return [.. lookups];
                }
            }
        }

        public Task<GeolocationResult> GetGeolocation(string ipAddress)
        {
            lock (syncRoot)
            {
                lookups.Add(ipAddress);
            }

            Exception? exception = ExceptionFactory?.Invoke(ipAddress);

            if (exception is not null)
            {
                return Task.FromException<GeolocationResult>(exception);
            }

            return Task.FromResult(ResultFactory(ipAddress)!);
        }

        public Task<GeolocationResult> GetGeolocation(string ipAddress, CancellationToken cancellationToken)
            => GetGeolocation(ipAddress);
    }
}
