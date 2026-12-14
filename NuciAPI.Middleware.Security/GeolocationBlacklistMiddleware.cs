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
    internal sealed class GeolocationBlacklistMiddleware : NuciApiMiddleware
    {
        private const string CacheKeyPrefix = "nuciapi.middleware.geolocation-blacklist";

        private readonly IGeolocationLookup geolocationLookup;
        private readonly IMemoryCache memoryCache;
        private readonly TimeSpan lookupCacheDuration;
        private readonly HashSet<string> blockedCountryCodes;
        private readonly bool areRequestsBlockedWhenLookupFails;

        internal GeolocationBlacklistMiddleware(
            RequestDelegate next,
            IGeolocationLookup geolocationLookup,
            IMemoryCache memoryCache,
            GeolocationBlacklistSettings settings)
            : base(next)
        {
            ArgumentNullException.ThrowIfNull(geolocationLookup);
            ArgumentNullException.ThrowIfNull(memoryCache);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(settings.BlockedCountryCodes);

            if (settings.LookupCacheDuration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(settings.LookupCacheDuration));
            }

            this.geolocationLookup = geolocationLookup;
            this.memoryCache = memoryCache;
            lookupCacheDuration = settings.LookupCacheDuration;
            blockedCountryCodes = settings.GetBlockedCountryCodes();
            areRequestsBlockedWhenLookupFails = !settings.AreRequestsPermittedWhenLookupFails;
        }

        public override async Task InvokeAsync(HttpContext context)
        {
            bool isBlocked = await IsBlockedAsync(context);

            if (isBlocked)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                return;
            }

            await Next(context);
        }

        private async Task<bool> IsBlockedAsync(HttpContext context)
        {
            string clientIpAddress = GetClientIpAddress(context);

            if (string.IsNullOrWhiteSpace(clientIpAddress))
            {
                return areRequestsBlockedWhenLookupFails;
            }

            string cacheKey = GetCacheKey(clientIpAddress);

            if (memoryCache.TryGetValue(cacheKey, out bool cachedIsBlocked))
            {
                return cachedIsBlocked;
            }

            string? countryCode;

            try
            {
                countryCode = await GetCountryCodeAsync(clientIpAddress, context.RequestAborted);
            }
            catch (HttpRequestException)
            {
                return areRequestsBlockedWhenLookupFails;
            }
            catch (InvalidOperationException)
            {
                return areRequestsBlockedWhenLookupFails;
            }

            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return areRequestsBlockedWhenLookupFails;
            }

            bool isBlocked = blockedCountryCodes.Contains(countryCode);
            memoryCache.Set(cacheKey, isBlocked, lookupCacheDuration);

            return isBlocked;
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