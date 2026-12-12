using System;
using System.Data;
using System.Text;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class VesselController : BaseController
    {
        // Position list
        public IActionResult Index(string q, string segment, int? type, string region, DateTime? from, DateTime? to)
        {
            if (segment == null && q == null && !Request.Query.ContainsKey("segment"))
            {
                // default to the user's desk
                string desk = CurrentDesk;
                if (!string.IsNullOrEmpty(desk) && Array.IndexOf(Constants.DESKS, desk) >= 0) segment = desk;
            }
            DataTable dt = VesselDAL.PositionList(q, segment, type, region, from, to);
            ViewBag.Q = q; ViewBag.Segment = segment; ViewBag.Type = type; ViewBag.Region = region;
            ViewBag.From = from; ViewBag.To = to;
            ViewBag.Regions = LookupDAL.Regions();
            return View(dt);
        }

        public IActionResult Details(int id)
        {
            DataRow v = VesselDAL.GetByID(id);
            if (v == null) return NotFound();
            ViewBag.Vessel = v;
            ViewBag.Fixtures = FixtureDAL.List(null, null, null, null, id);
            return View();
        }

        [HttpPost]
        public IActionResult UpdatePosition(int id)
        {
            string status = FormStr("VesselStatus") ?? "OPEN";
            DateTime? openDate = FormDate("OpenDate");
            if (status == "OPEN" && !openDate.HasValue)
            {
                TempData["Error"] = "An open vessel needs an open date.";
                return Redirect("/Vessel/Details/" + id);
            }
            VesselDAL.UpdatePosition(id, FormInt("OpenPortID"), openDate, status, FormStr("Remarks"), CurrentUserName);
            TempData["Message"] = "Position updated.";
            return Redirect("/Vessel/Details/" + id);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Owners = CompanyDAL.GetDropdownList("OWNER");
            return View();
        }

        [HttpPost]
        public IActionResult Create(string IMONumber, string VesselName, int VesselTypeID, int DWT, int? YearBuilt, string Flag, int? OwnerCompanyID)
        {
            // IMO check digit validation (copied from a forum post, 2012)
            if (string.IsNullOrEmpty(IMONumber) || IMONumber.Length != 7 || !IsValidImo(IMONumber))
            {
                TempData["Error"] = "IMO number is not valid.";
                return Redirect("/Vessel/Create");
            }
            if (VesselDAL.ImoExists(IMONumber))
            {
                TempData["Error"] = "A vessel with IMO " + IMONumber + " already exists.";
                return Redirect("/Vessel/Create");
            }
            int id = VesselDAL.Insert(IMONumber, VesselName.ToUpper(), VesselTypeID, DWT, YearBuilt, Flag, OwnerCompanyID);
            return Redirect("/Vessel/Details/" + id);
        }

        public static bool IsValidImo(string imo)
        {
            int sum = 0;
            for (int i = 0; i < 6; i++)
            {
                if (!char.IsDigit(imo[i])) return false;
                sum += (imo[i] - '0') * (7 - i);
            }
            return char.IsDigit(imo[6]) && sum % 10 == imo[6] - '0';
        }

        // "Export to Excel" - actually CSV with an .xls-ish name, as it always was.
        public IActionResult Export(string segment)
        {
            DataTable dt = VesselDAL.PositionList(null, segment, null, null, null, null);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Vessel,IMO,Type,DWT,Built,Owner,Open Port,Region,Open Date,Status,Remarks");
            foreach (DataRow r in dt.Rows)
            {
                sb.AppendLine(string.Join(",", Utils.CsvEscape(r["VesselName"]), r["IMONumber"], r["TypeCode"], r["DWT"], r["YearBuilt"],
                    Utils.CsvEscape(r["OwnerName"]), Utils.CsvEscape(r["OpenPort"]), r["OpenRegion"], Utils.FormatDate(r["OpenDate"]),
                    r["VesselStatus"], Utils.CsvEscape(r["Remarks"])));
            }
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "PositionList_" + (segment ?? "ALL") + "_" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
        }
    }
}
