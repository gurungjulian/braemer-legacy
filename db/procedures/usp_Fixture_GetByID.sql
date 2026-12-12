-- usp_Fixture_GetByID
SELECT f.*, v.VesselName, v.IMONumber, v.DWT, t.TypeCode, ow.CompanyName AS OwnerName, ch.CompanyName AS ChartererName,
       lp.PortName AS LoadPort, dp.PortName AS DischargePort, u.FullName AS BrokerName, e.EnquiryRef
  FROM tblFixture f
  JOIN tblVessel v      ON v.VesselID = f.VesselID
  JOIN tblVesselType t  ON t.VesselTypeID = v.VesselTypeID
  JOIN tblCompany ow    ON ow.CompanyID = f.OwnerCompanyID
  JOIN tblCompany ch    ON ch.CompanyID = f.ChartererCompanyID
  JOIN tblUser u        ON u.UserID = f.BrokerUserID
  LEFT JOIN tblEnquiry e ON e.EnquiryID = f.EnquiryID
  LEFT JOIN tblPort lp  ON lp.PortID = f.LoadPortID
  LEFT JOIN tblPort dp  ON dp.PortID = f.DischargePortID
 WHERE f.FixtureID = @FixtureID;
