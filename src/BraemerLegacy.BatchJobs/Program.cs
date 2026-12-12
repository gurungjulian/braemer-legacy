using System;
using System.Data;
using System.IO;
using System.Text;
using BraemerLegacy.Common;
using BraemerLegacy.Data;

namespace BraemerLegacy.BatchJobs
{
    /// <summary>
    /// Nightly housekeeping. Usage:
    ///   BraemerLegacy.BatchJobs [ALL | OVERDUE | KYC | OFFERS | POSITIONS | EXPORT] [--config path]
    /// Returns 0 on success, 1 if any task failed (Task Scheduler emails ops on non-zero).
    /// </summary>
    public class Program
    {
        public static int Main(string[] args)
        {
            string task = args.Length > 0 && !args[0].StartsWith("--") ? args[0].ToUpper() : "ALL";
            string configPath = FindConfig(args);
            ConfigurationManager.Load(configPath);
            Console.WriteLine("BraemerLegacy batch starting - task=" + task + " config=" + configPath);
            Logger.Info("Batch starting: " + task);

            DbInitializer.EnsureDatabase();
            int failures = 0;

            if (task == "ALL" || task == "OVERDUE") failures += Run("Mark overdue commissions", MarkOverdueCommissions);
            if (task == "ALL" || task == "KYC") failures += Run("Expire KYC", ExpireKyc);
            if (task == "ALL" || task == "OFFERS") failures += Run("Expire offers", ExpireOffers);
            if (task == "ALL" || task == "POSITIONS") failures += Run("Flag stale positions", FlagStalePositions);
            if (task == "ALL" || task == "EXPORT") failures += Run("Export fixtures CSV", ExportFixtures);

            Console.WriteLine("Batch finished with " + failures + " failure(s)");
            Logger.Info("Batch finished. Failures: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static string FindConfig(string[] args)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "--config") return args[i + 1];
            // App.config sits next to the project; when run from bin/ walk up to find it.
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 5 && dir != null; i++)
            {
                string candidate = Path.Combine(dir, "App.config");
                if (File.Exists(candidate) && File.Exists(Path.Combine(dir, "BraemerLegacy.BatchJobs.csproj"))) return candidate;
                dir = Path.GetDirectoryName(dir.TrimEnd(Path.DirectorySeparatorChar));
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "App.config");
        }

        private static int Run(string name, Func<string> job)
        {
            DateTime start = DateTime.Now;
            try
            {
                string result = job();
                string line = string.Format("  [OK]   {0,-28} {1} ({2:0}ms)", name, result, (DateTime.Now - start).TotalMilliseconds);
                Console.WriteLine(line);
                Logger.Info(line.Trim());
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [FAIL] " + name + ": " + ex.Message);
                Logger.Error("Batch task failed: " + name, ex);
                return 1;
            }
        }

        public static string MarkOverdueCommissions()
        {
            int n = CommissionDAL.MarkOverdue();
            return n + " invoice(s) marked OVERDUE";
        }

        public static string ExpireKyc()
        {
            int n = SqlHelper.ExecuteNonQuery("UPDATE tblCompany SET KYCStatus = 'EXPIRED', ModifiedBy = 'BATCH', ModifiedDate = CURRENT_TIMESTAMP WHERE KYCStatus = 'APPROVED' AND KYCExpiryDate < date('now')");
            return n + " compan(ies) KYC expired";
        }

        public static string ExpireOffers()
        {
            int n = SqlHelper.ExecuteNonQuery("UPDATE tblOffer SET OfferStatus = 'EXPIRED' WHERE OfferStatus = 'LIVE' AND ExpiryDate < datetime('now')");
            return n + " offer(s) expired";
        }

        public static string FlagStalePositions()
        {
            int days = ConfigurationManager.GetInt("StalePositionDays", 7);
            int n = SqlHelper.ExecuteNonQuery("UPDATE tblVessel SET VesselStatus = 'UNKNOWN' WHERE VesselStatus = 'OPEN' AND OpenDate < date('now', '-' || @D || ' days')", "@D", days);
            return n + " vessel(s) set to UNKNOWN";
        }

        public static string ExportFixtures()
        {
            string dir = ConfigurationManager.GetPath("ExportDirectory");
            Directory.CreateDirectory(dir);
            DataTable dt = FixtureDAL.List(DateTime.Now.Year.ToString(), null, null);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("FixtureRef,CPDate,Status,Vessel,Owner,Charterer,GrossUSD,BrokeragePct");
            foreach (DataRow r in dt.Rows)
                sb.AppendLine(string.Join(",", r["FixtureRef"], Utils.FormatDate(r["CPDate"]), Constants.FixtureStatusName(Utils.ToInt(r["StatusID"])),
                    Utils.CsvEscape(r["VesselName"]), Utils.CsvEscape(r["OwnerName"]), Utils.CsvEscape(r["ChartererName"]), r["GrossFreightUSD"], r["BrokeragePct"]));
            string file = Path.Combine(dir, "fixtures_" + DateTime.Now.ToString("yyyyMMdd") + ".csv");
            File.WriteAllText(file, sb.ToString());
            return dt.Rows.Count + " rows -> " + file;
        }
    }
}
