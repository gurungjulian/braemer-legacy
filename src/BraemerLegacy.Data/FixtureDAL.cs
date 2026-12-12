using System;
using System.Data;

namespace BraemerLegacy.Data
{
    public static class FixtureDAL
    {
        public static DataTable List(string year, string segment, int? statusId, int? companyId = null, int? vesselId = null)
        {
            return SqlHelper.ExecuteProcedure("usp_Fixture_List",
                "@Year", year, "@Segment", segment, "@StatusID", statusId, "@CompanyID", companyId, "@VesselID", vesselId);
        }

        public static DataRow GetByID(int id)
        {
            DataTable dt = SqlHelper.ExecuteProcedure("usp_Fixture_GetByID", "@FixtureID", id);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static int Insert(string fixtureRef, int? enquiryId, int? offerId, int vesselId, int ownerId, int chartererId,
                                 string charterType, string cpForm, DateTime cpDate, string cargo, int? quantity, int? durationDays,
                                 int? loadPortId, int? dischargePortId, object laycanFrom, object laycanTo, decimal rate, string basis,
                                 decimal grossFreight, decimal addressComm, decimal brokerage, DateTime subsDue, int brokerUserId, string user)
        {
            // NB: trg_tblFixture_OnInsert moves the enquiry to On Subs and the vessel to ON_SUBS.
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblFixture (FixtureRef, EnquiryID, OfferID, VesselID, OwnerCompanyID, ChartererCompanyID,
                    CharterType, CPForm, CPDate, Cargo, Quantity, DurationDays, LoadPortID, DischargePortID, LaycanFrom, LaycanTo,
                    FreightRate, RateBasis, GrossFreightUSD, AddressCommPct, BrokeragePct, StatusID, SubsDueDate, BrokerUserID,
                    CreatedBy, CreatedDate)
                VALUES (@Ref, @E, @O, @V, @Own, @Ch, @CT, @CP, @CPD, @Cargo, @Qty, @Days, @LP, @DP, @LF, @LT,
                    @Rate, @Basis, @Gross, @Addr, @Brk, 1, @Subs, @Br, @U, @Now)",
                "@Ref", fixtureRef, "@E", enquiryId, "@O", offerId, "@V", vesselId, "@Own", ownerId, "@Ch", chartererId,
                "@CT", charterType, "@CP", cpForm, "@CPD", cpDate.ToString("yyyy-MM-dd"), "@Cargo", cargo, "@Qty", quantity,
                "@Days", durationDays, "@LP", loadPortId, "@DP", dischargePortId, "@LF", laycanFrom, "@LT", laycanTo,
                "@Rate", rate, "@Basis", basis, "@Gross", grossFreight, "@Addr", addressComm, "@Brk", brokerage,
                "@Subs", subsDue, "@Br", brokerUserId, "@U", user, "@Now", DateTime.Now);
        }

        /// <summary>Status change. Triggers do the heavy lifting (commission, vessel, enquiry).</summary>
        public static void SetStatus(int fixtureId, int statusId, string user)
        {
            SqlHelper.ExecuteNonQuery(@"UPDATE tblFixture SET StatusID = @S, ModifiedBy = @U, ModifiedDate = @Now,
                    SubsLiftedDate = CASE WHEN @S = 2 THEN @Now ELSE SubsLiftedDate END
                WHERE FixtureID = @ID",
                "@S", statusId, "@U", user, "@Now", DateTime.Now, "@ID", fixtureId);
        }

        public static void UpdateRemarks(int fixtureId, string remarks, string user)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblFixture SET Remarks = @R, ModifiedBy = @U, ModifiedDate = @Now WHERE FixtureID = @ID",
                "@R", remarks, "@U", user, "@Now", DateTime.Now, "@ID", fixtureId);
        }

        public static DataTable GetAudit(int fixtureId)
        {
            return SqlHelper.ExecuteDataTable("SELECT * FROM tblAuditLog WHERE TableName = 'tblFixture' AND RecordID = @ID ORDER BY ChangedDate DESC", "@ID", fixtureId);
        }
    }
}
