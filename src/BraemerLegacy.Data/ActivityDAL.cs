using System;
using System.Data;

namespace BraemerLegacy.Data
{
    public static class ActivityDAL
    {
        public static DataTable List(int? companyId, int? enquiryId, int? fixtureId, string activityType, int top)
        {
            return SqlHelper.ExecuteProcedure("usp_Activity_List",
                "@CompanyID", companyId, "@EnquiryID", enquiryId, "@FixtureID", fixtureId, "@ActivityType", activityType, "@Top", top);
        }

        public static int Insert(string type, int? companyId, int? contactId, int? enquiryId, int? fixtureId,
                                 string subject, string notes, int userId)
        {
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblActivity (ActivityType, CompanyID, ContactID, EnquiryID, FixtureID, Subject, Notes, UserID, ActivityDate)
                VALUES (@T, @C, @Ct, @E, @F, @S, @N, @U, @Now)",
                "@T", type, "@C", companyId, "@Ct", contactId, "@E", enquiryId, "@F", fixtureId, "@S", subject, "@N", notes, "@U", userId, "@Now", DateTime.Now);
        }
    }
}
