using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using BraemerLegacy.Common;
using Microsoft.Data.Sqlite;

namespace BraemerLegacy.Data
{
    /// <summary>
    /// Classic static data-access helper (based on the old Microsoft Data Access
    /// Application Block "SqlHelper"). Everything goes through here.
    ///
    /// "Stored procedures" are .sql files under db/procedures (SQLite has no
    /// stored procs). In production SQL Server they were real procs with the
    /// same names, so the call sites look the same: ExecuteProcedure("usp_...").
    /// </summary>
    public static class SqlHelper
    {
        private static readonly Dictionary<string, string> _procCache = new Dictionary<string, string>();

        public static string ConnectionString
        {
            get
            {
                string cs;
                if (!ConfigurationManager.ConnectionStrings.TryGetValue("BraemerLegacyDB", out cs))
                    throw new ApplicationException("Connection string 'BraemerLegacyDB' missing from config");
                return cs;
            }
        }

        public static SqliteConnection GetConnection()
        {
            SqliteConnection conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using (SqliteCommand pragma = conn.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = ON;";
                pragma.ExecuteNonQuery();
            }
            return conn;
        }

        // ------------------------------------------------------------------
        // Parameters are passed as name/value pairs: ("@Name", value, "@Other", value2)
        // ------------------------------------------------------------------
        private static void AddParameters(SqliteCommand cmd, object[] parms)
        {
            if (parms == null) return;
            if (parms.Length % 2 != 0) throw new ArgumentException("Parameters must be name/value pairs");
            for (int i = 0; i < parms.Length; i += 2)
            {
                string name = (string)parms[i];
                object val = parms[i + 1];
                if (val == null) val = DBNull.Value;
                if (val is string && (string)val == "") val = DBNull.Value; // empty string = NULL, historically
                if (val is DateTime) val = ((DateTime)val).ToString("yyyy-MM-dd HH:mm:ss");
                cmd.Parameters.AddWithValue(name, val);
            }
        }

        private static void AddMissingProcParameters(SqliteCommand cmd, string sql)
        {
            // Mimic SQL Server optional params: any @Param in the proc text not supplied => NULL
            System.Text.RegularExpressions.MatchCollection mc = System.Text.RegularExpressions.Regex.Matches(sql, @"@\w+");
            foreach (System.Text.RegularExpressions.Match m in mc)
            {
                if (!cmd.Parameters.Contains(m.Value))
                    cmd.Parameters.AddWithValue(m.Value, DBNull.Value);
            }
        }

        public static DataTable ExecuteDataTable(string sql, params object[] parms)
        {
            DateTime start = DateTime.Now;
            using (SqliteConnection conn = GetConnection())
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                AddParameters(cmd, parms);
                AddMissingProcParameters(cmd, sql);
                DataTable dt = new DataTable();
                using (SqliteDataReader rdr = cmd.ExecuteReader())
                {
                    // DataTable.Load chokes on SQLite's loose typing, so build columns as object.
                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string colName = rdr.GetName(i);
                        if (dt.Columns.Contains(colName)) colName = colName + "_" + i;
                        dt.Columns.Add(colName, typeof(object));
                    }
                    while (rdr.Read())
                    {
                        object[] vals = new object[rdr.FieldCount];
                        rdr.GetValues(vals);
                        dt.Rows.Add(vals);
                    }
                }
                double ms = (DateTime.Now - start).TotalMilliseconds;
                if (ms > ConfigurationManager.GetInt("SlowQueryThresholdMs", 500))
                    Logger.Warn("Slow query (" + ms + "ms): " + sql.Substring(0, Math.Min(sql.Length, 200)));
                return dt;
            }
        }

        public static DataRow ExecuteDataRow(string sql, params object[] parms)
        {
            DataTable dt = ExecuteDataTable(sql, parms);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static int ExecuteNonQuery(string sql, params object[] parms)
        {
            using (SqliteConnection conn = GetConnection())
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                AddParameters(cmd, parms);
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params object[] parms)
        {
            using (SqliteConnection conn = GetConnection())
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                AddParameters(cmd, parms);
                AddMissingProcParameters(cmd, sql);
                return cmd.ExecuteScalar();
            }
        }

        /// <summary>INSERT and return the new identity (SCOPE_IDENTITY() equivalent).</summary>
        public static int ExecuteInsert(string sql, params object[] parms)
        {
            using (SqliteConnection conn = GetConnection())
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql + "; SELECT last_insert_rowid();";
                AddParameters(cmd, parms);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        // ------------------------------------------------------------------
        // "Stored procedures"
        // ------------------------------------------------------------------
        public static string GetProcedureText(string procName)
        {
            lock (_procCache)
            {
                string sql;
                if (_procCache.TryGetValue(procName, out sql)) return sql;
                string dir = ConfigurationManager.GetPath("ProceduresPath");
                string file = Path.Combine(dir, procName + ".sql");
                if (!File.Exists(file)) throw new ApplicationException("Stored procedure not found: " + procName + " (" + file + ")");
                sql = File.ReadAllText(file);
                _procCache[procName] = sql;
                return sql;
            }
        }

        public static DataTable ExecuteProcedure(string procName, params object[] parms)
        {
            return ExecuteDataTable(GetProcedureText(procName), parms);
        }

        /// <summary>Overload that lets the DAL inject an ORDER BY fragment (replaces /*SORT*/).</summary>
        public static DataTable ExecuteProcedureWithSort(string procName, string sortFragment, params object[] parms)
        {
            string sql = GetProcedureText(procName);
            if (!string.IsNullOrEmpty(sortFragment))
                sql = sql.Replace("/*SORT*/", sortFragment + ",");
            return ExecuteDataTable(sql, parms);
        }

        public static object ExecuteProcedureScalar(string procName, params object[] parms)
        {
            return ExecuteScalar(GetProcedureText(procName), parms);
        }

        public static void ExecuteScript(string sqlScript)
        {
            using (SqliteConnection conn = GetConnection())
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sqlScript;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
