using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BraemerLegacy.Web.Controllers
{
    public class AdminController : BaseController
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null && !IsInRole(Constants.ROLE_ADMIN))
                context.Result = AccessDenied();
        }

        public IActionResult Index()
        {
            ViewBag.Users = UserDAL.GetAll();
            ViewBag.Settings = LookupDAL.AllSettings();
            return View();
        }

        [HttpPost]
        public IActionResult ToggleUser(int id, bool active)
        {
            UserDAL.SetActive(id, active);
            return Redirect("/Admin/Index");
        }

        [HttpPost]
        public IActionResult ResetPassword(int id)
        {
            UserDAL.ResetPassword(id, "Password1");
            TempData["Message"] = "Password reset to the default.";
            return Redirect("/Admin/Index");
        }

        [HttpPost]
        public IActionResult SaveSetting(string key, string value)
        {
            LookupDAL.SaveSetting(key, value);
            return Redirect("/Admin/Index");
        }

        [HttpPost]
        public IActionResult ClearCache()
        {
            LookupDAL.ClearCache();
            TempData["Message"] = "Lookup cache cleared.";
            return Redirect("/Admin/Index");
        }
    }
}
