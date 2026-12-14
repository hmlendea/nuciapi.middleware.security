using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NuciAPI.Middleware.Security.IntegrationTests.Support;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.IntegrationTests
{
    [TestFixture]
    public sealed class ScannerForbiddenPathsIntegrationTests
    {
        [TestCase("/.env")]
        [TestCase("/app/config/parameters.yml")]
        [TestCase("/.aws/credentials")]
        [TestCase("/.aws/config")]
        [TestCase("/.git/config")]
        [TestCase("/.svn/wc.db")]
        [TestCase("/wp-config.php")]
        [TestCase("/wp-config.php.bak")]
        [TestCase("/wp-config.php.orig")]
        [TestCase("/web.config")]
        [TestCase("/connectionstrings.config")]
        [TestCase("/appsettings.json")]
        [TestCase("/appsettings.Production.json")]
        [TestCase("/config.json")]
        [TestCase("/credentials.json")]
        [TestCase("/service-account.json")]
        [TestCase("/terraform.tfstate")]
        [TestCase("/terraform.tfvars")]
        [TestCase("/database.zip")]
        [TestCase("/db.sql")]
        [TestCase("/dump.sql.gz")]
        [TestCase("/backup.bak")]
        [TestCase("/site.zip")]
        [TestCase("/www.zip")]
        [TestCase("/home.tar.gz")]
        [TestCase("/phpinfo.php")]
        [TestCase("/php_info")]
        [TestCase("/profiler")]
        [TestCase("/profiler/details")]
        [TestCase("/_profiler")]
        [TestCase("/_profiler/open")]
        [TestCase("/graphql")]
        [TestCase("/api/graphql")]
        [TestCase("/api/env")]
        [TestCase("/api/configprops")]
        [TestCase("/actuator/env")]
        [TestCase("/actuator/heapdump")]
        [TestCase("/heapdump")]
        [TestCase("/.well-known/security.txt")]
        [TestCase("/security.txt")]
        [TestCase("/robots.txt")]
        [TestCase("/sitemap.xml")]
        [TestCase("/.htaccess")]
        [TestCase("/.htpasswd")]
        [TestCase("/.DS_Store")]
        [TestCase("/.npmrc")]
        [TestCase("/.netrc")]
        [TestCase("/.pgpass")]
        [TestCase("/docker-compose.yml")]
        [TestCase("/docker-compose.prod.yaml")]
        [TestCase("/wp-admin/")]
        [TestCase("/wp-content/uploads/x.php")]
        [TestCase("/wp-includes/version.php")]
        [TestCase("/wp-json/wp/v2/settings")]
        [TestCase("/owa/auth/logon.aspx")]
        [TestCase("/ecp/Current/exporttool/microsoft.exchange.ediscovery.exporttool.application")]
        [TestCase("/geoserver/web/")]
        [TestCase("/console")]
        [TestCase("/console/home")]
        [TestCase("/logs/app.log")]
        [TestCase("/storage/logs/laravel.log")]
        [TestCase("/var/log/system.log")]
        [TestCase("/secrets.json")]
        [TestCase("/settings.py")]
        [TestCase("/application-prod.yml")]
        [TestCase("/config/master.key")]
        [TestCase("/config/local.json")]
        [TestCase("/static../etc/passwd")]
        [TestCase("/v2/_catalog")]
        [TestCase("/trace.axd")]
        [TestCase("/sftp-config.json")]
        [TestCase("/pom.properties")]
        [TestCase("/error.log")]
        [TestCase("/__aws_leak_probe_123")]
        [TestCase("/_next/static/chunks/main.js")]
        [TestCase("/.vscode/settings.json")]
        [TestCase("/.kube/config")]
        [TestCase("/lander/index.html")]
        [TestCase("/backups/db.zip")]
        [TestCase("/dump/db.sql")]
        public async Task Given_ForbiddenPath_When_Sending_Then_ReturnsForbidden(string path)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), path);
                Assert.That(body, Is.Empty, path);
            });
        }

        [TestCase("/api/health")]
        [TestCase("/api/users")]
        [TestCase("/api/users/42")]
        [TestCase("/mcp")]
        [TestCase("/health")]
        [TestCase("/ready")]
        [TestCase("/api/v1/items?name=example")]
        [TestCase("/docs/index.html")]
        [TestCase("/assets/app.js")]
        [TestCase("/favicon.ico")]
        [TestCase("/api/graphql-schema")]
        [TestCase("/environment")]
        [TestCase("/configuration")]
        [TestCase("/my-config")]
        [TestCase("/envvars")]
        [TestCase("/robots")]
        [TestCase("/sitemaps")]
        [TestCase("/backups")]
        [TestCase("/dumps")]
        [TestCase("/console-app")]
        [TestCase("/profilers")]
        [TestCase("/actuatorhealth")]
        public async Task Given_NearMissPath_When_Sending_Then_ReturnsEndpointResponse(string path)
        {
            using TestApplication application = await BuildAsync();
            HttpRequestMessage request = TestHttpRequests.CreateValid(path, TestHttpRequests.NextIpAddress());

            HttpResponseMessage response = await application.Client.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), path);
                Assert.That(body, Is.EqualTo("endpoint"), path);
            });
        }

        private static async Task<TestApplication> BuildAsync()
            => await new TestServerBuilder()
                .WithScannerProtection()
                .StartAsync();
    }
}
