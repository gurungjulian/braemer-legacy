using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class CommissionController : BaseController
    {
        public IActionResult Index(string all)
        {
            bool outstanding = string.IsNullOrEmpty(all);
            DataTable dt = CommissionDAL.List(outstanding);
            decimal total = 0, overdue = 0;
            foreach (DataRow r in dt.Rows)
            {
                string st = Utils.ToStr(r["InvoiceStatus"]);
                if (st == "RAISED" || st == "OVERDUE")
                {
                    // FX conversion done in the controller here but in SQL in the league table...
                    decimal amt = Utils.ToDecimal(r["Amount"]);
                    if (Utils.ToStr(r["Currency"]) != "USD")
                        amt = amt * Utils.ToDecimal(SqlHelper.ExecuteScalar("SELECT RateToUSD FROM tblFxRate WHERE Currency = @C ORDER BY AsOfDate DESC LIMIT 1", "@C", r["Currency"]), 1);
                    total += amt;
                    if (st == "OVERDUE") overdue += amt;
                }
            }
            ViewBag.All = all; ViewBag.TotalOutstanding = total; ViewBag.TotalOverdue = overdue;
            return View(dt);
        }

        [HttpPost]
        public IActionResult MarkPaid(int id, DateTime? paidDate)
        {
            if (!IsInRole(Constants.ROLE_ACCOUNTS) && !IsInRole(Constants.ROLE_ADMIN)) return AccessDenied();
            CommissionDAL.MarkPaid(id, paidDate ?? DateTime.Today, CurrentUserName);
            TempData["Message"] = "Invoice marked as paid.";
            return Redirect("/Commission/Index");
        }

        [HttpPost]
        public IActionResult WriteOff(int id)
        {
            if (!IsInRole(Constants.ROLE_ADMIN)) return AccessDenied();
            CommissionDAL.WriteOff(id, CurrentUserName);
            return Redirect("/Commission/Index");
        }
    }
}
