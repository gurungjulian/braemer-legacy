-- usp_Enquiry_List
SELECT e.EnquiryID, e.EnquiryRef, e.CharterType, e.Cargo, e.Quantity, e.DurationDays, e.LaycanFrom, e.LaycanTo,
       e.StatusID, e.Desk, e.TargetRate, e.RateBasis, e.CreatedDate,
       c.CompanyName AS Charterer, t.TypeCode, lp.PortName AS LoadPort, dp.PortName AS DischargePort,
       u.Initials AS BrokerInitials, u.FullName AS BrokerName,
       (SELECT COUNT(*) FROM tblOffer o WHERE o.EnquiryID = e.EnquiryID) AS OfferCount
  FROM tblEnquiry e
  JOIN tblCompany c      ON c.CompanyID = e.ChartererCompanyID
  JOIN tblUser u         ON u.UserID = e.BrokerUserID
  LEFT JOIN tblVesselType t ON t.VesselTypeID = e.VesselTypeID
  LEFT JOIN tblPort lp   ON lp.PortID = e.LoadPortID
  LEFT JOIN tblPort dp   ON dp.PortID = e.DischargePortID
 WHERE (@StatusID IS NULL OR e.StatusID = @StatusID)
   AND (@LiveOnly = 0 OR e.StatusID IN (1,2,3))
   AND (@BrokerUserID IS NULL OR e.BrokerUserID = @BrokerUserID)
   AND (@Desk IS NULL OR e.Desk = @Desk)
   AND (@ChartererCompanyID IS NULL OR e.ChartererCompanyID = @ChartererCompanyID)
 ORDER BY e.LaycanFrom DESC
 LIMIT 500;
