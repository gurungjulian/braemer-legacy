-- Production T-SQL version (reference only - not executed locally)
CREATE PROCEDURE [dbo].[usp_Vessel_MatchEnquiry]
    @EnquiryID  INT,
    @WindowDays INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 25 v.VesselID, v.VesselName, v.IMONumber, v.DWT, v.YearBuilt, v.OpenDate, v.VesselStatus,
           t.TypeCode, p.PortName AS OpenPort, p.Region AS OpenRegion,
           o.CompanyName AS OwnerName, o.CompanyID AS OwnerCompanyID,
           CASE WHEN p.Region = lp.Region THEN 1 ELSE 0 END AS SameRegion,
           ABS(DATEDIFF(DAY, e.LaycanFrom, v.OpenDate)) AS DaysFromLaycan
      FROM dbo.tblEnquiry e
      JOIN dbo.tblVessel v       ON (v.VesselTypeID = e.VesselTypeID OR (e.VesselTypeID IS NULL AND v.DWT >= ISNULL(e.Quantity, 0) * 1.05))
      JOIN dbo.tblVesselType t   ON t.VesselTypeID = v.VesselTypeID
      LEFT JOIN dbo.tblPort p    ON p.PortID = v.OpenPortID
      LEFT JOIN dbo.tblPort lp   ON lp.PortID = e.LoadPortID
      LEFT JOIN dbo.tblCompany o ON o.CompanyID = v.OwnerCompanyID
     WHERE e.EnquiryID = @EnquiryID
       AND v.VesselStatus IN ('OPEN', 'UNKNOWN')
       AND v.OpenDate BETWEEN DATEADD(DAY, -@WindowDays, e.LaycanFrom) AND DATEADD(DAY, @WindowDays, e.LaycanTo)
       AND (o.KYCStatus = 'APPROVED' OR o.CompanyID IS NULL)
     ORDER BY SameRegion DESC, DaysFromLaycan, v.YearBuilt DESC;
END
GO
