using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class ReportController : BaseController
    {
        public IActionResult Index() { return View(); }

        public IActionResult BrokerLeague(string year)
        {
            if (string.IsNullOrEmpty(year)) year = DateTime.Now.Year.ToString();
            ViewBag.Year = year;
            return View(ReportDAL.BrokerLeague(year));
        }

        public IActionResult FixturesByMonth(string year)
        {
            if (string.IsNullOrEmpty(year)) year = DateTime.Now.Year.ToString();
            ViewBag.Year = year;
            return View(ReportDAL.FixturesByMonth(year));
        }

        public IActionResult Kyc()
        {
            return View(ReportDAL.KycAttention(ConfigurationManager.GetInt("KycWarningDays", 30)));
        }

        public IActionResult Audit()
        {
            if (!IsInRole(Constants.ROLE_ADMIN)) return AccessDenied();
            return View(ReportDAL.RecentAudit(200));
        }
    }
}
