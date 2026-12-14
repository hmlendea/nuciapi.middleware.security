using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NuciWeb.Geolocation;

namespace NuciAPI.Middleware.Security
{
    public static class NuciApiMiddlewareSecurityExtensions
    {
        /// <summary>
        /// Registers geolocation lookup and the country blacklist configuration.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="settings">The geolocation blacklist settings.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddNuciApiGeolocationBlacklist(
            this IServiceCollection services,
            GeolocationBlacklistSettings settings)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(settings);

            services.AddMemoryCache();
            services.AddSingleton(settings);
            services.AddSingleton<IGeolocationLookup, GeolocationLookup>();

            return services;
        }

        /// <summary>
        /// Registers geolocation lookup and a country blacklist.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="blockedCountryCodes">The blocked ISO 3166-1 alpha-2 country codes.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddNuciApiGeolocationBlacklist(
            this IServiceCollection services,
            params string[] blockedCountryCodes)
            => services.AddNuciApiGeolocationBlacklist(new GeolocationBlacklistSettings
            {
                BlockedCountryCodes = blockedCountryCodes,
            });

        /// <summary>
        /// Registers geolocation lookup and the country whitelist configuration.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="settings">The geolocation whitelist settings.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddNuciApiGeolocationWhitelist(
            this IServiceCollection services,
            GeolocationWhitelistSettings settings)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(settings);

            services.AddMemoryCache();
            services.AddSingleton(settings);
            services.AddSingleton<IGeolocationLookup, GeolocationLookup>();

            return services;
        }

        /// <summary>
        /// Registers geolocation lookup and a country whitelist.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="permittedCountryCodes">The permitted ISO 3166-1 alpha-2 country codes.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddNuciApiGeolocationWhitelist(
            this IServiceCollection services,
            params string[] permittedCountryCodes)
            => services.AddNuciApiGeolocationWhitelist(new GeolocationWhitelistSettings
            {
                PermittedCountryCodes = permittedCountryCodes,
            });

        public static IServiceCollection AddNuciApiScannerProtection(
            this IServiceCollection services)
        {
            services.AddMemoryCache();

            return services;
        }

        public static IServiceCollection AddNuciApiReplayProtection(
            this IServiceCollection services)
        {
            services.AddMemoryCache();

            return services;
        }

        public static IApplicationBuilder UseNuciApiHeaderValidation(
            this IApplicationBuilder app)
            => app.UseMiddleware<HeaderValidationMiddleware>();

        public static IApplicationBuilder UseNuciApiScannerProtection(
            this IApplicationBuilder app)
            => app.UseMiddleware<ScannerProtectionMiddleware>();

        public static IApplicationBuilder UseNuciApiReplayProtection(
            this IApplicationBuilder app)
            => app.UseMiddleware<ReplayProtectionMiddleware>();

        public static IApplicationBuilder UseNuciApiGeolocationBlacklist(
            this IApplicationBuilder app)
            => app.UseMiddleware<GeolocationBlacklistMiddleware>();

        public static IApplicationBuilder UseNuciApiGeolocationWhitelist(
            this IApplicationBuilder app)
            => app.UseMiddleware<GeolocationWhitelistMiddleware>();
    }
}