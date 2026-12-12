using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class CompanyController : BaseController
    {
        public IActionResult Index(string q, string type, string country, string sort, int page = 1, bool inactive = false)
        {
            int pageSize = ConfigurationManager.GetInt("PageSize", 25);
            if (page < 1) page = 1;
            int total;
            DataTable dt = CompanyDAL.Search(q, type, country, inactive, sort, page, pageSize, out total);

            ViewBag.Q = q; ViewBag.Type = type; ViewBag.Country = country; ViewBag.Sort = sort; ViewBag.Inactive = inactive;
            ViewBag.Page = page; ViewBag.TotalCount = total; ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
            ViewBag.Countries = LookupDAL.Countries();
            return View(dt);
        }

        public IActionResult Details(int id)
        {
            DataRow c = CompanyDAL.GetByID(id);
            if (c == null) return NotFound();
            ViewBag.Company = c;
            ViewBag.Contacts = CompanyDAL.GetContacts(id);
            ViewBag.Activity = ActivityDAL.List(id, null, null, null, 50);
            ViewBag.Fixtures = FixtureDAL.List(null, null, null, id);
            ViewBag.Enquiries = EnquiryDAL.List(null, false, null, null, id);
            ViewBag.Vessels = VesselDAL.PositionList(null, null, null, null, null, null, id);

            // KYC warning logic (also in the batch job and usp_Dashboard_Stats, slightly differently)
            string kyc = Utils.ToStr(c["KYCStatus"]);
            DateTime? exp = Utils.ToDate(c["KYCExpiryDate"]);
            if (kyc != "APPROVED") ViewBag.KycWarning = "KYC status is " + kyc + ". Do not fix business with this company until Compliance approves.";
            else if (exp.HasValue && exp.Value < DateTime.Today.AddDays(ConfigurationManager.GetInt("KycWarningDays", 30)))
                ViewBag.KycWarning = "KYC expires on " + Utils.FormatDate(exp) + ". Ask Compliance to renew.";
            return View();
        }

        [HttpGet]
        public IActionResult Edit(int? id)
        {
            ViewBag.Company = id.HasValue ? CompanyDAL.GetByID(id.Value) : null;
            ViewBag.Brokers = UserDAL.GetBrokers();
            return View();
        }

        [HttpPost]
        public IActionResult Edit(int? id, string dummy = null)
        {
            string name = FormStr("CompanyName");
            string[] types = Request.Form["CompanyType"];
            string companyType = types != null ? string.Join(",", types) : null;

            if (name == null || string.IsNullOrEmpty(companyType))
            {
                TempData["Error"] = "Company name and at least one type are required.";
                return Redirect(id.HasValue ? "/Company/Edit/" + id : "/Company/Edit");
            }

            string kyc = FormStr("KYCStatus");
            // Only Admin can approve KYC (Compliance use the admin account...)
            if (kyc == "APPROVED" && !IsInRole(Constants.ROLE_ADMIN))
            {
                DataRow existing = id.HasValue ? CompanyDAL.GetByID(id.Value) : null;
                if (existing == null || Utils.ToStr(existing["KYCStatus"]) != "APPROVED")
                {
                    TempData["Error"] = "Only Compliance (Admin) can approve KYC. Status left as PENDING.";
                    kyc = "PENDING";
                }
            }

            if (id.HasValue)
            {
                CompanyDAL.Update(id.Value, name, FormStr("ShortName"), companyType, FormStr("Country"), FormStr("City"), FormStr("Address"),
                    FormStr("Website"), FormStr("CreditRating"), kyc, FormDate("KYCExpiryDate"), FormInt("AccountManagerUserID"),
                    FormStr("Notes"), Request.Form["IsActive"] == "on" || Request.Form["IsActive"] == "true", CurrentUserName);
                TempData["Message"] = "Company saved.";
                return Redirect("/Company/Details/" + id);
            }
            int newId = CompanyDAL.Insert(name, FormStr("ShortName"), companyType, FormStr("Country"), FormStr("City"), FormStr("Address"),
                FormStr("Website"), FormStr("CreditRating"), kyc, FormDate("KYCExpiryDate"), FormInt("AccountManagerUserID"),
                FormStr("Notes"), CurrentUserName);
            TempData["Message"] = "Company created.";
            return Redirect("/Company/Details/" + newId);
        }

        [HttpPost]
        public IActionResult AddContact(int id)
        {
            if (FormStr("FirstName") == null || FormStr("LastName") == null)
            {
                TempData["Error"] = "First and last name are required.";
            }
            else
            {
                CompanyDAL.InsertContact(id, FormStr("FirstName"), FormStr("LastName"), FormStr("JobTitle"), FormStr("Email"),
                    FormStr("Phone"), FormStr("Mobile"), Request.Form["IsPrimary"] == "on");
                TempData["Message"] = "Contact added.";
            }
            return Redirect("/Company/Details/" + id + "#contacts");
        }

        [HttpPost]
        public IActionResult RemoveContact(int id, int contactId)
        {
            CompanyDAL.DeactivateContact(contactId);
            return Redirect("/Company/Details/" + id + "#contacts");
        }

        // AJAX - used by the enquiry form to fill the contact dropdown
        public IActionResult ContactsJson(int id)
        {
            DataTable dt = CompanyDAL.GetContacts(id);
            var list = new System.Collections.Generic.List<object>();
            foreach (DataRow r in dt.Rows)
                list.Add(new { id = r["ContactID"], name = r["FirstName"] + " " + r["LastName"] });
            return Json(list);
        }
    }
}
