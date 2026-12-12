using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class EnquiryController : BaseController
    {
        public IActionResult Index(int? status, string desk, string mine, string all)
        {
            bool liveOnly = string.IsNullOrEmpty(all) && !status.HasValue;
            int? broker = mine == "1" ? CurrentUserID : (int?)null;
            DataTable dt = EnquiryDAL.List(status, liveOnly, broker, desk);
            ViewBag.Status = status; ViewBag.Desk = desk; ViewBag.Mine = mine; ViewBag.All = all;
            return View(dt);
        }

        public IActionResult Details(int id)
        {
            DataRow e = EnquiryDAL.GetByID(id);
            if (e == null) return NotFound();
            ViewBag.Enquiry = e;
            ViewBag.Offers = EnquiryDAL.GetOffers(id);
            int status = Utils.ToInt(e["StatusID"]);
            if (status == Constants.ENQ_OPEN || status == Constants.ENQ_WORKING)
                ViewBag.Matches = EnquiryDAL.MatchVessels(id, ConfigurationManager.GetInt("VesselMatchWindowDays", 10));
            ViewBag.Activity = ActivityDAL.List(null, id, null, null, 50);
            ViewBag.Vessels = VesselDAL.GetDropdownList(Utils.ToNullableInt(e["VesselTypeID"]));
            ViewBag.Fixture = SqlHelper.ExecuteDataRow("SELECT FixtureID, FixtureRef, StatusID FROM tblFixture WHERE EnquiryID = @E ORDER BY FixtureID DESC LIMIT 1", "@E", id);
            return View();
        }

        [HttpGet]
        public IActionResult Create(int? companyId)
        {
            ViewBag.Charterers = CompanyDAL.GetDropdownList("CHARTERER");
            ViewBag.Brokers = UserDAL.GetBrokers();
            ViewBag.CompanyId = companyId;
            ViewBag.DefaultDesk = CurrentDesk;
            return View();
        }

        [HttpPost]
        public IActionResult Create()
        {
            int? chartererId = FormInt("ChartererCompanyID");
            string charterType = FormStr("CharterType");
            DateTime? laycanFrom = FormDate("LaycanFrom");
            DateTime? laycanTo = FormDate("LaycanTo");

            // --- validation, hand rolled ---
            string err = null;
            if (!chartererId.HasValue) err = "Charterer is required.";
            else if (charterType == null) err = "Charter type is required.";
            else if (!laycanFrom.HasValue || !laycanTo.HasValue) err = "Laycan is required.";
            else if (laycanTo < laycanFrom) err = "Laycan end must be after laycan start.";
            else if (charterType == "TC" && !FormInt("DurationDays").HasValue) err = "Duration is required for time charter.";
            else if (charterType != "TC" && !FormInt("Quantity").HasValue) err = "Quantity is required for voyage / COA.";
            if (err == null)
            {
                DataRow ch = CompanyDAL.GetByID(chartererId.Value);
                if (Utils.ToStr(ch["KYCStatus"]) == "REJECTED") err = "Charterer failed KYC. Enquiry cannot be entered.";
            }
            if (err != null)
            {
                TempData["Error"] = err;
                return Redirect("/Enquiry/Create");
            }

            string basis = FormStr("RateBasis") ?? (charterType == "TC" ? "PDPR" : "PMT");
            int brokerId = FormInt("BrokerUserID") ?? CurrentUserID;
            int id = EnquiryDAL.Insert(chartererId.Value, FormInt("ContactID"), charterType, FormInt("VesselTypeID"), FormStr("Cargo"),
                FormInt("Quantity"), FormInt("QuantityTolerancePct"), FormInt("DurationDays"), FormInt("LoadPortID"), FormInt("DischargePortID"),
                laycanFrom, laycanTo, FormDecimal("TargetRate"), basis, brokerId, FormStr("Desk") ?? CurrentDesk, FormStr("Remarks"), CurrentUserName);

            ActivityDAL.Insert("NOTE", chartererId, FormInt("ContactID"), id, null, "Enquiry entered", null, CurrentUserID);
            TempData["Message"] = "Enquiry created.";
            return Redirect("/Enquiry/Details/" + id);
        }

        [HttpPost]
        public IActionResult AddOffer(int id)
        {
            DataRow e = EnquiryDAL.GetByID(id);
            int? vesselId = FormInt("VesselID");
            decimal? rate = FormDecimal("FreightRate");
            if (!vesselId.HasValue || !rate.HasValue)
            {
                TempData["Error"] = "Vessel and rate are required.";
                return Redirect("/Enquiry/Details/" + id);
            }
            DataRow v = VesselDAL.GetByID(vesselId.Value);
            int? ownerId = Utils.ToNullableInt(v["OwnerCompanyID"]);
            if (!ownerId.HasValue)
            {
                TempData["Error"] = "Vessel has no owner on file. Update the vessel first.";
                return Redirect("/Enquiry/Details/" + id);
            }
            decimal brokerage = FormDecimal("BrokeragePct") ?? Utils.ToDecimal(LookupDAL.GetSetting("DefaultBrokeragePct", "1.25"));
            EnquiryDAL.InsertOffer(id, vesselId.Value, ownerId.Value, FormStr("OfferType") ?? "INDICATION", rate.Value,
                FormStr("RateBasis") ?? Utils.ToStr(e["RateBasis"]), FormDecimal("DemurrageRate"), FormDecimal("AddressCommPct") ?? 3.75m,
                brokerage, DateTime.Now.AddHours(FormInt("ExpiryHours") ?? 4), FormStr("Remarks"), CurrentUserName);

            if (Utils.ToInt(e["StatusID"]) == Constants.ENQ_OPEN)
                EnquiryDAL.SetStatus(id, Constants.ENQ_WORKING, CurrentUserName);

            ActivityDAL.Insert("NOTE", Utils.ToInt(e["ChartererCompanyID"]), null, id, null,
                "Offer: " + v["VesselName"] + " " + Utils.FormatRate(rate, FormStr("RateBasis") ?? e["RateBasis"]), null, CurrentUserID);
            TempData["Message"] = "Offer recorded.";
            return Redirect("/Enquiry/Details/" + id);
        }

        /// <summary>
        /// Accept an offer -> creates the fixture "on subjects".
        /// All of the fixture-creation business logic is here (and in the triggers).
        /// </summary>
        [HttpPost]
        public IActionResult AcceptOffer(int id, int offerId)
        {
            DataRow e = EnquiryDAL.GetByID(id);
            DataRow o = EnquiryDAL.GetOffer(offerId);
            if (e == null || o == null) return NotFound();

            int status = Utils.ToInt(e["StatusID"]);
            if (status != Constants.ENQ_OPEN && status != Constants.ENQ_WORKING)
            {
                TempData["Error"] = "Enquiry is " + Constants.EnquiryStatusName(status) + " - cannot accept offers.";
                return Redirect("/Enquiry/Details/" + id);
            }
            if (Utils.ToStr(o["OfferStatus"]) != "LIVE")
            {
                TempData["Error"] = "Only LIVE offers can be accepted.";
                return Redirect("/Enquiry/Details/" + id);
            }
            DataRow owner = CompanyDAL.GetByID(Utils.ToInt(o["OwnerCompanyID"]));
            if (Utils.ToStr(owner["KYCStatus"]) != "APPROVED" && !IsInRole(Constants.ROLE_ADMIN))
            {
                TempData["Error"] = "Owner KYC is " + owner["KYCStatus"] + ". Compliance must approve before fixing.";
                return Redirect("/Enquiry/Details/" + id);
            }

            string charterType = Utils.ToStr(e["CharterType"]);
            string basis = Utils.ToStr(o["RateBasis"]);
            decimal rate = Utils.ToDecimal(o["FreightRate"]);
            int? qty = Utils.ToNullableInt(e["Quantity"]);
            int? days = Utils.ToNullableInt(e["DurationDays"]);
            decimal wsFlat = Utils.ToDecimal(LookupDAL.GetSetting("WorldscaleFlatRateUSD", "20"));
            decimal gross = FreightCalculator.CalculateGrossFreight(charterType, basis, rate, qty, days, wsFlat);

            string cpForm;
            if (charterType == "TC") cpForm = "NYPE 2015";
            else
            {
                string segment = Utils.ToStr(SqlHelper.ExecuteScalar("SELECT Segment FROM tblVesselType WHERE VesselTypeID = (SELECT VesselTypeID FROM tblVessel WHERE VesselID = @V)", "@V", o["VesselID"]));
                cpForm = segment == "TANKER" ? "ASBATANKVOY" : segment == "GAS" ? "ASBAGASVOY" : "GENCON 94";
            }

            string fixtureRef = EnquiryDAL.NextReference("FX");
            int fixtureId = FixtureDAL.Insert(fixtureRef, id, offerId, Utils.ToInt(o["VesselID"]), Utils.ToInt(o["OwnerCompanyID"]),
                Utils.ToInt(e["ChartererCompanyID"]), charterType, cpForm, DateTime.Today, Utils.ToStr(e["Cargo"]), qty, days,
                Utils.ToNullableInt(e["LoadPortID"]), Utils.ToNullableInt(e["DischargePortID"]), e["LaycanFrom"], e["LaycanTo"],
                rate, basis, gross, Utils.ToDecimal(o["AddressCommPct"]), Utils.ToDecimal(o["BrokeragePct"]),
                DateTime.Now.AddHours(ConfigurationManager.GetInt("SubsDueHours", 48)), Utils.ToInt(e["BrokerUserID"]), CurrentUserName);

            EnquiryDAL.SetOfferStatus(offerId, "ACCEPTED");
            EnquiryDAL.DeclineOtherOffers(id, offerId);
            ActivityDAL.Insert("NOTE", Utils.ToInt(e["ChartererCompanyID"]), null, id, fixtureId, "On subs: " + fixtureRef, null, CurrentUserID);

            if (ConfigurationManager.GetBool("SendEmails"))
            {
                // TODO: SmtpClient code removed in 2020 when the relay was decommissioned
            }
            TempData["Message"] = "Fixture " + fixtureRef + " created on subjects.";
            return Redirect("/Fixture/Details/" + fixtureId);
        }

        [HttpPost]
        public IActionResult SetStatus(int id, int status)
        {
            DataRow e = EnquiryDAL.GetByID(id);
            int current = Utils.ToInt(e["StatusID"]);
            if (current == Constants.ENQ_FIXED || current == Constants.ENQ_ON_SUBS)
            {
                TempData["Error"] = "Fixed / on subs enquiries are managed from the fixture.";
                return Redirect("/Enquiry/Details/" + id);
            }
            if (status == Constants.ENQ_WITHDRAWN || status == Constants.ENQ_OPEN || status == Constants.ENQ_FAILED)
            {
                EnquiryDAL.SetStatus(id, status, CurrentUserName);
                if (status != Constants.ENQ_OPEN)
                    SqlHelper.ExecuteNonQuery("UPDATE tblOffer SET OfferStatus = 'EXPIRED' WHERE EnquiryID = @E AND OfferStatus = 'LIVE'", "@E", id);
            }
            return Redirect("/Enquiry/Details/" + id);
        }
    }
}
