using System;
using System.Linq;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BraemerLegacy.Web.Controllers
{
    /// <summary>
    /// All controllers inherit from this. Handles the "forms authentication"
    /// (session based), the site banner and some helpers that should really
    /// be somewhere else.
    /// </summary>
    public class BaseController : Controller
    {
        protected virtual bool RequiresLogin { get { return true; } }

        protected int CurrentUserID { get { return HttpContext.Session.GetInt32(Constants.SESSION_USERID) ?? 0; } }
        protected string CurrentUserName { get { return HttpContext.Session.GetString(Constants.SESSION_USERNAME); } }
        protected string CurrentFullName { get { return HttpContext.Session.GetString(Constants.SESSION_FULLNAME); } }
        protected string CurrentRoles { get { return HttpContext.Session.GetString(Constants.SESSION_ROLES) ?? ""; } }
        protected string CurrentDesk { get { return HttpContext.Session.GetString(Constants.SESSION_DESK); } }

        protected bool IsInRole(string role)
        {
            return CurrentRoles.Split(',').Any(r => r.Trim().Equals(role, StringComparison.OrdinalIgnoreCase));
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (RequiresLogin && CurrentUserID == 0)
            {
                string returnUrl = Request.Path + Request.QueryString;
                context.Result = Redirect("/Account/Login?ReturnUrl=" + Uri.EscapeDataString(returnUrl));
                return;
            }

            ViewBag.UserID = CurrentUserID;
            ViewBag.FullName = CurrentFullName;
            ViewBag.Roles = CurrentRoles;
            ViewBag.IsAdmin = IsInRole(Constants.ROLE_ADMIN);
            ViewBag.IsAccounts = IsInRole(Constants.ROLE_ACCOUNTS) || IsInRole(Constants.ROLE_ADMIN);
            ViewBag.IsDeskHead = IsInRole(Constants.ROLE_DESKHEAD) || IsInRole(Constants.ROLE_ADMIN);
            ViewBag.Environment = ConfigurationManager.Get("Environment");
            try
            {
                ViewBag.SiteBanner = LookupDAL.GetSetting("SiteBanner");
                if (LookupDAL.GetSetting("MaintenanceMode") == "true" && !IsInRole(Constants.ROLE_ADMIN) && RequiresLogin)
                {
                    context.Result = Content("Braemer Legacy is down for maintenance. Please try again later.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Could not load settings", ex);
            }
            base.OnActionExecuting(context);
        }

        protected IActionResult AccessDenied()
        {
            TempData["Error"] = "You do not have permission to do that.";
            return Redirect("/Home/Index");
        }

        // Form helpers - Request.Form["x"] parsing, WebForms style.
        protected string FormStr(string key)
        {
            string v = Request.Form[key];
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }
        protected int? FormInt(string key) { return Utils.ToNullableInt(FormStr(key)); }
        protected decimal? FormDecimal(string key)
        {
            string v = FormStr(key);
            if (v == null) return null;
            return Utils.ToDecimal(v.Replace(",", ""));
        }
        protected DateTime? FormDate(string key) { return Utils.ToDate(FormStr(key)); }
        protected string QueryStr(string key)
        {
            string v = Request.Query[key];
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }
    }
}
