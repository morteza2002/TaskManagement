using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TaskManagement.Data.Enums;

namespace TaskManagement.Helpers
{
    public class CustomAuthorizeAttribute : AuthorizeAttribute
    {
        private readonly UserRole[] _roles;

        public CustomAuthorizeAttribute(params UserRole[] roles)
        {
            _roles = roles;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (!httpContext.User.Identity.IsAuthenticated)
                return false;

            var userRoles = httpContext.User.IsInRole("Admin") ? new[] { UserRole.Admin }
                        : httpContext.User.IsInRole("TechnicalManager") ? new[] { UserRole.TechnicalManager }
                        : new[] { UserRole.User };

            return _roles.Intersect(userRoles).Any();
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            // اگه لاگین نکرده → بفرست به لاگین
            if (!filterContext.HttpContext.User.Identity.IsAuthenticated)
            {
                filterContext.Result = new RedirectResult("~/Account/Login");
            }
            else
            {
                // اگه لاگین کرده ولی دسترسی نداره → 403
                filterContext.Result = new HttpStatusCodeResult(403);
            }
        }
    }
}
