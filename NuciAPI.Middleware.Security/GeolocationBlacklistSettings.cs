using System;
using System.Collections.Generic;
using System.Linq;

namespace NuciAPI.Middleware.Security
{
    /// <summary>
    /// Configures the geolocation blacklist enforced by the geolocation blacklist middleware.
    /// </summary>
    public sealed class GeolocationBlacklistSettings
    {
        /// <summary>
        /// Gets or sets the ISO 3166-1 alpha-2 country codes whose clients are blocked from reaching the API.
        /// </summary>
        public IEnumerable<string> BlockedCountryCodes { get; set; } = [];

        /// <summary>
        /// Gets or sets the duration for which a country decision is retained in the memory cache.
        /// </summary>
        public TimeSpan LookupCacheDuration { get; set; } = TimeSpan.FromHours(1);

        /// <summary>
        /// Gets or sets a value indicating whether requests are permitted when the geolocation lookup fails.
        /// Defaults to <see langword="true"/> so that only explicitly blocked countries are rejected.
        /// </summary>
        public bool AreRequestsPermittedWhenLookupFails { get; set; } = true;

        /// <summary>
        /// Gets the blocked country codes as a normalised collection of two-letter codes.
        /// </summary>
        /// <returns>The normalised blocked country codes.</returns>
        internal HashSet<string> GetBlockedCountryCodes()
            => new(
                BlockedCountryCodes.Select(code => code.Trim()),
                StringComparer.OrdinalIgnoreCase);
    }
}