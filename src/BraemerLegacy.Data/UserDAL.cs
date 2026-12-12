using System;
using System.Data;
using BraemerLegacy.Common;

namespace BraemerLegacy.Data
{
    public static class UserDAL
    {
        public static DataRow Authenticate(string userName, string password)
        {
            DataRow row = SqlHelper.ExecuteDataRow(
                "SELECT * FROM tblUser WHERE UserName = @UserName AND PasswordHash = @Hash AND IsActive = 1",
                "@UserName", userName, "@Hash", Utils.HashPassword(password));
            if (row != null)
                SqlHelper.ExecuteNonQuery("UPDATE tblUser SET LastLoginDate = @Now WHERE UserID = @ID",
                    "@Now", DateTime.Now, "@ID", row["UserID"]);
            return row;
        }

        public static DataTable GetAll()
        {
            return SqlHelper.ExecuteDataTable(@"SELECT u.*, o.OfficeCode FROM tblUser u
                LEFT JOIN tblOffice o ON o.OfficeID = u.OfficeID ORDER BY u.IsActive DESC, u.FullName");
        }

        public static DataTable GetBrokers()
        {
            return SqlHelper.ExecuteDataTable("SELECT UserID, FullName, Initials, Desk FROM tblUser WHERE IsActive = 1 AND Roles LIKE '%Broker%' ORDER BY FullName");
        }

        public static void SetActive(int userId, bool active)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblUser SET IsActive = @A WHERE UserID = @ID", "@A", active ? 1 : 0, "@ID", userId);
        }

        public static void ResetPassword(int userId, string newPassword)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblUser SET PasswordHash = @H WHERE UserID = @ID", "@H", Utils.HashPassword(newPassword), "@ID", userId);
        }
    }
}
