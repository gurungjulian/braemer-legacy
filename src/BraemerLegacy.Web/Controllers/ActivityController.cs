using System;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class ActivityController : BaseController
    {
        public IActionResult Index(string type)
        {
            ViewBag.Type = type;
            return View(ActivityDAL.List(null, null, null, type, 200));
        }

        /// <summary>Posted from the "Log activity" box on company / enquiry / fixture pages.</summary>
        [HttpPost]
        public IActionResult Create(string returnUrl)
        {
            string subject = FormStr("Subject");
            if (subject == null)
            {
                TempData["Error"] = "Subject is required.";
            }
            else
            {
                ActivityDAL.Insert(FormStr("ActivityType") ?? "NOTE", FormInt("CompanyID"), FormInt("ContactID"), FormInt("EnquiryID"),
                    FormInt("FixtureID"), subject, FormStr("Notes"), CurrentUserID);
                TempData["Message"] = "Activity logged.";
            }
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return Redirect("/Activity/Index");
        }
    }
}
