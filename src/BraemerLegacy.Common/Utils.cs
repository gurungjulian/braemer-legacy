using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BraemerLegacy.Common
{
    public static class Utils
    {
        // Unsalted SHA1. Security flagged this in the 2019 pen test (FD-990). Still open.
        public static string HashPassword(string plain)
        {
            using (SHA1 sha = SHA1.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(plain ?? ""));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static int ToInt(object o, int def = 0)
        {
            if (o == null || o == DBNull.Value) return def;
            int i;
            return int.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), out i) ? i : def;
        }

        public static int? ToNullableInt(object o)
        {
            if (o == null || o == DBNull.Value || Convert.ToString(o) == "") return null;
            int i;
            return int.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), out i) ? i : (int?)null;
        }

        public static decimal ToDecimal(object o, decimal def = 0)
        {
            if (o == null || o == DBNull.Value) return def;
            decimal d;
            return decimal.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out d) ? d : def;
        }

        public static string ToStr(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }

        public static DateTime? ToDate(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            if (o is DateTime) return (DateTime)o;
            DateTime d;
            return DateTime.TryParse(Convert.ToString(o), CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
        }

        /// <summary>dd-MMM-yy, the format the brokers asked for in 2010.</summary>
        public static string FormatDate(object o)
        {
            DateTime? d = ToDate(o);
            return d.HasValue ? d.Value.ToString("dd-MMM-yy", CultureInfo.InvariantCulture) : "";
        }

        public static string FormatMoney(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            return ToDecimal(o).ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        public static string FormatRate(object rate, object basis)
        {
            string b = ToStr(basis);
            decimal r = ToDecimal(rate);
            if (b == "WS") return "WS " + r.ToString("0.##", CultureInfo.InvariantCulture);
            if (b == "PDPR") return "$" + r.ToString("#,##0", CultureInfo.InvariantCulture) + " pdpr";
            if (b == "LUMPSUM") return "$" + r.ToString("#,##0", CultureInfo.InvariantCulture) + " ls";
            return "$" + r.ToString("0.00", CultureInfo.InvariantCulture) + " pmt";
        }

        public static string CsvEscape(object o)
        {
            string s = ToStr(o);
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }

    /// <summary>Poor man's log4net. Writes to App_Data/logs/braemer-legacy-yyyyMMdd.log</summary>
    public static class Logger
    {
        private static readonly object _lock = new object();

        public static void Info(string msg) { Write("INFO", msg); }
        public static void Warn(string msg) { Write("WARN", msg); }
        public static void Error(string msg, Exception ex = null) { Write("ERROR", msg + (ex != null ? " :: " + ex : "")); }

        private static void Write(string level, string msg)
        {
            try
            {
                string dir = ConfigurationManager.GetPath("LogDirectory") ?? Path.Combine(AppContext.BaseDirectory, "logs");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "braemer-legacy-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                lock (_lock)
                {
                    File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + msg + Environment.NewLine);
                }
            }
            catch
            {
                // swallow - logging must never break the app
            }
        }
    }
}
