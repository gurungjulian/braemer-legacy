using System;
using System.Collections.Generic;
using System.Data;

namespace BraemerLegacy.Data
{
    /// <summary>
    /// Lookup lists cached in static fields for the life of the process.
    /// Not thread-safe and never invalidated - restart the app pool after editing ports. (FD-1188)
    /// </summary>
    public static class LookupDAL
    {
        private static DataTable _ports;
        private static DataTable _vesselTypes;
        private static Dictionary<string, string> _settings;

        public static DataTable Ports
        {
            get
            {
                if (_ports == null) _ports = SqlHelper.ExecuteDataTable("SELECT PortID, UNLocode, PortName, Country, Region FROM tblPort ORDER BY PortName");
                return _ports;
            }
        }

        public static DataTable VesselTypes
        {
            get
            {
                if (_vesselTypes == null) _vesselTypes = SqlHelper.ExecuteDataTable("SELECT * FROM tblVesselType ORDER BY Segment, MinDWT DESC");
                return _vesselTypes;
            }
        }

        public static DataTable Regions()
        {
            return SqlHelper.ExecuteDataTable("SELECT DISTINCT Region FROM tblPort ORDER BY Region");
        }

        public static DataTable Countries()
        {
            return SqlHelper.ExecuteDataTable("SELECT DISTINCT Country FROM tblCompany WHERE Country IS NOT NULL ORDER BY Country");
        }

        public static DataTable Offices()
        {
            return SqlHelper.ExecuteDataTable("SELECT * FROM tblOffice ORDER BY OfficeCode");
        }

        public static string GetSetting(string key, string defaultValue = null)
        {
            if (_settings == null)
            {
                Dictionary<string, string> s = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow r in SqlHelper.ExecuteDataTable("SELECT SettingKey, SettingValue FROM tblSystemSetting").Rows)
                    s[(string)r["SettingKey"]] = r["SettingValue"] == DBNull.Value ? null : (string)r["SettingValue"];
                _settings = s;
            }
            string v;
            return _settings.TryGetValue(key, out v) && v != null ? v : defaultValue;
        }

        public static void SaveSetting(string key, string value)
        {
            SqlHelper.ExecuteNonQuery("INSERT OR REPLACE INTO tblSystemSetting (SettingKey, SettingValue) VALUES (@K, @V)", "@K", key, "@V", value);
            _settings = null;
        }

        public static DataTable AllSettings()
        {
            return SqlHelper.ExecuteDataTable("SELECT * FROM tblSystemSetting ORDER BY SettingKey");
        }

        public static void ClearCache()
        {
            _ports = null; _vesselTypes = null; _settings = null;
        }
    }
}
