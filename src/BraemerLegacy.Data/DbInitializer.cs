using System;
using System.IO;
using BraemerLegacy.Common;
using Microsoft.Data.Sqlite;

namespace BraemerLegacy.Data
{
    /// <summary>
    /// Creates the local SQLite database from db/schema.sql + db/seed.sql on first run.
    /// (In production the DBA team ran the scripts by hand. There are no migrations.)
    /// </summary>
    public static class DbInitializer
    {
        public static void EnsureDatabase(bool forceRecreate = false)
        {
            SqliteConnectionStringBuilder csb = new SqliteConnectionStringBuilder(SqlHelper.ConnectionString);
            string dbFile = csb.DataSource;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbFile)));

            if (forceRecreate && File.Exists(dbFile))
            {
                SqliteConnection.ClearAllPools();
                File.Delete(dbFile);
            }
            if (File.Exists(dbFile) && new FileInfo(dbFile).Length > 0) return;

            string dbDir = ConfigurationManager.GetPath("DatabaseScriptsPath");
            Logger.Info("Creating database " + dbFile + " from " + dbDir);
            SqlHelper.ExecuteScript(File.ReadAllText(Path.Combine(dbDir, "schema.sql")));
            if (ConfigurationManager.GetBool("SeedDatabase"))
                SqlHelper.ExecuteScript(File.ReadAllText(Path.Combine(dbDir, "seed.sql")));
            Logger.Info("Database created");
        }
    }
}
