using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class HomeController : BaseController
    {
        public IActionResult Index()
        {
            DataRow stats = ReportDAL.DashboardStats(CurrentUserID);
            ViewBag.Stats = stats;
            ViewBag.MyEnquiries = EnquiryDAL.List(null, true, CurrentUserID, null);
            ViewBag.OnSubs = FixtureDAL.List(null, null, Constants.FIX_ON_SUBS);
            ViewBag.RecentActivity = ActivityDAL.List(null, null, null, null, 12);
            ViewBag.MarketNotes = ActivityDAL.List(null, null, null, "MARKET", 6);
            return View();
        }

        public IActionResult Error()
        {
            return Content("An error has occurred. Please contact the IT helpdesk on ext. 4400.");
        }
    }
}
