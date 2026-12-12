using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Xml;

namespace BraemerLegacy.Common
{
    /// <summary>
    /// Home-grown replacement for System.Configuration.ConfigurationManager.
    /// Reads appSettings and connectionStrings out of Web.config / App.config so
    /// the old config files kept working when we moved off .NET Framework 4.5.
    /// DO NOT add new settings to appsettings.json - ops only edit Web.config.
    /// </summary>
    public static class ConfigurationManager
    {
        private static NameValueCollection _appSettings = new NameValueCollection();
        private static Dictionary<string, string> _connectionStrings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static string _configPath;

        public static NameValueCollection AppSettings { get { return _appSettings; } }
        public static Dictionary<string, string> ConnectionStrings { get { return _connectionStrings; } }
        public static string ConfigPath { get { return _configPath; } }
        public static string BaseDirectory { get; private set; }

        public static void Load(string configFilePath)
        {
            if (!File.Exists(configFilePath))
                throw new FileNotFoundException("Config file not found: " + configFilePath);

            _configPath = configFilePath;
            BaseDirectory = Path.GetDirectoryName(Path.GetFullPath(configFilePath));
            _appSettings = new NameValueCollection();
            _connectionStrings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            XmlDocument doc = new XmlDocument();
            doc.Load(configFilePath);

            foreach (XmlNode node in doc.SelectNodes("/configuration/appSettings/add"))
            {
                _appSettings[node.Attributes["key"].Value] = node.Attributes["value"].Value;
            }
            foreach (XmlNode node in doc.SelectNodes("/configuration/connectionStrings/add"))
            {
                string cs = node.Attributes["connectionString"].Value;
                cs = cs.Replace("|DataDirectory|", Path.Combine(BaseDirectory, "App_Data"));
                _connectionStrings[node.Attributes["name"].Value] = cs;
            }

            // Environment override used by the build server (FD-1720)
            string envCs = Environment.GetEnvironmentVariable("BRAEMER_LEGACY_CONNECTION");
            if (!string.IsNullOrEmpty(envCs))
                _connectionStrings["BraemerLegacyDB"] = envCs;
        }

        public static string Get(string key, string defaultValue = null)
        {
            string v = _appSettings[key];
            return string.IsNullOrEmpty(v) ? defaultValue : v;
        }

        public static int GetInt(string key, int defaultValue)
        {
            int i;
            return int.TryParse(_appSettings[key], out i) ? i : defaultValue;
        }

        public static bool GetBool(string key)
        {
            string v = _appSettings[key];
            return v != null && (v == "1" || v.ToLower() == "true" || v.ToLower() == "yes");
        }

        /// <summary>Resolves a path setting relative to the config file location (~/ supported).</summary>
        public static string GetPath(string key)
        {
            string v = Get(key);
            if (v == null) return null;
            if (v.StartsWith("~/")) v = v.Substring(2);
            return Path.GetFullPath(Path.Combine(BaseDirectory, v));
        }
    }
}
