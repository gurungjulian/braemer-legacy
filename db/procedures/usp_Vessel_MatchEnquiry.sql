-- usp_Vessel_MatchEnquiry
-- Candidate tonnage for an enquiry: same vessel type (or DWT fits the cargo),
-- open within laycan -/+ @WindowDays, owner KYC approved. Ranked by open date
-- closeness and whether the vessel opens in the load port's region.
SELECT v.VesselID, v.VesselName, v.IMONumber, v.DWT, v.YearBuilt, v.OpenDate, v.VesselStatus,
       t.TypeCode, p.PortName AS OpenPort, p.Region AS OpenRegion,
       o.CompanyName AS OwnerName, o.CompanyID AS OwnerCompanyID,
       CASE WHEN p.Region = lp.Region THEN 1 ELSE 0 END AS SameRegion,
       ABS(CAST(julianday(v.OpenDate) - julianday(e.LaycanFrom) AS INTEGER)) AS DaysFromLaycan
  FROM tblEnquiry e
  JOIN tblVessel v       ON (v.VesselTypeID = e.VesselTypeID OR (e.VesselTypeID IS NULL AND v.DWT >= COALESCE(e.Quantity,0) * 1.05))
  JOIN tblVesselType t   ON t.VesselTypeID = v.VesselTypeID
  LEFT JOIN tblPort p    ON p.PortID = v.OpenPortID
  LEFT JOIN tblPort lp   ON lp.PortID = e.LoadPortID
  LEFT JOIN tblCompany o ON o.CompanyID = v.OwnerCompanyID
 WHERE e.EnquiryID = @EnquiryID
   AND v.VesselStatus IN ('OPEN', 'UNKNOWN')
   AND v.OpenDate BETWEEN date(e.LaycanFrom, '-' || @WindowDays || ' days') AND date(e.LaycanTo, '+' || @WindowDays || ' days')
   AND (o.KYCStatus = 'APPROVED' OR o.CompanyID IS NULL)
 ORDER BY SameRegion DESC, DaysFromLaycan, v.YearBuilt DESC
 LIMIT 25;
