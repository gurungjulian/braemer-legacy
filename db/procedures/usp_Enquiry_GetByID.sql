-- usp_Enquiry_GetByID
SELECT e.*, c.CompanyName AS Charterer, c.KYCStatus AS ChartererKYC,
       ct.FirstName || ' ' || ct.LastName AS ContactName,
       t.TypeCode, t.TypeName, lp.PortName AS LoadPort, lp.Region AS LoadRegion, dp.PortName AS DischargePort,
       u.FullName AS BrokerName
  FROM tblEnquiry e
  JOIN tblCompany c      ON c.CompanyID = e.ChartererCompanyID
  JOIN tblUser u         ON u.UserID = e.BrokerUserID
  LEFT JOIN tblContact ct ON ct.ContactID = e.ContactID
  LEFT JOIN tblVesselType t ON t.VesselTypeID = e.VesselTypeID
  LEFT JOIN tblPort lp   ON lp.PortID = e.LoadPortID
  LEFT JOIN tblPort dp   ON dp.PortID = e.DischargePortID
 WHERE e.EnquiryID = @EnquiryID;
