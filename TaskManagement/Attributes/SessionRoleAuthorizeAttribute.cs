using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TaskManagement.Data.Enums;
namespace TaskManagement.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class SessionRoleAuthorizeAttribute : AuthorizeAttribute
    {
        public UserRole[] Allowed { get; set; } = new UserRole[0];

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            // باید لاگین شده باشد
            if (httpContext.Session["UserId"] == null) return false;

            // اگر Allowed خالی باشد یعنی فقط لاگین کافی است
            if (Allowed == null || Allowed.Length == 0) return true;

            var r = httpContext.Session["Role"];
            if (r == null) return false;

            UserRole role;
            if (r is UserRole ur) role = ur;
            else if (r is int i) role = (UserRole)i;
            else if (r is string s && Enum.TryParse<UserRole>(s, true, out var parsed)) role = parsed;
            else return false;

            return Allowed.Contains(role);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var url = filterContext.HttpContext.Request.RawUrl;
            filterContext.Result = new RedirectToRouteResult(
                new System.Web.Routing.RouteValueDictionary(new
                {
                    area = "",
                    controller = "Account",
                    action = "Login",
                    ReturnUrl = url
                })
            );
        }
    }
}