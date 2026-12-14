using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NuciAPI.Middleware.Security;
using NuciWeb.Geolocation;
using NUnit.Framework;

namespace NuciAPI.Middleware.UnitTests.Security
{
    [TestFixture]
    public sealed class NuciApiMiddlewareSecurityExtensionsTests
    {
        [Test]
        public void GivenServiceCollection_WhenAddingGeolocationWhitelistWithSettings_ThenRegistersSettingsAndLookup()
        {
            ServiceCollection services = new();
            GeolocationWhitelistSettings settings = new();

            IServiceCollection result = services.AddNuciApiGeolocationWhitelist(settings);
            ServiceProvider provider = result.BuildServiceProvider();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.SameAs(services));
                Assert.That(provider.GetService<GeolocationWhitelistSettings>(), Is.SameAs(settings));
                Assert.That(provider.GetService<IGeolocationLookup>(), Is.TypeOf<GeolocationLookup>());
                Assert.That(provider.GetService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(), Is.Not.Null);
            });
        }

        [Test]
        public void GivenServiceCollection_WhenAddingGeolocationWhitelistWithCountryCodes_ThenRegistersConfiguration()
        {
            ServiceCollection services = new();

            services.AddNuciApiGeolocationWhitelist("RO", "IS");

            GeolocationWhitelistSettings settings = services
                .BuildServiceProvider()
                .GetRequiredService<GeolocationWhitelistSettings>();

            Assert.That(settings.PermittedCountryCodes, Is.EquivalentTo(["RO", "IS"]));
        }

        [Test]
        public void GivenNullServiceCollection_WhenAddingGeolocationWhitelist_ThenThrowsArgumentNullException()
            => Assert.That(
                () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationWhitelist(
                    null!,
                    new GeolocationWhitelistSettings()),
                Throws.ArgumentNullException);

        [Test]
        public void GivenNullSettings_WhenAddingGeolocationWhitelist_ThenThrowsArgumentNullException()
            => Assert.That(
                () => new ServiceCollection().AddNuciApiGeolocationWhitelist((GeolocationWhitelistSettings)null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenServiceCollection_WhenAddingGeolocationBlacklistWithSettings_ThenRegistersSettingsAndLookup()
        {
            ServiceCollection services = new();
            GeolocationBlacklistSettings settings = new();

            IServiceCollection result = services.AddNuciApiGeolocationBlacklist(settings);
            ServiceProvider provider = result.BuildServiceProvider();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.SameAs(services));
                Assert.That(provider.GetService<GeolocationBlacklistSettings>(), Is.SameAs(settings));
                Assert.That(provider.GetService<IGeolocationLookup>(), Is.TypeOf<GeolocationLookup>());
                Assert.That(provider.GetService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(), Is.Not.Null);
            });
        }

        [Test]
        public void GivenServiceCollection_WhenAddingGeolocationBlacklistWithCountryCodes_ThenRegistersConfiguration()
        {
            ServiceCollection services = new();

            services.AddNuciApiGeolocationBlacklist("IS", "KP");

            GeolocationBlacklistSettings settings = services
                .BuildServiceProvider()
                .GetRequiredService<GeolocationBlacklistSettings>();

            Assert.That(settings.BlockedCountryCodes, Is.EquivalentTo(["IS", "KP"]));
        }

        [Test]
        public void GivenNullServiceCollection_WhenAddingGeolocationBlacklist_ThenThrowsArgumentNullException()
            => Assert.That(
                () => NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationBlacklist(
                    null!,
                    new GeolocationBlacklistSettings()),
                Throws.ArgumentNullException);

        [Test]
        public void GivenNullSettings_WhenAddingGeolocationBlacklist_ThenThrowsArgumentNullException()
            => Assert.That(
                () => new ServiceCollection().AddNuciApiGeolocationBlacklist((GeolocationBlacklistSettings)null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenServiceCollection_WhenAddingScannerProtection_ThenRegistersMemoryCache()
        {
            IServiceCollection result = new ServiceCollection().AddNuciApiScannerProtection();

            Assert.That(result.BuildServiceProvider().GetService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(), Is.Not.Null);
        }

        [Test]
        public void GivenServiceCollection_WhenAddingReplayProtection_ThenRegistersMemoryCache()
        {
            IServiceCollection result = new ServiceCollection().AddNuciApiReplayProtection();

            Assert.That(result.BuildServiceProvider().GetService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(), Is.Not.Null);
        }

        [Test]
        public void GivenApplicationBuilder_WhenUsingHeaderValidation_ThenReturnsSameBuilder()
        {
            ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
            ApplicationBuilder application = new(provider);

            IApplicationBuilder result = application.UseNuciApiHeaderValidation();

            Assert.That(result, Is.SameAs(application));
        }
    }
}
