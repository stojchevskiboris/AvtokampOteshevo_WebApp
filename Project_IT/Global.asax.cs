using System;
using System.Configuration;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using log4net;
using Project_IT.Controllers;
using Project_IT.Services;

namespace Project_IT
{
    public class MvcApplication : System.Web.HttpApplication
    {
        private static log4net.ILog Log { get; set; }
        ILog log = log4net.LogManager.GetLogger(typeof(ReservationsController));

        protected void Application_Start()
        {
            MvcHandler.DisableMvcResponseHeader = true;
            Newtonsoft.Json.JsonConvert.DefaultSettings = () => new Newtonsoft.Json.JsonSerializerSettings
            {
                MaxDepth = 64
            };
            AreaRegistration.RegisterAllAreas();
            UnityConfig.RegisterComponents();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            log4net.Config.XmlConfigurator.Configure();

            // Generate initial sitemap on app startup
            SitemapGenerator.RegenerateSitemap();

            // Register 24-hour background task
            RegisterDailySitemapTask();
        }

        private static void RegisterDailySitemapTask()
        {
            HttpRuntime.Cache.Insert(
                "DailySitemapTask",
                "SitemapTask",
                null,
                DateTime.Now.AddDays(1), // Runs 24 hours from now
                System.Web.Caching.Cache.NoSlidingExpiration,
                System.Web.Caching.CacheItemPriority.NotRemovable,
                new System.Web.Caching.CacheItemRemovedCallback(SitemapTaskCallback)
            );
        }

        private static void SitemapTaskCallback(string key, object value, System.Web.Caching.CacheItemRemovedReason reason)
        {
            // Re-generate full sitemap (static views + dynamic news)
            SitemapGenerator.RegenerateSitemap();

            // Re-register the daily task loop
            RegisterDailySitemapTask();
        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["EnableDomainRedirect"], out var enabled) && enabled;

            if (isRedirectEnabled)
            {
                string legacyHost = ConfigurationManager.AppSettings["LegacyUrl"];
                string primaryBaseUrl = ConfigurationManager.AppSettings["BaseUrl"];

                if (!string.IsNullOrEmpty(legacyHost) && Request.Url.Host.Equals(legacyHost, StringComparison.OrdinalIgnoreCase))
                {
                    string newUrl = primaryBaseUrl.TrimEnd('/') + Request.Url.PathAndQuery;

                    Response.RedirectPermanent(newUrl, endResponse: true);
                }
            }
        }

        protected void Application_PreSendRequestHeaders(object sender, EventArgs e)
        {
            var response = HttpContext.Current?.Response;
            var request = HttpContext.Current?.Request;
            if (response == null) return;

            response.Headers.Remove("Server");
            response.Headers.Remove("X-AspNet-Version");
            response.Headers.Remove("X-AspNetMvc-Version");
            response.Headers.Remove("X-Powered-By");

            if (response.Headers["X-Content-Type-Options"] == null)
                response.Headers.Set("X-Content-Type-Options", "nosniff");
            if (response.Headers["X-Frame-Options"] == null)
                response.Headers.Set("X-Frame-Options", "SAMEORIGIN");
            if (response.Headers["Referrer-Policy"] == null)
                response.Headers.Set("Referrer-Policy", "strict-origin-when-cross-origin");
            if (response.Headers["Permissions-Policy"] == null)
                response.Headers.Set("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
            if (request != null && request.IsSecureConnection && response.Headers["Strict-Transport-Security"] == null)
                response.Headers.Set("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            var ex = Server.GetLastError();
            if (ex == null)
            {
                Response.Redirect("~/Home/Error");
                return;
            }
            log.Error(ex.Message, ex);
            Server.ClearError();
            Response.Redirect("~/Home/Error");
        }

    }
}