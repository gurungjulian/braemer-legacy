SQL Server (production) scripts
===============================

Production BraemerLegacy ran on SQL Server 2012 (SQLPROD01\BRAEMER). The DBA team
owned the real DDL and stored procedures; only a sample is kept here for reference.

Local development uses the SQLite port in ../schema.sql and ../procedures/*.sql.
The SQLite "procedures" keep the same names and parameters as the T-SQL ones so
the C# call sites are identical: SqlHelper.ExecuteProcedure("usp_...", "@Param", value).

Differences to remember when migrating:
  * IDENTITY(1,1)  -> INTEGER PRIMARY KEY AUTOINCREMENT
  * GETDATE()      -> CURRENT_TIMESTAMP / date('now')
  * DATEADD/DATEDIFF -> date(x, '+N days') / julianday()
  * TOP n          -> LIMIT n
  * Triggers use inserted/deleted pseudo-tables in T-SQL, NEW/OLD in SQLite.
