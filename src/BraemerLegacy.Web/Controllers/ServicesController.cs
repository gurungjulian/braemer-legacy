using System;
using System.Data;
using System.IO;
using System.Text;
using System.Xml;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    /// <summary>
    /// Replacement for the old BraemerLegacyService.asmx SOAP service. The market-report
    /// generator and the accounts system (SunSystems import) still call these URLs and
    /// expect the same XML shape, so DO NOT CHANGE ELEMENT NAMES.
    /// Auth: shared API key in the query string (FD-1500).
    /// </summary>
    [Route("Services/BraemerLegacyService.asmx")]
    public class ServicesController : BaseController
    {
        protected override bool RequiresLogin { get { return false; } }

        private bool CheckKey()
        {
            string expected = LookupDAL.GetSetting("ServiceApiKey", "fd-legacy-key");
            return Request.Query["apiKey"] == expected;
        }

        [HttpGet("GetPositionList")]
        public IActionResult GetPositionList(string segment)
        {
            if (!CheckKey()) return Unauthorized();
            DataTable dt = VesselDAL.PositionList(null, segment, null, null, DateTime.Today.AddDays(-3), DateTime.Today.AddDays(45));
            dt.TableName = "Vessel";
            return XmlResult(dt, "PositionList");
        }

        [HttpGet("GetFixtures")]
        public IActionResult GetFixtures(string year)
        {
            if (!CheckKey()) return Unauthorized();
            DataTable dt = FixtureDAL.List(year ?? DateTime.Now.Year.ToString(), null, null);
            dt.TableName = "Fixture";
            return XmlResult(dt, "Fixtures");
        }

        [HttpGet("GetCommissionInvoices")]
        public IActionResult GetCommissionInvoices()
        {
            if (!CheckKey()) return Unauthorized();
            DataTable dt = CommissionDAL.List(true);
            dt.TableName = "Invoice";
            return XmlResult(dt, "CommissionInvoices");
        }

        // DataSet.WriteXml-style output, as the asmx service returned.
        private IActionResult XmlResult(DataTable dt, string rootName)
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 };
            using (StringWriter sw = new StringWriter(sb))
            using (XmlWriter w = XmlWriter.Create(sw, settings))
            {
                w.WriteStartDocument();
                w.WriteStartElement(rootName, "http://tempuri.org/");
                w.WriteAttributeString("generated", DateTime.Now.ToString("s"));
                foreach (DataRow r in dt.Rows)
                {
                    w.WriteStartElement(dt.TableName);
                    foreach (DataColumn c in dt.Columns)
                    {
                        if (r[c] == DBNull.Value) continue;
                        w.WriteElementString(c.ColumnName, Utils.ToStr(r[c]));
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                w.WriteEndDocument();
            }
            return Content(sb.ToString().Replace("utf-16", "utf-8"), "text/xml", Encoding.UTF8);
        }
    }
}
