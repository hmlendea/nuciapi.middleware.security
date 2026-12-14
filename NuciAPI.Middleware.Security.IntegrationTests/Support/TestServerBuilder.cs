using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NuciWeb.Geolocation;

namespace NuciAPI.Middleware.Security.IntegrationTests.Support
{
    internal sealed class TestServerBuilder
    {
        private readonly List<Action<IServiceCollection>> serviceConfigurators = [];
        private readonly List<Action<IApplicationBuilder>> pipelineConfigurators = [];
        private readonly StubGeolocationLookup geolocation = new();
        private Func<string, List<string>> hostnameResolver = _ => [];
        private string endpointBody = "endpoint";

        public TestServerBuilder WithHeaderValidation()
        {
            pipelineConfigurators.Add(application => application.UseNuciApiHeaderValidation());

            return this;
        }

        public TestServerBuilder WithScannerProtection()
        {
            serviceConfigurators.Add(services => services.AddNuciApiScannerProtection());
            pipelineConfigurators.Add(application => application.UseNuciApiScannerProtection());

            return this;
        }

        public TestServerBuilder WithReplayProtection()
        {
            serviceConfigurators.Add(services => services.AddNuciApiReplayProtection());
            pipelineConfigurators.Add(application => application.UseNuciApiReplayProtection());

            return this;
        }

        public TestServerBuilder WithGeolocationWhitelist(GeolocationWhitelistSettings settings)
        {
            serviceConfigurators.Add(services => services.AddNuciApiGeolocationWhitelist(settings));
            pipelineConfigurators.Add(application => application.UseNuciApiGeolocationWhitelist());

            return this;
        }

        public TestServerBuilder WithGeolocationWhitelist(params string[] permittedCountryCodes)
            => WithGeolocationWhitelist(new GeolocationWhitelistSettings
            {
                PermittedCountryCodes = permittedCountryCodes,
            });

        public TestServerBuilder WithGeolocationBlacklist(GeolocationBlacklistSettings settings)
        {
            serviceConfigurators.Add(services => services.AddNuciApiGeolocationBlacklist(settings));
            pipelineConfigurators.Add(application => application.UseNuciApiGeolocationBlacklist());

            return this;
        }

        public TestServerBuilder WithGeolocationBlacklist(params string[] blockedCountryCodes)
            => WithGeolocationBlacklist(new GeolocationBlacklistSettings
            {
                BlockedCountryCodes = blockedCountryCodes,
            });

        public TestServerBuilder WithHostnameResolver(Func<string, List<string>> resolver)
        {
            hostnameResolver = resolver;

            return this;
        }

        public TestServerBuilder WithGeolocationResult(Func<string, GeolocationResult?> resultFactory)
        {
            geolocation.ResultFactory = resultFactory;

            return this;
        }

        public TestServerBuilder WithGeolocationException(Func<string, Exception?> exceptionFactory)
        {
            geolocation.ExceptionFactory = exceptionFactory;

            return this;
        }

        public TestServerBuilder WithEndpoint(string body)
        {
            endpointBody = body;

            return this;
        }

        public TestServerBuilder ConfigureServices(Action<IServiceCollection> configureServices)
        {
            serviceConfigurators.Add(configureServices);

            return this;
        }

        public TestServerBuilder WithGeolocationWhitelistMiddlewareOnly()
        {
            pipelineConfigurators.Add(application => application.UseNuciApiGeolocationWhitelist());

            return this;
        }

        public async Task<TestApplication> StartAsync()
        {
            IHost host = await new HostBuilder()
                .ConfigureWebHost(webHostBuilder => webHostBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddMemoryCache();
                        services.AddSingleton(geolocation);

                        foreach (Action<IServiceCollection> configureServices in serviceConfigurators)
                        {
                            configureServices(services);
                        }

                        // Registered last so that the stub overrides the real geolocation lookup.
                        services.AddSingleton<IGeolocationLookup>(geolocation);
                        services.AddSingleton<Func<string, List<string>>>(_ => hostnameResolver);
                    })
                    .Configure(application =>
                    {
                        application.Use(ExceptionMappingMiddleware);

                        foreach (Action<IApplicationBuilder> configurePipeline in pipelineConfigurators)
                        {
                            configurePipeline(application);
                        }

                        application.Run(async context => await context.Response.WriteAsync(endpointBody));
                    }))
                .StartAsync();

            return new TestApplication(host, host.GetTestClient(), geolocation);
        }

        private static async Task ExceptionMappingMiddleware(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (BadHttpRequestException exception)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsync(exception.Message);
            }
            catch (RequestAlreadyProcessedException exception)
            {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                await context.Response.WriteAsync(exception.Message);
            }
        }
    }
}
