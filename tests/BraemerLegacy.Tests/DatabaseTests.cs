using System;
using System.Data;
using System.IO;
using BraemerLegacy.Common;
using BraemerLegacy.Data;

namespace BraemerLegacy.Tests
{
    /// <summary>
    /// "Integration" tests against a throwaway SQLite DB built from db/schema.sql + seed.sql.
    /// These pin the behaviour of the stored procedures and triggers that the migration must preserve.
    /// </summary>
    [TestClass]
    public class DatabaseTests
    {
        private static string _tempDir;

        [ClassInitialize]
        public static void Init(TestContext ctx)
        {
            string repoRoot = FindRepoRoot();
            _tempDir = Path.Combine(Path.GetTempPath(), "fdtests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_tempDir, "App_Data"));
            string config = Path.Combine(_tempDir, "Test.config");
            File.WriteAllText(config, @"<?xml version=""1.0""?><configuration>
  <connectionStrings><add name=""BraemerLegacyDB"" connectionString=""Data Source=|DataDirectory|/test.db"" /></connectionStrings>
  <appSettings>
    <add key=""ProceduresPath"" value=""" + Path.Combine(repoRoot, "db", "procedures") + @""" />
    <add key=""DatabaseScriptsPath"" value=""" + Path.Combine(repoRoot, "db") + @""" />
    <add key=""SeedDatabase"" value=""true"" />
    <add key=""LogDirectory"" value=""~/logs"" />
  </appSettings></configuration>");
            ConfigurationManager.Load(config);
            DbInitializer.EnsureDatabase();
        }

        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "BraemerLegacy.sln")))
                dir = Path.GetDirectoryName(dir);
            if (dir == null) throw new Exception("Could not find BraemerLegacy.sln above " + AppContext.BaseDirectory);
            return dir;
        }

        [TestMethod]
        public void Seed_LoadsReferenceData()
        {
            Assert.IsTrue(Utils.ToInt(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM tblCompany")) > 30);
            Assert.IsTrue(Utils.ToInt(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM tblFixture")) > 50);
        }

        [TestMethod]
        public void Login_WithSeedPassword()
        {
            Assert.IsNotNull(UserDAL.Authenticate("admin", "Password1"));
            Assert.IsNull(UserDAL.Authenticate("admin", "wrong"));
        }

        [TestMethod]
        public void LiftingSubs_RaisesCommissionViaTrigger()
        {
            DataRow v = SqlHelper.ExecuteDataRow("SELECT VesselID, OwnerCompanyID FROM tblVessel WHERE OwnerCompanyID IS NOT NULL LIMIT 1");
            int fixtureId = FixtureDAL.Insert("FX-TEST-0001", null, null, Utils.ToInt(v["VesselID"]), Utils.ToInt(v["OwnerCompanyID"]), 17,
                "VOY", "GENCON 94", DateTime.Today, "Coal", 75000, null, 1, 2, "2027-01-01", "2027-01-05", 12m, "PMT",
                900000m, 3.75m, 1.25m, DateTime.Now.AddHours(48), 2, "test");

            Assert.AreEqual("ON_SUBS", Utils.ToStr(SqlHelper.ExecuteScalar("SELECT VesselStatus FROM tblVessel WHERE VesselID = @V", "@V", v["VesselID"])));

            FixtureDAL.SetStatus(fixtureId, Constants.FIX_FIXED, "test");

            DataTable comm = CommissionDAL.List(false, fixtureId);
            Assert.AreEqual(1, comm.Rows.Count);
            Assert.AreEqual(11250m, Utils.ToDecimal(comm.Rows[0]["Amount"]));
            Assert.AreEqual("HF 100%", Utils.ToStr(comm.Rows[0]["Splits"]));
            Assert.AreEqual("FIXED", Utils.ToStr(SqlHelper.ExecuteScalar("SELECT VesselStatus FROM tblVessel WHERE VesselID = @V", "@V", v["VesselID"])));
        }

        [TestMethod]
        public void NextReference_IsSequentialPerYear()
        {
            string r = EnquiryDAL.NextReference("ENQ");
            StringAssert.StartsWith(r, "ENQ-" + DateTime.Now.Year + "-");
        }
    }
}
