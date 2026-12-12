-- usp_Offer_ListByEnquiry
SELECT o.*, v.VesselName, v.DWT, v.YearBuilt, c.CompanyName AS OwnerName
  FROM tblOffer o
  JOIN tblVessel v  ON v.VesselID = o.VesselID
  JOIN tblCompany c ON c.CompanyID = o.OwnerCompanyID
 WHERE o.EnquiryID = @EnquiryID
 ORDER BY o.OfferedDate DESC;
