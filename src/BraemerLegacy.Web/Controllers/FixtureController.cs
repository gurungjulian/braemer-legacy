using System;
using System.Data;
using System.Text;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class FixtureController : BaseController
    {
        public IActionResult Index(string year, string segment, int? status)
        {
            if (year == null && !Request.Query.ContainsKey("year")) year = DateTime.Now.Year.ToString();
            DataTable dt = FixtureDAL.List(year, segment, status);
            ViewBag.Year = year; ViewBag.Segment = segment; ViewBag.Status = status;

            decimal totalGross = 0, totalComm = 0;
            foreach (DataRow r in dt.Rows)
            {
                int s = Utils.ToInt(r["StatusID"]);
                if (s == Constants.FIX_FIXED || s == Constants.FIX_COMPLETED)
                {
                    decimal g = Utils.ToDecimal(r["GrossFreightUSD"]);
                    totalGross += g;
                    totalComm += FreightCalculator.CalculateCommission(g, Utils.ToDecimal(r["BrokeragePct"]));
                }
            }
            ViewBag.TotalGross = totalGross; ViewBag.TotalComm = totalComm;
            return View(dt);
        }

        public IActionResult Details(int id)
        {
            DataRow f = FixtureDAL.GetByID(id);
            if (f == null) return NotFound();
            ViewBag.Fixture = f;
            ViewBag.Commissions = CommissionDAL.List(false, id);
            ViewBag.Audit = FixtureDAL.GetAudit(id);
            ViewBag.Activity = ActivityDAL.List(null, null, id, null, 50);
            decimal gross = Utils.ToDecimal(f["GrossFreightUSD"]);
            ViewBag.Commission = FreightCalculator.CalculateCommission(gross, Utils.ToDecimal(f["BrokeragePct"]));
            ViewBag.NetFreight = FreightCalculator.CalculateNetFreight(gross, Utils.ToDecimal(f["AddressCommPct"]), Utils.ToDecimal(f["BrokeragePct"]));
            ViewBag.Recap = BuildRecap(f);
            ViewBag.Brokers = UserDAL.GetBrokers();
            return View();
        }

        [HttpPost]
        public IActionResult LiftSubs(int id)
        {
            DataRow f = FixtureDAL.GetByID(id);
            if (Utils.ToInt(f["StatusID"]) != Constants.FIX_ON_SUBS)
            {
                TempData["Error"] = "Fixture is not on subs.";
                return Redirect("/Fixture/Details/" + id);
            }
            if (Utils.ToDecimal(f["GrossFreightUSD"]) <= 0)
            {
                TempData["Error"] = "Gross freight is zero - commission would be zero. Fix the fixture first.";
                return Redirect("/Fixture/Details/" + id);
            }
            // trg_tblFixture_OnFixed raises the commission invoice, updates vessel + enquiry.
            FixtureDAL.SetStatus(id, Constants.FIX_FIXED, CurrentUserName);
            ActivityDAL.Insert("NOTE", Utils.ToInt(f["ChartererCompanyID"]), null, Utils.ToNullableInt(f["EnquiryID"]), id,
                "Subs lifted - " + f["FixtureRef"] + " fixed clean", null, CurrentUserID);
            TempData["Message"] = "Subjects lifted. Commission invoice raised.";
            return Redirect("/Fixture/Details/" + id);
        }

        [HttpPost]
        public IActionResult FailSubs(int id, string reason)
        {
            DataRow f = FixtureDAL.GetByID(id);
            if (Utils.ToInt(f["StatusID"]) != Constants.FIX_ON_SUBS)
            {
                TempData["Error"] = "Fixture is not on subs.";
                return Redirect("/Fixture/Details/" + id);
            }
            FixtureDAL.SetStatus(id, Constants.FIX_FAILED, CurrentUserName);
            ActivityDAL.Insert("NOTE", Utils.ToInt(f["ChartererCompanyID"]), null, Utils.ToNullableInt(f["EnquiryID"]), id,
                "Subs failed - " + f["FixtureRef"], reason, CurrentUserID);
            TempData["Message"] = "Fixture failed. Enquiry is back to Working.";
            return Redirect("/Fixture/Details/" + id);
        }

        [HttpPost]
        public IActionResult Complete(int id)
        {
            DataRow f = FixtureDAL.GetByID(id);
            if (Utils.ToInt(f["StatusID"]) != Constants.FIX_FIXED)
            {
                TempData["Error"] = "Only fixed fixtures can be completed.";
                return Redirect("/Fixture/Details/" + id);
            }
            FixtureDAL.SetStatus(id, Constants.FIX_COMPLETED, CurrentUserName);
            // vessel open again at discharge port (the trigger guessed a date, keep it)
            SqlHelper.ExecuteNonQuery("UPDATE tblVessel SET VesselStatus = 'OPEN' WHERE VesselID = @V", "@V", f["VesselID"]);
            return Redirect("/Fixture/Details/" + id);
        }

        [HttpPost]
        public IActionResult SaveSplits(int id, int commissionId, int[] splitUser, decimal[] splitPct)
        {
            if (!IsInRole(Constants.ROLE_DESKHEAD) && !IsInRole(Constants.ROLE_ADMIN)) return AccessDenied();
            decimal total = 0;
            foreach (decimal p in splitPct) total += p;
            if (total != 100)
                TempData["Error"] = "Warning: splits total " + total + "% (saved anyway).";
            CommissionDAL.SaveSplits(commissionId, splitUser, splitPct);
            return Redirect("/Fixture/Details/" + id);
        }

        [HttpPost]
        public IActionResult SaveRemarks(int id, string remarks)
        {
            FixtureDAL.UpdateRemarks(id, remarks, CurrentUserName);
            return Redirect("/Fixture/Details/" + id);
        }

        public IActionResult Export(string year)
        {
            DataTable dt = FixtureDAL.List(year, null, null);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Ref,CP Date,Status,Vessel,Type,Owner,Charterer,Charter,Cargo,Qty,Days,Load,Discharge,Rate,Basis,Gross USD,Brokerage %,Broker");
            foreach (DataRow r in dt.Rows)
            {
                sb.AppendLine(string.Join(",", r["FixtureRef"], Utils.FormatDate(r["CPDate"]), Constants.FixtureStatusName(Utils.ToInt(r["StatusID"])),
                    Utils.CsvEscape(r["VesselName"]), r["TypeCode"], Utils.CsvEscape(r["OwnerName"]), Utils.CsvEscape(r["ChartererName"]),
                    r["CharterType"], Utils.CsvEscape(r["Cargo"]), r["Quantity"], r["DurationDays"], Utils.CsvEscape(r["LoadPort"]),
                    Utils.CsvEscape(r["DischargePort"]), r["FreightRate"], r["RateBasis"], r["GrossFreightUSD"], r["BrokeragePct"], r["BrokerInitials"]));
            }
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "Fixtures_" + (year ?? "ALL") + ".csv");
        }

        /// <summary>Builds the plain-text "recap" the brokers paste into emails. Format is sacred - do not change.</summary>
        private string BuildRecap(DataRow f)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RECAP - " + f["FixtureRef"] + (Utils.ToInt(f["StatusID"]) == Constants.FIX_ON_SUBS ? " - ON SUBS" : " - FIXED CLEAN"));
            sb.AppendLine("========================================");
            sb.AppendLine("CP DATE    : " + Utils.FormatDate(f["CPDate"]).ToUpper());
            sb.AppendLine("OWNERS     : " + Utils.ToStr(f["OwnerName"]).ToUpper());
            sb.AppendLine("CHARTERERS : " + Utils.ToStr(f["ChartererName"]).ToUpper());
            sb.AppendLine("VESSEL     : MV " + Utils.ToStr(f["VesselName"]).ToUpper() + " (IMO " + f["IMONumber"] + ") " + string.Format("{0:#,##0}", Utils.ToInt(f["DWT"])) + " DWT");
            if (Utils.ToStr(f["CharterType"]) == "TC")
            {
                sb.AppendLine("PERIOD     : ABT " + f["DurationDays"] + " DAYS");
                sb.AppendLine("DELIVERY   : " + Utils.ToStr(f["LoadPort"]).ToUpper() + " " + Utils.FormatDate(f["LaycanFrom"]).ToUpper() + "/" + Utils.FormatDate(f["LaycanTo"]).ToUpper());
                sb.AppendLine("HIRE       : " + Utils.FormatRate(f["FreightRate"], f["RateBasis"]).ToUpper());
            }
            else
            {
                sb.AppendLine("CARGO      : " + string.Format("{0:#,##0}", Utils.ToInt(f["Quantity"])) + " MT " + Utils.ToStr(f["Cargo"]).ToUpper() + " 10PCT MOLOO");
                sb.AppendLine("LOAD       : " + Utils.ToStr(f["LoadPort"]).ToUpper());
                sb.AppendLine("DISCHARGE  : " + Utils.ToStr(f["DischargePort"]).ToUpper());
                sb.AppendLine("LAYCAN     : " + Utils.FormatDate(f["LaycanFrom"]).ToUpper() + "/" + Utils.FormatDate(f["LaycanTo"]).ToUpper());
                sb.AppendLine("FREIGHT    : " + Utils.FormatRate(f["FreightRate"], f["RateBasis"]).ToUpper());
            }
            sb.AppendLine("COMMISSION : " + Utils.ToDecimal(f["AddressCommPct"]).ToString("0.00") + " PCT ADDCOMM + " + Utils.ToDecimal(f["BrokeragePct"]).ToString("0.00") + " PCT BROKERAGE");
            sb.AppendLine("CP FORM    : " + f["CPForm"] + " WITH LOGICAL AMENDMENTS");
            if (Utils.ToInt(f["StatusID"]) == Constants.FIX_ON_SUBS)
                sb.AppendLine("SUBJECTS   : CHRTRS SUBS / SHIPPERS APPROVAL - DUE " + Utils.ToDate(f["SubsDueDate"])?.ToString("dd-MMM HH:mm").ToUpper() + " LONDON");
            sb.AppendLine("BROKER     : " + Utils.ToStr(f["BrokerName"]).ToUpper());
            sb.AppendLine("--END--");
            return sb.ToString();
        }
    }
}
