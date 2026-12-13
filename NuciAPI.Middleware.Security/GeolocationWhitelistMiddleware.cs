using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using NuciAPI.Middleware;
using NuciWeb.Geolocation;

namespace NuciAPI.Middleware.Security
{
    internal sealed class GeolocationWhitelistMiddleware : NuciApiMiddleware
    {
        private const string CacheKeyPrefix = "nuciapi.middleware.geolocation-whitelist";

        private readonly IGeolocationLookup geolocationLookup;
        private readonly IMemoryCache memoryCache;
        private readonly TimeSpan lookupCacheDuration;
        private readonly HashSet<string> permittedCountryCodes;
        private readonly bool areRequestsPermittedWhenLookupFails;

        internal GeolocationWhitelistMiddleware(
            RequestDelegate next,
            IGeolocationLookup geolocationLookup,
            IMemoryCache memoryCache,
            GeolocationWhitelistSettings settings)
            : base(next)
        {
            ArgumentNullException.ThrowIfNull(geolocationLookup);
            ArgumentNullException.ThrowIfNull(memoryCache);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(settings.PermittedCountryCodes);

            if (settings.LookupCacheDuration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(settings.LookupCacheDuration));
            }

            this.geolocationLookup = geolocationLookup;
            this.memoryCache = memoryCache;
            lookupCacheDuration = settings.LookupCacheDuration;
            permittedCountryCodes = settings.GetPermittedCountryCodes();
            areRequestsPermittedWhenLookupFails = settings.AreRequestsPermittedWhenLookupFails;
        }

        public override async Task InvokeAsync(HttpContext context)
        {
            bool isPermitted = await IsPermittedAsync(context);

            if (!isPermitted)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                return;
            }

            await Next(context);
        }

        private async Task<bool> IsPermittedAsync(HttpContext context)
        {
            string clientIpAddress = GetClientIpAddress(context);

            if (string.IsNullOrWhiteSpace(clientIpAddress))
            {
                return false;
            }

            string cacheKey = GetCacheKey(clientIpAddress);

            if (memoryCache.TryGetValue(cacheKey, out bool cachedIsPermitted))
            {
                return cachedIsPermitted;
            }

            string? countryCode;

            try
            {
                countryCode = await GetCountryCodeAsync(clientIpAddress, context.RequestAborted);
            }
            catch (HttpRequestException)
            {
                return areRequestsPermittedWhenLookupFails;
            }
            catch (InvalidOperationException)
            {
                return areRequestsPermittedWhenLookupFails;
            }

            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return areRequestsPermittedWhenLookupFails;
            }

            bool isPermitted = permittedCountryCodes.Contains(countryCode);
            memoryCache.Set(cacheKey, isPermitted, lookupCacheDuration);

            return isPermitted;
        }

        private async Task<string?> GetCountryCodeAsync(
            string clientIpAddress,
            CancellationToken cancellationToken)
        {
            GeolocationResult result = await geolocationLookup.GetGeolocation(clientIpAddress, cancellationToken);

            if (result is null || !result.IsSuccessful)
            {
                return null;
            }

            return result.CountryCode;
        }

        private static string GetCacheKey(string clientIpAddress)
            => $"{CacheKeyPrefix}:{clientIpAddress}";
    }
}