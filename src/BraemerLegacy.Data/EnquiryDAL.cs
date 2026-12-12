using System;
using System.Data;
using BraemerLegacy.Common;

namespace BraemerLegacy.Data
{
    public static class EnquiryDAL
    {
        public static DataTable List(int? statusId, bool liveOnly, int? brokerUserId, string desk, int? chartererId = null)
        {
            return SqlHelper.ExecuteProcedure("usp_Enquiry_List",
                "@StatusID", statusId, "@LiveOnly", liveOnly ? 1 : 0, "@BrokerUserID", brokerUserId, "@Desk", desk,
                "@ChartererCompanyID", chartererId);
        }

        public static DataRow GetByID(int id)
        {
            DataTable dt = SqlHelper.ExecuteProcedure("usp_Enquiry_GetByID", "@EnquiryID", id);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetOffers(int enquiryId)
        {
            return SqlHelper.ExecuteProcedure("usp_Offer_ListByEnquiry", "@EnquiryID", enquiryId);
        }

        public static DataTable MatchVessels(int enquiryId, int windowDays)
        {
            return SqlHelper.ExecuteProcedure("usp_Vessel_MatchEnquiry", "@EnquiryID", enquiryId, "@WindowDays", windowDays);
        }

        public static string NextReference(string prefix)
        {
            int next = Utils.ToInt(SqlHelper.ExecuteProcedureScalar("usp_NextReference", "@Prefix", prefix), 1);
            return prefix + "-" + DateTime.Now.Year + "-" + next.ToString("0000");
        }

        public static int Insert(int chartererId, int? contactId, string charterType, int? vesselTypeId, string cargo, int? quantity,
                                 int? tolerance, int? durationDays, int? loadPortId, int? dischargePortId, DateTime? laycanFrom,
                                 DateTime? laycanTo, decimal? targetRate, string rateBasis, int brokerUserId, string desk,
                                 string remarks, string createdBy)
        {
            string reference = NextReference("ENQ");
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblEnquiry (EnquiryRef, ChartererCompanyID, ContactID, CharterType, VesselTypeID, Cargo,
                    Quantity, QuantityTolerancePct, DurationDays, LoadPortID, DischargePortID, LaycanFrom, LaycanTo, TargetRate, RateBasis,
                    StatusID, BrokerUserID, Desk, Remarks, CreatedBy, CreatedDate)
                VALUES (@Ref, @Ch, @Ct, @Type, @VT, @Cargo, @Qty, @Tol, @Days, @LP, @DP, @LF, @LT, @Rate, @Basis, 1, @Br, @Desk, @Rem, @By, @Now)",
                "@Ref", reference, "@Ch", chartererId, "@Ct", contactId, "@Type", charterType, "@VT", vesselTypeId, "@Cargo", cargo,
                "@Qty", quantity, "@Tol", tolerance, "@Days", durationDays, "@LP", loadPortId, "@DP", dischargePortId,
                "@LF", laycanFrom.HasValue ? laycanFrom.Value.ToString("yyyy-MM-dd") : null,
                "@LT", laycanTo.HasValue ? laycanTo.Value.ToString("yyyy-MM-dd") : null,
                "@Rate", targetRate, "@Basis", rateBasis, "@Br", brokerUserId, "@Desk", desk, "@Rem", remarks, "@By", createdBy, "@Now", DateTime.Now);
        }

        public static void SetStatus(int enquiryId, int statusId, string user)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblEnquiry SET StatusID = @S, ModifiedBy = @U, ModifiedDate = @Now WHERE EnquiryID = @ID",
                "@S", statusId, "@U", user, "@Now", DateTime.Now, "@ID", enquiryId);
        }

        public static int InsertOffer(int enquiryId, int vesselId, int ownerId, string offerType, decimal rate, string basis,
                                      decimal? demurrage, decimal addressComm, decimal brokerage, DateTime? expiry, string remarks, string user)
        {
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblOffer (EnquiryID, VesselID, OwnerCompanyID, OfferType, FreightRate, RateBasis, DemurrageRate,
                    AddressCommPct, BrokeragePct, OfferStatus, OfferedDate, ExpiryDate, Remarks, CreatedBy)
                VALUES (@E, @V, @O, @T, @R, @B, @Dem, @A, @Br, 'LIVE', @Now, @Exp, @Rem, @U)",
                "@E", enquiryId, "@V", vesselId, "@O", ownerId, "@T", offerType, "@R", rate, "@B", basis, "@Dem", demurrage,
                "@A", addressComm, "@Br", brokerage, "@Now", DateTime.Now, "@Exp", expiry, "@Rem", remarks, "@U", user);
        }

        public static DataRow GetOffer(int offerId)
        {
            return SqlHelper.ExecuteDataRow("SELECT * FROM tblOffer WHERE OfferID = @ID", "@ID", offerId);
        }

        public static void SetOfferStatus(int offerId, string status)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblOffer SET OfferStatus = @S WHERE OfferID = @ID", "@S", status, "@ID", offerId);
        }

        public static void DeclineOtherOffers(int enquiryId, int acceptedOfferId)
        {
            SqlHelper.ExecuteNonQuery("UPDATE tblOffer SET OfferStatus = 'DECLINED' WHERE EnquiryID = @E AND OfferID <> @O AND OfferStatus = 'LIVE'",
                "@E", enquiryId, "@O", acceptedOfferId);
        }
    }
}
