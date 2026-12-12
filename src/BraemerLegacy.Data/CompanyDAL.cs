using System;
using System.Data;
using BraemerLegacy.Common;

namespace BraemerLegacy.Data
{
    public static class CompanyDAL
    {
        public static DataTable Search(string keyword, string companyType, string country, bool showInactive,
                                       string sort, int page, int pageSize, out int totalCount)
        {
            // Sort column comes straight from the query string. There is a "whitelist" below. Mostly.
            string sortSql = null;
            if (!string.IsNullOrEmpty(sort))
            {
                string col = sort.Replace(" desc", "").Replace(" DESC", "");
                if ("CompanyName,Country,KYCStatus,KYCExpiryDate,CreditRating,FixtureCount".Contains(col))
                    sortSql = (col == "FixtureCount" ? "" : "c.") + sort;
            }

            totalCount = Utils.ToInt(SqlHelper.ExecuteProcedureScalar("usp_Company_SearchCount",
                "@Keyword", keyword, "@CompanyType", companyType, "@Country", country, "@ShowInactive", showInactive ? 1 : 0));

            return SqlHelper.ExecuteProcedureWithSort("usp_Company_Search", sortSql,
                "@Keyword", keyword, "@CompanyType", companyType, "@Country", country, "@ShowInactive", showInactive ? 1 : 0,
                "@PageSize", pageSize, "@Offset", (page - 1) * pageSize);
        }

        public static DataRow GetByID(int id)
        {
            DataTable dt = SqlHelper.ExecuteProcedure("usp_Company_GetByID", "@CompanyID", id);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetDropdownList(string typeFilter = null)
        {
            return SqlHelper.ExecuteDataTable(
                "SELECT CompanyID, CompanyName, CompanyType, KYCStatus FROM tblCompany WHERE IsActive = 1 AND (@T IS NULL OR CompanyType LIKE '%' || @T || '%') ORDER BY CompanyName",
                "@T", typeFilter);
        }

        public static int Insert(string name, string shortName, string companyType, string country, string city, string address,
                                 string website, string creditRating, string kycStatus, DateTime? kycExpiry, int? accountManagerId,
                                 string notes, string createdBy)
        {
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblCompany (CompanyName, ShortName, CompanyType, Country, City, Address, Website,
                    CreditRating, KYCStatus, KYCExpiryDate, AccountManagerUserID, Notes, CreatedBy, CreatedDate)
                VALUES (@Name, @Short, @Type, @Country, @City, @Address, @Web, @Credit, @KYC, @KYCExp, @AM, @Notes, @By, @Now)",
                "@Name", name, "@Short", shortName, "@Type", companyType, "@Country", country, "@City", city, "@Address", address,
                "@Web", website, "@Credit", creditRating, "@KYC", kycStatus ?? "PENDING", "@KYCExp", kycExpiry, "@AM", accountManagerId,
                "@Notes", notes, "@By", createdBy, "@Now", DateTime.Now);
        }

        public static void Update(int id, string name, string shortName, string companyType, string country, string city, string address,
                                  string website, string creditRating, string kycStatus, DateTime? kycExpiry, int? accountManagerId,
                                  string notes, bool isActive, string modifiedBy)
        {
            SqlHelper.ExecuteNonQuery(@"UPDATE tblCompany SET CompanyName = @Name, ShortName = @Short, CompanyType = @Type, Country = @Country,
                    City = @City, Address = @Address, Website = @Web, CreditRating = @Credit, KYCStatus = @KYC, KYCExpiryDate = @KYCExp,
                    AccountManagerUserID = @AM, Notes = @Notes, IsActive = @Active, ModifiedBy = @By, ModifiedDate = @Now
                WHERE CompanyID = @ID",
                "@Name", name, "@Short", shortName, "@Type", companyType, "@Country", country, "@City", city, "@Address", address,
                "@Web", website, "@Credit", creditRating, "@KYC", kycStatus, "@KYCExp", kycExpiry, "@AM", accountManagerId,
                "@Notes", notes, "@Active", isActive ? 1 : 0, "@By", modifiedBy, "@Now", DateTime.Now, "@ID", id);
            SqlHelper.ExecuteNonQuery("INSERT INTO tblAuditLog (TableName, RecordID, Action, ChangedBy) VALUES ('tblCompany', @ID, 'UPDATE', @By)",
                "@ID", id, "@By", modifiedBy);
        }

        public static DataTable GetContacts(int companyId)
        {
            return SqlHelper.ExecuteProcedure("usp_Contact_ListByCompany", "@CompanyID", companyId);
        }

        public static int InsertContact(int companyId, string first, string last, string title, string email, string phone, string mobile, bool isPrimary)
        {
            if (isPrimary)
                SqlHelper.ExecuteNonQuery("UPDATE tblContact SET IsPrimary = 0 WHERE CompanyID = @C", "@C", companyId);
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblContact (CompanyID, FirstName, LastName, JobTitle, Email, Phone, Mobile, IsPrimary)
                VALUES (@C, @F, @L, @T, @E, @P, @M, @Pr)",
                "@C", companyId, "@F", first, "@L", last, "@T", title, "@E", email, "@P", phone, "@M", mobile, "@Pr", isPrimary ? 1 : 0);
        }

        public static void DeactivateContact(int contactId)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblContact SET IsActive = 0 WHERE ContactID = @ID", "@ID", contactId);
        }
    }
}
