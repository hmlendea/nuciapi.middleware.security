using System;
using NuciAPI.Middleware.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class GeolocationBlacklistSettingsTests
    {
        [Test]
        public void GivenCountryCodesWithWhitespace_WhenGettingBlockedCountryCodes_ThenTrimsCodes()
        {
            GeolocationBlacklistSettings settings = new()
            {
                BlockedCountryCodes = [" IS ", "RO"],
            };

            Assert.That(settings.GetBlockedCountryCodes(), Is.EquivalentTo(["IS", "RO"]));
        }

        [Test]
        public void GivenCountryCodesWithDifferentCase_WhenGettingBlockedCountryCodes_ThenComparisonIsCaseInsensitive()
        {
            GeolocationBlacklistSettings settings = new()
            {
                BlockedCountryCodes = ["is"],
            };

            Assert.That(settings.GetBlockedCountryCodes().Contains("IS"), Is.True);
        }

        [Test]
        public void GivenDuplicateCountryCodes_WhenGettingBlockedCountryCodes_ThenReturnsOneEntry()
        {
            GeolocationBlacklistSettings settings = new()
            {
                BlockedCountryCodes = ["IS", "is", " IS "],
            };

            Assert.That(settings.GetBlockedCountryCodes(), Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenNoCountryCodes_WhenGettingBlockedCountryCodes_ThenReturnsEmptyCollection()
        {
            GeolocationBlacklistSettings settings = new();

            Assert.That(settings.GetBlockedCountryCodes(), Is.Empty);
        }

        [Test]
        public void GivenDefaultSettings_WhenConstructing_ThenUsesOneHourCacheDuration()
            => Assert.That(
                new GeolocationBlacklistSettings().LookupCacheDuration,
                Is.EqualTo(TimeSpan.FromHours(1)));

        [Test]
        public void GivenDefaultSettings_WhenConstructing_ThenPermitsRequestsWhenLookupFails()
            => Assert.That(
                new GeolocationBlacklistSettings().AreRequestsPermittedWhenLookupFails,
                Is.True);

        [Test]
        public void GivenNullCountryCodes_WhenGettingBlockedCountryCodes_ThenThrowsArgumentNullException()
        {
            GeolocationBlacklistSettings settings = new()
            {
                BlockedCountryCodes = null!,
            };

            Assert.That(
                () => settings.GetBlockedCountryCodes(),
                Throws.ArgumentNullException);
        }
    }
}