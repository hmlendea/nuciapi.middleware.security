using System;
using NuciAPI.Middleware.Security;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class GeolocationWhitelistSettingsTests
    {
        [Test]
        public void GivenCountryCodesWithWhitespace_WhenGettingPermittedCountryCodes_ThenTrimsCodes()
        {
            GeolocationWhitelistSettings settings = new()
            {
                PermittedCountryCodes = [" RO ", "IS"],
            };

            Assert.That(settings.GetPermittedCountryCodes(), Is.EquivalentTo(["RO", "IS"]));
        }

        [Test]
        public void GivenCountryCodesWithDifferentCase_WhenGettingPermittedCountryCodes_ThenComparisonIsCaseInsensitive()
        {
            GeolocationWhitelistSettings settings = new()
            {
                PermittedCountryCodes = ["ro"],
            };

            Assert.That(settings.GetPermittedCountryCodes().Contains("RO"), Is.True);
        }

        [Test]
        public void GivenDuplicateCountryCodes_WhenGettingPermittedCountryCodes_ThenReturnsOneEntry()
        {
            GeolocationWhitelistSettings settings = new()
            {
                PermittedCountryCodes = ["RO", "ro", " RO "],
            };

            Assert.That(settings.GetPermittedCountryCodes(), Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenNoCountryCodes_WhenGettingPermittedCountryCodes_ThenReturnsEmptyCollection()
        {
            GeolocationWhitelistSettings settings = new();

            Assert.That(settings.GetPermittedCountryCodes(), Is.Empty);
        }

        [Test]
        public void GivenDefaultSettings_WhenConstructing_ThenUsesOneHourCacheDuration()
            => Assert.That(
                new GeolocationWhitelistSettings().LookupCacheDuration,
                Is.EqualTo(TimeSpan.FromHours(1)));

        [Test]
        public void GivenDefaultSettings_WhenConstructing_ThenPermitsRequestsWhenLookupFails()
            => Assert.That(
                new GeolocationWhitelistSettings().AreRequestsPermittedWhenLookupFails,
                Is.True);

        [Test]
        public void GivenNullCountryCodes_WhenGettingPermittedCountryCodes_ThenThrowsArgumentNullException()
        {
            GeolocationWhitelistSettings settings = new()
            {
                PermittedCountryCodes = null!,
            };

            Assert.That(
                () => settings.GetPermittedCountryCodes(),
                Throws.ArgumentNullException);
        }
    }
}
