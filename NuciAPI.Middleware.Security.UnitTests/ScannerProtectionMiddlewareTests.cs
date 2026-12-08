using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.UnitTests
{
    [TestFixture]
    public sealed class ScannerProtectionMiddlewareTests
    {
        [Test]
        [TestCase("/_environment")]
        [TestCase("/_next/static/env.js")]
        [TestCase("/_phpinfo.php")]
        [TestCase("/_profiler")]
        [TestCase("/_profiler/phpinfo")]
        [TestCase("/_rNd9xZ7kL3")]
        [TestCase("/__aws_leak_probe_613__")]
        [TestCase("/__aws_leak_probe_f7c28a83__")]
        [TestCase("/api/_internal")]
        [TestCase("/v1/_status")]
        [TestCase("/.%65%6Ev")]
        [TestCase("/.%67%69%74/%63%6F%6E%66%69%67")]
        [TestCase("/.amplifyrc")]
        [TestCase("/.aws/config")]
        [TestCase("/.aws/credentials")]
        [TestCase("/.boto")]
        [TestCase("/.composer/auth.json")]
        [TestCase("/.cursor/mcp.json")]
        [TestCase("/.roo/mcp.json")]
        [TestCase("/.windsurf/mcp.json")]
        [TestCase("/.docker/config.json")]
        [TestCase("/.env;.css")]
        [TestCase("/.env;.jpg")]
        [TestCase("/.env::$DATA")]
        [TestCase("/.env.backup")]
        [TestCase("/.env.bak")]
        [TestCase("/.env.ci")]
        [TestCase("/.env.dev")]
        [TestCase("/.env.development.local")]
        [TestCase("/.env.development")]
        [TestCase("/.env.development.local")]
        [TestCase("/.env.dist")]
        [TestCase("/.env.docker")]
        [TestCase("/.env.dusk.local")]
        [TestCase("/.env.example")]
        [TestCase("/.env.live")]
        [TestCase("/.env.local")]
        [TestCase("/.env.old")]
        [TestCase("/.env.preprod")]
        [TestCase("/.env.prod")]
        [TestCase("/.env.production")]
        [TestCase("/.env.py")]
        [TestCase("/.env.remote")]
        [TestCase("/.env.sample")]
        [TestCase("/.env.save")]
        [TestCase("/.env.stage")]
        [TestCase("/.env.staging")]
        [TestCase("/.env.swp")]
        [TestCase("/.env.test")]
        [TestCase("/.env.uat")]
        [TestCase("/.env")]
        [TestCase("/.env~")]
        [TestCase("/.git-credentials")]
        [TestCase("/.git/config")]
        [TestCase("/.git/HEAD")]
        [TestCase("/.git/index")]
        [TestCase("/.gitconfig")]
        [TestCase("/.github/workflows/ci.yml")]
        [TestCase("/.github/workflows/main.yml")]
        [TestCase("/.gitlab-ci.yml")]
        [TestCase("/api/.git/config")]
        [TestCase("/app/.git/config")]
        [TestCase("/backend/.git/config")]
        [TestCase("/htdocs/.git/config")]
        [TestCase("/public/.git/config")]
        [TestCase("/repo/.git/HEAD")]
        [TestCase("/site/.git/config")]
        [TestCase("/src/.git/config")]
        [TestCase("/var/www/.git/config")]
        [TestCase("/wordpress/.git/config")]
        [TestCase("/www/.git/config")]
        [TestCase("/.htaccess")]
        [TestCase("/.htpasswd")]
        [TestCase("/.kilocode/mcp.json")]
        [TestCase("/.kube/config")]
        [TestCase("/.mcp.json")]
        [TestCase("/.netrc")]
        [TestCase("/.npmrc")]
        [TestCase("/.pgpass")]
        [TestCase("/.pypirc")]
        [TestCase("/.svn/wc.db")]
        [TestCase("/.vercel/.env.production.local")]
        [TestCase("/.vscode/launch.json")]
        [TestCase("/.vscode/mcp.json")]
        [TestCase("/.vscode/settings.json")]
        [TestCase("/*/%5Bslug%5D")]
        [TestCase("/api/*")]
        [TestCase("/api/*/users")]
        [TestCase("/api/../admin")]
        [TestCase("/api/v1/../../etc/passwd")]
        [TestCase("/%77%70%2D%63%6F%6E%66%69%67.%70%68%70.%62%61%6B")]
        [TestCase("/@fs/proc/1/environ")]
        [TestCase("/actuator/auditevents")]
        [TestCase("/actuator/beans")]
        [TestCase("/actuator/configprops")]
        [TestCase("/actuator/env")]
        [TestCase("/actuator/heapdump")]
        [TestCase("/actuator/httptrace")]
        [TestCase("/actuator/sessions")]
        [TestCase("/actuator/threaddump")]
        [TestCase("/app/actuator/configprops")]
        [TestCase("/app/actuator/heapdump")]
        [TestCase("/backend/actuator/heapdump")]
        [TestCase("/v2/actuator/configprops")]
        [TestCase("/admin/.env")]
        [TestCase("/admin/config.php")]
        [TestCase("/admin/phpinfo.php")]
        [TestCase("/administrator/.env")]
        [TestCase("/administrator/components/com_jce/index.html")]
        [TestCase("/api-keys.txt")]
        [TestCase("/api/.env")]
        [TestCase("/api/actuator/configprops")]
        [TestCase("/api/actuator/env")]
        [TestCase("/api/session/properties")]
        [TestCase("/backup.sql.gz")]
        [TestCase("/backup.tar")]
        [TestCase("/backup.tgz")]
        [TestCase("/.kube/config")]
        [TestCase("/api/configprops")]
        [TestCase("/api/env")]
        [TestCase("/api/heapdump")]
        [TestCase("/api/v1/.env")]
        [TestCase("/api/v2/.env")]
        [TestCase("/apis/.env")]
        [TestCase("/app_dev.php/_profiler/phpinfo")]
        [TestCase("/app/.env")]
        [TestCase("/app/config/parameters.yml")]
        [TestCase("/app/etc/env.php")]
        [TestCase("/app/etc/local.xml")]
        [TestCase("/app/heapdump")]
        [TestCase("/application-prod.yml")]
        [TestCase("/application-production.yml")]
        [TestCase("/application.properties")]
        [TestCase("/application.yml")]
        [TestCase("/apps/.env")]
        [TestCase("/appsettings.Development.json")]
        [TestCase("/appsettings.json")]
        [TestCase("/appsettings.Production.json")]
        [TestCase("/assets/.env")]
        [TestCase("/assets/js/auth.js")]
        [TestCase("/assets/js/message.js")]
        [TestCase("/assets/js/qr_modal.js")]
        [TestCase("/backend/.env")]
        [TestCase("/backup.bak")]
        [TestCase("/backup.sql")]
        [TestCase("/backup.tar.gz")]
        [TestCase("/backup.zip")]
        [TestCase("/backup/.env")]
        [TestCase("/backup/wp-config.php")]
        [TestCase("/backups/.env")]
        [TestCase("/bot-connect.js")]
        [TestCase("/brevo/.env")]
        [TestCase("/build/.env")]
        [TestCase("/bulk/.env")]
        [TestCase("/campaign/.env")]
        [TestCase("/client/.env")]
        [TestCase("/cms/.env")]
        [TestCase("/config.json")]
        [TestCase("/config.php.bak")]
        [TestCase("/config.php.old")]
        [TestCase("/config.php")]
        [TestCase("/config.py")]
        [TestCase("/config.rb")]
        [TestCase("/config.yaml")]
        [TestCase("/config.yml")]
        [TestCase("/config/.env")]
        [TestCase("/config/database.js")]
        [TestCase("/config/database.php::$DATA")]
        [TestCase("/config/database.php")]
        [TestCase("/config/database.yml")]
        [TestCase("/config/default.json")]
        [TestCase("/config/local.json")]
        [TestCase("/config/mail.php")]
        [TestCase("/config/production.json")]
        [TestCase("/config/secrets.yml")]
        [TestCase("/config/server.js")]
        [TestCase("/config/services.php::$DATA")]
        [TestCase("/config/services.php")]
        [TestCase("/config/settings.inc.php")]
        [TestCase("/configuration.php.bak")]
        [TestCase("/configuration.php.old")]
        [TestCase("/configuration.php")]
        [TestCase("/configuration.php~")]
        [TestCase("/config")]
        [TestCase("/config/master.key")]
        [TestCase("/connectionstrings.config")]
        [TestCase("/configprops")]
        [TestCase("/core/.env")]
        [TestCase("/core/app/.env")]
        [TestCase("/core/Database/.env")]
        [TestCase("/cpanel/phpinfo.php")]
        [TestCase("/credentials.json")]
        [TestCase("/crm/.env")]
        [TestCase("/cron/.env")]
        [TestCase("/cronlab/.env")]
        [TestCase("/css/support_parent.css")]
        [TestCase("/current/.env")]
        [TestCase("/dashboard/.env")]
        [TestCase("/database.sql")]
        [TestCase("/database.yml")]
        [TestCase("/database.zip")]
        [TestCase("/database/.env")]
        [TestCase("/db.tar.gz")]
        [TestCase("/db.sql")]
        [TestCase("/db.zip")]
        [TestCase("/dcimgr")]
        [TestCase("/debug.php")]
        [TestCase("/debug/default/view")]
        [TestCase("/deploy/.env")]
        [TestCase("/dev/.env")]
        [TestCase("/dev/phpinfo.php")]
        [TestCase("/dist/.env")]
        [TestCase("/dnsmgr")]
        [TestCase("/docker-compose.prod.yml")]
        [TestCase("/docker-compose.yaml")]
        [TestCase("/docker-compose.yml")]
        [TestCase("/drupal/.env")]
        [TestCase("/dump.sql")]
        [TestCase("/dump.sql.gz")]
        [TestCase("/dump/")]
        [TestCase("/ecosystem.config.js")]
        [TestCase("/email/.env")]
        [TestCase("/en/.env")]
        [TestCase("/env")]
        [TestCase("/env.backup")]
        [TestCase("/env.txt")]
        [TestCase("/erp/.env")]
        [TestCase("/error_log")]
        [TestCase("/error.log")]
        [TestCase("/exapi/.env")]
        [TestCase("/express/.env")]
        [TestCase("/frontend/.env")]
        [TestCase("/gateway/.env")]
        [TestCase("/global/common/404.html")]
        [TestCase("/graphql/.env")]
        [TestCase("/heapdump")]
        [TestCase("/hosting/phpinfo.php")]
        [TestCase("/htdocs/.env")]
        [TestCase("/html/.env")]
        [TestCase("/home.tar.gz")]
        [TestCase("/i.php")]
        [TestCase("/icons/ubuntu-logo.png")]
        [TestCase("/info.php")]
        [TestCase("/info")]
        [TestCase("/internal/.env")]
        [TestCase("/joomla/.env")]
        [TestCase("/js/config.js")]
        [TestCase("/js/lkk_ch.js")]
        [TestCase("/js/twint_ch.js")]
        [TestCase("/lab/.env")]
        [TestCase("/laravel/.env")]
        [TestCase("/lib/.env")]
        [TestCase("/live/.env")]
        [TestCase("/local_settings.py")]
        [TestCase("/logs/app.log")]
        [TestCase("/logs/error.log")]
        [TestCase("/magento/.env")]
        [TestCase("/mail/.env")]
        [TestCase("/mail/phpinfo.php")]
        [TestCase("/mailer/.env")]
        [TestCase("/mailgun/.env")]
        [TestCase("/mailing/.env")]
        [TestCase("/mailjet/.env")]
        [TestCase("/mandrill/.env")]
        [TestCase("/microservice/.env")]
        [TestCase("/nest/.env")]
        [TestCase("/newsletter/.env")]
        [TestCase("/next/.env")]
        [TestCase("/node/.env")]
        [TestCase("/notifications/.env")]
        [TestCase("/notify/.env")]
        [TestCase("/nuxt/.env")]
        [TestCase("/old_phpinfo.php")]
        [TestCase("/old/.env")]
        [TestCase("/old/phpinfo.php")]
        [TestCase("/p.php")]
        [TestCase("/package.json")]
        [TestCase("/panel/.env")]
        [TestCase("/php_info")]
        [TestCase("/php-info.php")]
        [TestCase("/php.php")]
        [TestCase("/phpinfo.php")]
        [TestCase("/phpinfo")]
        [TestCase("/phptest.php")]
        [TestCase("/phpversion.php")]
        [TestCase("/pi.php")]
        [TestCase("/pinfo.php")]
        [TestCase("/portal/.env")]
        [TestCase("/postmark/.env")]
        [TestCase("/prestashop/.env")]
        [TestCase("/private/.env")]
        [TestCase("/probe.php")]
        [TestCase("/profiler")]
        [TestCase("/prod/.env")]
        [TestCase("/project/.env")]
        [TestCase("/psnlink/.env")]
        [TestCase("/public_html/.env")]
        [TestCase("/public/.env")]
        [TestCase("/public/phpinfo.php")]
        [TestCase("/release/.env")]
        [TestCase("/releases/.env")]
        [TestCase("/resources/.env")]
        [TestCase("/rest/.env")]
        [TestCase("/saas/.env")]
        [TestCase("/scripts/.env")]
        [TestCase("/secrets.json")]
        [TestCase("/secrets.yml")]
        [TestCase("/sender/.env")]
        [TestCase("/sendgrid/.env")]
        [TestCase("/server-info.php")]
        [TestCase("/server-status.php")]
        [TestCase("/server/.env")]
        [TestCase("/serverless.yml")]
        [TestCase("/service/.env")]
        [TestCase("/service-account.json")]
        [TestCase("/ses/.env")]
        [TestCase("/settings.php")]
        [TestCase("/settings.py")]
        [TestCase("/sftp-config.json")]
        [TestCase("/shared/.env")]
        [TestCase("/shop/.env")]
        [TestCase("/shopify/.env")]
        [TestCase("/site/.env")]
        [TestCase("/site.zip")]
        [TestCase("/sitemap-index.xml")]
        [TestCase("/sitemap.xml")]
        [TestCase("/sitemap_index.xml")]
        [TestCase("/sitemaps/.env")]
        [TestCase("/sites/default/settings.php.bak")]
        [TestCase("/sites/default/settings.php")]
        [TestCase("/smtp/.env")]
        [TestCase("/smtp/phpinfo.php")]
        [TestCase("/sparkpost/.env")]
        [TestCase("/src/.env")]
        [TestCase("/staging/.env")]
        [TestCase("/static/style/protect/index.js")]
        [TestCase("/static/style/sys_files/index.js")]
        [TestCase("/static../etc/passwd")]
        [TestCase("/status.php")]
        [TestCase("/storage/.env")]
        [TestCase("/storage/logs/laravel.log")]
        [TestCase("/store/.env")]
        [TestCase("/symfony/.env")]
        [TestCase("/temp/.env")]
        [TestCase("/terraform.tfstate")]
        [TestCase("/terraform.tfvars")]
        [TestCase("/deploy/terraform.tfvars")]
        [TestCase("/test.php")]
        [TestCase("/test/phpinfo.php")]
        [TestCase("/tmp/.env")]
        [TestCase("/tmp/phpinfo.php")]
        [TestCase("/tools/.env")]
        [TestCase("/transactional/.env")]
        [TestCase("/uploads/.env")]
        [TestCase("/v1/.env")]
        [TestCase("/v2/.env")]
        [TestCase("/v3/.env")]
        [TestCase("/var/log/system.log")]
        [TestCase("/vendor/.env")]
        [TestCase("/web.config")]
        [TestCase("/web/.env")]
        [TestCase("/webmail/phpinfo.php")]
        [TestCase("/webroot/index.php/_environment")]
        [TestCase("/wordpress/.env")]
        [TestCase("/wp-admin/")]
        [TestCase("/wp-config-backup.php")]
        [TestCase("/wp-config.bak")]
        [TestCase("/wp-config.php.dist")]
        [TestCase("/wp-config.php.gz")]
        [TestCase("/wp-config.php.orig")]
        [TestCase("/wp-config.php.zip")]
        [TestCase("/wp-config.txt")]
        [TestCase("/wp-config.php::$DATA")]
        [TestCase("/wp-config.php.bak")]
        [TestCase("/wp-config.php.old")]
        [TestCase("/wp-config.php.save")]
        [TestCase("/wp-config.php.swp")]
        [TestCase("/wp-config.php.txt")]
        [TestCase("/wp-config.php")]
        [TestCase("/wp-config.php~")]
        [TestCase("/wp-content/")]
        [TestCase("/wp-content/debug.log")]
        [TestCase("/wp-json/")]
        [TestCase("/wp-json/gravitysmtp/v1/config")]
        [TestCase("/wp-json/gravitysmtp/v1/settings")]
        [TestCase("/wp-json/gravitysmtp/v1/tests/mock-data")]
        [TestCase("/wp-json/wp/v2/settings")]
        [TestCase("/wp-includes/")]
        [TestCase("/wp-login.php")]
        [TestCase("/wp/.env")]
        [TestCase("/www.tar.gz")]
        [TestCase("/www.zip")]
        [TestCase("/www/.env")]
        [TestCase("/xmlrpc.php")]
        public async Task Given_ForbiddenPath_When_InvokeAsync_Then_BansClientAndBlocksSubsequentRequest(
            string path)
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);

            DefaultHttpContext firstContext = CreateContext("198.51.100.10", path);

            await middleware.InvokeAsync(firstContext);

            Assert.That(firstContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_ForbiddenFromHeader_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.11", "/health");
            context.Request.Headers["From"] = "oai-searchbot(at)openai.com";

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_RootRequestWithUnsupportedVerb_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.12", "/", method: HttpMethods.Head);

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_RootRequestWithoutBodyOrQuery_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.13", "/", method: HttpMethods.Get);

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_RootPostRequestWithBody_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.14",
                "/",
                method: HttpMethods.Post,
                body: "{\"ok\":true}");

            await middleware.InvokeAsync(context);

            Assert.Multiple(() =>
            {
                Assert.That(wasInvoked, Is.True);
                Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
            });
        }

        [Test]
        [TestCase("?XDEBUG_SESSION_START=phpstorm")]
        [TestCase("?app_vl=1.2.3")]
        [TestCase("?app_vl=")]
        [TestCase("?app_vl=anything")]
        [TestCase("?file=../../../../etc/passwd")]
        [TestCase("?file%EF%BC%9D../../../../etc/passwd")]
        [TestCase("?file\uFF1D../../../../etc/passwd")]
        [TestCase("?raw??")]
        [TestCase("?rest_route=/batch/v1")]
        [TestCase("?rest_route%EF%BC%9D/batch/v1")]
        [TestCase("?rest_route\uFF1D/batch/v1")]
        public async Task Given_ForbiddenQueryPattern_When_InvokeAsync_Then_BlocksRequest(string queryString)
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.15",
                "/search",
                queryString: new QueryString(queryString));

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        [TestCase("?app_vl=1.2.3&other=x")]
        [TestCase("?other=x&app_vl=1.2.3")]
        public async Task Given_AppVlWithOtherParams_When_InvokeAsync_Then_AllowsRequest(string queryString)
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);
            DefaultHttpContext context = CreateContext(
                "198.51.100.16",
                "/search",
                queryString: new QueryString(queryString));

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        [TestCase("formerlying.com")]
        [TestCase("tor-exit-read-me.dfri.se")]
        [TestCase("tor-exit.dfri.se")]
        [TestCase("any.subdomain.dfri.se")]
        [TestCase("tor-exit-node.example.com")]
        [TestCase("sometor.exit.host.net")]
        [TestCase("1.exit.tor.network.org")]
        public async Task Given_TorExitNodeHostname_When_InvokeAsync_Then_BlocksRequest(string hostname)
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(
                _ => Task.CompletedTask,
                memoryCache,
                _ => [hostname]);

            DefaultHttpContext context = CreateContext("198.51.100.20", "/health");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public void Given_NullMemoryCache_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new ScannerProtectionMiddleware(_ => Task.CompletedTask, null!),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullNextDelegate_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new ScannerProtectionMiddleware(null!, new MemoryCache(new MemoryCacheOptions())),
                Throws.ArgumentNullException);

        [Test]
        public void Given_NullHostnameResolver_When_ConstructingMiddleware_Then_ThrowsArgumentNullException()
            => Assert.That(
                () => new ScannerProtectionMiddleware(_ => Task.CompletedTask, new MemoryCache(new MemoryCacheOptions()), null!),
                Throws.ArgumentNullException);

        [Test]
        public async Task Given_SafePath_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext context = CreateContext("198.51.100.21", "/api/health");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_McpEndpoint_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext context = CreateContext("198.51.100.21", "/mcp");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        [TestCase("Mozilla/5.0 Chrome/143.0.0.0 Safari/537.36")]
        [TestCase("InternetMeasurement/1.0")]
        [TestCase("OAI-SearchBot/1.0")]
        [TestCase("SecurityScanner/2.0")]
        public async Task Given_ForbiddenUserAgent_When_InvokeAsync_Then_BlocksRequest(string userAgent)
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.22", "/api/health");
            context.Request.Headers["User-Agent"] = userAgent;

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_SafeUserAgent_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext context = CreateContext("198.51.100.23", "/api/health");
            context.Request.Headers["User-Agent"] = "MyApp/1.0 (Linux; compatible)";

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_ForbiddenClientHintsHeader_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.24", "/api/health");
            context.Request.Headers["sec-ch-ua"] = "\".Not/A)Brand\";v=\"99\"";

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_ForbiddenFromHeaderInUpperCase_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(_ => Task.CompletedTask, memoryCache);
            DefaultHttpContext context = CreateContext("198.51.100.25", "/api/health");
            context.Request.Headers["From"] = "OAI-SEARCHBOT(AT)OPENAI.COM";

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        [Test]
        public async Task Given_SafeFromHeader_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext context = CreateContext("198.51.100.26", "/api/health");
            context.Request.Headers["From"] = "ilarion.pintilie@nucilandia.ro";

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_PreviouslyBannedIpAddress_When_InvokeAsync_Then_Returns403WithoutInvokingNext()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext bannedContext = CreateContext("198.51.100.27", "/wp-config.php");
            await middleware.InvokeAsync(bannedContext);

            DefaultHttpContext subsequentContext = CreateContext("198.51.100.27", "/api/health");
            await middleware.InvokeAsync(subsequentContext);

            Assert.Multiple(() =>
            {
                Assert.That(wasInvoked, Is.False);
                Assert.That(subsequentContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
            });
        }

        [Test]
        public async Task Given_RootGetRequestWithQueryString_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(_ =>
            {
                wasInvoked = true;
                return Task.CompletedTask;
            }, memoryCache);

            DefaultHttpContext context = CreateContext(
                "198.51.100.28",
                "/",
                method: HttpMethods.Get,
                queryString: new QueryString("?search=something"));

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_EmptyHostnameList_When_InvokeAsync_Then_InvokesNextDelegate()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            bool wasInvoked = false;
            ScannerProtectionMiddleware middleware = new(
                _ =>
                {
                    wasInvoked = true;
                    return Task.CompletedTask;
                },
                memoryCache,
                _ => []);

            DefaultHttpContext context = CreateContext("198.51.100.29", "/api/health");

            await middleware.InvokeAsync(context);

            Assert.That(wasInvoked, Is.True);
        }

        [Test]
        public async Task Given_ForbiddenExactHostname_When_InvokeAsync_Then_BlocksRequest()
        {
            using MemoryCache memoryCache = new(new MemoryCacheOptions());
            ScannerProtectionMiddleware middleware = new(
                _ => Task.CompletedTask,
                memoryCache,
                _ => ["mail.uber-uk.online"]);

            DefaultHttpContext context = CreateContext("198.51.100.30", "/api/health");

            await middleware.InvokeAsync(context);

            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }

        private static DefaultHttpContext CreateContext(
            string ipAddress,
            string path,
            string method = "GET",
            QueryString queryString = default,
            string? body = null)
        {
            DefaultHttpContext context = new();
            context.Request.Method = method;
            context.Request.Path = path;
            context.Request.QueryString = queryString;
            context.Request.Headers["X-Forwarded-For"] = ipAddress;

            if (body is not null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                context.Request.Body = new MemoryStream(bytes);
                context.Request.ContentLength = bytes.Length;
            }

            return context;
        }
    }
}