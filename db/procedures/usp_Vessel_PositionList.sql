-- usp_Vessel_PositionList   (the "position list" the desks live in)
SELECT v.VesselID, v.IMONumber, v.VesselName, v.DWT, v.YearBuilt, v.Flag, v.VesselStatus,
       v.OpenDate, v.LastPositionUpdate, v.Remarks,
       t.TypeCode, t.TypeName, t.Segment,
       p.PortName AS OpenPort, p.Region AS OpenRegion,
       o.CompanyName AS OwnerName, v.OwnerCompanyID
  FROM tblVessel v
  JOIN tblVesselType t ON t.VesselTypeID = v.VesselTypeID
  LEFT JOIN tblPort p    ON p.PortID = v.OpenPortID
  LEFT JOIN tblCompany o ON o.CompanyID = v.OwnerCompanyID
 WHERE (@Keyword IS NULL OR v.VesselName LIKE '%' || @Keyword || '%' OR v.IMONumber = @Keyword)
   AND (@Segment IS NULL OR t.Segment = @Segment)
   AND (@VesselTypeID IS NULL OR v.VesselTypeID = @VesselTypeID)
   AND (@Region IS NULL OR p.Region = @Region)
   AND (@OpenFrom IS NULL OR v.OpenDate >= @OpenFrom)
   AND (@OpenTo IS NULL OR v.OpenDate <= @OpenTo)
   AND (@OwnerCompanyID IS NULL OR v.OwnerCompanyID = @OwnerCompanyID)
 ORDER BY t.Segment, v.OpenDate, v.VesselName;
