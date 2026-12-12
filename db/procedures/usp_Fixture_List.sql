-- usp_Fixture_List
SELECT f.FixtureID, f.FixtureRef, f.CharterType, f.CPForm, f.CPDate, f.Cargo, f.Quantity, f.DurationDays,
       f.FreightRate, f.RateBasis, f.GrossFreightUSD, f.BrokeragePct, f.StatusID, f.LaycanFrom,
       v.VesselName, t.TypeCode, t.Segment, ow.CompanyName AS OwnerName, ch.CompanyName AS ChartererName,
       lp.PortName AS LoadPort, dp.PortName AS DischargePort, u.Initials AS BrokerInitials
  FROM tblFixture f
  JOIN tblVessel v      ON v.VesselID = f.VesselID
  JOIN tblVesselType t  ON t.VesselTypeID = v.VesselTypeID
  JOIN tblCompany ow    ON ow.CompanyID = f.OwnerCompanyID
  JOIN tblCompany ch    ON ch.CompanyID = f.ChartererCompanyID
  JOIN tblUser u        ON u.UserID = f.BrokerUserID
  LEFT JOIN tblPort lp  ON lp.PortID = f.LoadPortID
  LEFT JOIN tblPort dp  ON dp.PortID = f.DischargePortID
 WHERE (@Year IS NULL OR strftime('%Y', f.CPDate) = @Year)
   AND (@Segment IS NULL OR t.Segment = @Segment)
   AND (@StatusID IS NULL OR f.StatusID = @StatusID)
   AND (@CompanyID IS NULL OR f.OwnerCompanyID = @CompanyID OR f.ChartererCompanyID = @CompanyID)
   AND (@VesselID IS NULL OR f.VesselID = @VesselID)
 ORDER BY f.CPDate DESC;
