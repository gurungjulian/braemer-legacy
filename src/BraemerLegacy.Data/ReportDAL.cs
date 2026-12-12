using System.Data;

namespace BraemerLegacy.Data
{
    public static class ReportDAL
    {
        public static DataRow DashboardStats(int userId)
        {
            DataTable dt = SqlHelper.ExecuteProcedure("usp_Dashboard_Stats", "@UserID", userId);
            return dt.Rows[0];
        }

        public static DataTable BrokerLeague(string year)
        {
            return SqlHelper.ExecuteProcedure("usp_Report_BrokerLeague", "@Year", year);
        }

        public static DataTable KycAttention(int warningDays)
        {
            return SqlHelper.ExecuteDataTable(@"SELECT c.CompanyID, c.CompanyName, c.CompanyType, c.KYCStatus, c.KYCExpiryDate, u.FullName AS AccountManager
                FROM tblCompany c LEFT JOIN tblUser u ON u.UserID = c.AccountManagerUserID
                WHERE c.IsActive = 1 AND (c.KYCStatus <> 'APPROVED' OR c.KYCExpiryDate < date('now', '+' || @D || ' days'))
                ORDER BY c.KYCExpiryDate", "@D", warningDays);
        }

        // Monthly fixture volume by segment - inline SQL because "it was only for one report".
        public static DataTable FixturesByMonth(string year)
        {
            return SqlHelper.ExecuteDataTable(@"SELECT strftime('%m', f.CPDate) AS Month, t.Segment, COUNT(*) AS Fixtures,
                    ROUND(SUM(COALESCE(f.GrossFreightUSD, 0)), 0) AS GrossFreight
                FROM tblFixture f JOIN tblVessel v ON v.VesselID = f.VesselID JOIN tblVesselType t ON t.VesselTypeID = v.VesselTypeID
                WHERE strftime('%Y', f.CPDate) = @Y AND f.StatusID IN (2, 4)
                GROUP BY strftime('%m', f.CPDate), t.Segment ORDER BY 1, 2", "@Y", year);
        }

        public static DataTable RecentAudit(int top)
        {
            return SqlHelper.ExecuteDataTable("SELECT * FROM tblAuditLog ORDER BY AuditID DESC LIMIT @T", "@T", top);
        }
    }
}
