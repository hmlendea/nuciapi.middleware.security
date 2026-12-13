using System;
using System.Collections.Generic;
using System.Linq;

namespace NuciAPI.Middleware.Security
{
    /// <summary>
    /// Configures the geolocation whitelist enforced by the geolocation whitelist middleware.
    /// </summary>
    public sealed class GeolocationWhitelistSettings
    {
        /// <summary>
        /// Gets or sets the ISO 3166-1 alpha-2 country codes whose clients are permitted to reach the API.
        /// </summary>
        public IEnumerable<string> PermittedCountryCodes { get; set; } = [];

        /// <summary>
        /// Gets or sets the duration for which a country decision is retained in the memory cache.
        /// </summary>
        public TimeSpan LookupCacheDuration { get; set; } = TimeSpan.FromHours(1);

        /// <summary>
        /// Gets or sets a value indicating whether requests are permitted when the geolocation lookup fails.
        /// Defaults to <see langword="true"/>, so that provider outages do not reject legitimate traffic.
        /// </summary>
        public bool AreRequestsPermittedWhenLookupFails { get; set; } = true;

        /// <summary>
        /// Gets the permitted country codes as a normalised collection of two-letter codes.
        /// </summary>
        /// <returns>The normalised permitted country codes.</returns>
        internal HashSet<string> GetPermittedCountryCodes()
            => new(
                PermittedCountryCodes.Select(code => code.Trim()),
                StringComparer.OrdinalIgnoreCase);
    }
}