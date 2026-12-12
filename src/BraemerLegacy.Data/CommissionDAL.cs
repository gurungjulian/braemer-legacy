using System;
using System.Data;

namespace BraemerLegacy.Data
{
    public static class CommissionDAL
    {
        public static DataTable List(bool outstandingOnly, int? fixtureId = null)
        {
            return SqlHelper.ExecuteProcedure("usp_Commission_List", "@OutstandingOnly", outstandingOnly ? 1 : 0, "@FixtureID", fixtureId);
        }

        public static void MarkPaid(int commissionId, DateTime paidDate, string user)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblCommission SET InvoiceStatus = 'PAID', PaidDate = @D WHERE CommissionID = @ID",
                "@D", paidDate.ToString("yyyy-MM-dd"), "@ID", commissionId);
            SqlHelper.ExecuteNonQuery("INSERT INTO tblAuditLog (TableName, RecordID, Action, NewValue, ChangedBy) VALUES ('tblCommission', @ID, 'PAID', @D, @U)",
                "@ID", commissionId, "@D", paidDate.ToString("yyyy-MM-dd"), "@U", user);
        }

        public static void WriteOff(int commissionId, string user)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblCommission SET InvoiceStatus = 'WRITTEN_OFF' WHERE CommissionID = @ID", "@ID", commissionId);
            SqlHelper.ExecuteNonQuery("INSERT INTO tblAuditLog (TableName, RecordID, Action, ChangedBy) VALUES ('tblCommission', @ID, 'WRITE_OFF', @U)",
                "@ID", commissionId, "@U", user);
        }

        public static DataTable GetSplits(int commissionId)
        {
            return SqlHelper.ExecuteDataTable(@"SELECT s.*, u.FullName, u.Initials FROM tblCommissionSplit s
                JOIN tblUser u ON u.UserID = s.UserID WHERE s.CommissionID = @ID", "@ID", commissionId);
        }

        /// <summary>Replace all splits. Caller is responsible for totals adding to 100 (they often don't).</summary>
        public static void SaveSplits(int commissionId, int[] userIds, decimal[] pcts)
        {
            SqlHelper.ExecuteNonQuery("DELETE FROM tblCommissionSplit WHERE CommissionID = @ID", "@ID", commissionId);
            for (int i = 0; i < userIds.Length; i++)
            {
                if (userIds[i] <= 0 || pcts[i] <= 0) continue;
                SqlHelper.ExecuteNonQuery("INSERT INTO tblCommissionSplit (CommissionID, UserID, SplitPct) VALUES (@C, @U, @P)",
                    "@C", commissionId, "@U", userIds[i], "@P", pcts[i]);
            }
        }

        /// <summary>Used by the nightly batch job.</summary>
        public static int MarkOverdue()
        {
            return SqlHelper.ExecuteNonQuery("UPDATE tblCommission SET InvoiceStatus = 'OVERDUE' WHERE InvoiceStatus = 'RAISED' AND DueDate < date('now')");
        }
    }
}
