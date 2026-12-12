-- usp_Vessel_GetByID
SELECT v.*, t.TypeCode, t.TypeName, t.Segment, p.PortName AS OpenPort, p.Region AS OpenRegion,
       o.CompanyName AS OwnerName
  FROM tblVessel v
  JOIN tblVesselType t ON t.VesselTypeID = v.VesselTypeID
  LEFT JOIN tblPort p    ON p.PortID = v.OpenPortID
  LEFT JOIN tblCompany o ON o.CompanyID = v.OwnerCompanyID
 WHERE v.VesselID = @VesselID;
