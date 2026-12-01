using System;
using System.Net;
using System.Web.Helpers;
using System.Web.Mvc;

namespace Project_IT.Filters
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class ValidateHeaderAntiForgeryTokenAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null)
            {
                throw new ArgumentNullException(nameof(filterContext));
            }

            var request = filterContext.HttpContext.Request;
            var cookie = request.Cookies[AntiForgeryConfig.CookieName];
            var headerToken = request.Headers["RequestVerificationToken"];

            if (cookie == null || string.IsNullOrWhiteSpace(headerToken))
            {
                filterContext.Result = new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Missing anti-forgery token.");
                return;
            }

            try
            {
                AntiForgery.Validate(cookie.Value, headerToken);
            }
            catch (HttpAntiForgeryException)
            {
                filterContext.Result = new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Invalid anti-forgery token.");
            }
        }
    }
}
