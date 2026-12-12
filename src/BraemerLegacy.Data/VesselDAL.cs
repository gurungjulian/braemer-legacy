using System;
using System.Data;

namespace BraemerLegacy.Data
{
    public static class VesselDAL
    {
        public static DataTable PositionList(string keyword, string segment, int? vesselTypeId, string region,
                                             DateTime? openFrom, DateTime? openTo, int? ownerCompanyId = null)
        {
            return SqlHelper.ExecuteProcedure("usp_Vessel_PositionList",
                "@Keyword", keyword, "@Segment", segment, "@VesselTypeID", vesselTypeId, "@Region", region,
                "@OpenFrom", openFrom.HasValue ? openFrom.Value.ToString("yyyy-MM-dd") : null,
                "@OpenTo", openTo.HasValue ? openTo.Value.ToString("yyyy-MM-dd") : null,
                "@OwnerCompanyID", ownerCompanyId);
        }

        public static DataRow GetByID(int id)
        {
            DataTable dt = SqlHelper.ExecuteProcedure("usp_Vessel_GetByID", "@VesselID", id);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetDropdownList(int? vesselTypeId = null)
        {
            return SqlHelper.ExecuteDataTable(@"SELECT v.VesselID, v.VesselName, v.DWT, v.OwnerCompanyID, t.TypeCode
                FROM tblVessel v JOIN tblVesselType t ON t.VesselTypeID = v.VesselTypeID
                WHERE (@T IS NULL OR v.VesselTypeID = @T) ORDER BY v.VesselName", "@T", vesselTypeId);
        }

        public static void UpdatePosition(int vesselId, int? openPortId, DateTime? openDate, string status, string remarks, string user)
        {
            SqlHelper.ExecuteNonQuery(@"UPDATE tblVessel SET OpenPortID = @P, OpenDate = @D, VesselStatus = @S, Remarks = @R,
                    LastPositionUpdate = @Now WHERE VesselID = @ID",
                "@P", openPortId, "@D", openDate.HasValue ? openDate.Value.ToString("yyyy-MM-dd") : null, "@S", status,
                "@R", remarks, "@Now", DateTime.Now, "@ID", vesselId);
            SqlHelper.ExecuteNonQuery("INSERT INTO tblAuditLog (TableName, RecordID, Action, NewValue, ChangedBy) VALUES ('tblVessel', @ID, 'POSITION', @V, @U)",
                "@ID", vesselId, "@V", status + " " + (openDate.HasValue ? openDate.Value.ToString("yyyy-MM-dd") : ""), "@U", user);
        }

        public static int Insert(string imo, string name, int vesselTypeId, int dwt, int? yearBuilt, string flag, int? ownerId)
        {
            return SqlHelper.ExecuteInsert(@"INSERT INTO tblVessel (IMONumber, VesselName, VesselTypeID, DWT, YearBuilt, Flag, OwnerCompanyID, VesselStatus)
                VALUES (@IMO, @N, @T, @DWT, @Y, @F, @O, 'UNKNOWN')",
                "@IMO", imo, "@N", name, "@T", vesselTypeId, "@DWT", dwt, "@Y", yearBuilt, "@F", flag, "@O", ownerId);
        }

        public static bool ImoExists(string imo)
        {
            return Convert.ToInt32(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM tblVessel WHERE IMONumber = @I", "@I", imo)) > 0;
        }
    }
}
