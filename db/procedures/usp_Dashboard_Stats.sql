-- usp_Dashboard_Stats
SELECT
  (SELECT COUNT(*) FROM tblEnquiry WHERE StatusID IN (1,2))                              AS LiveEnquiries,
  (SELECT COUNT(*) FROM tblEnquiry WHERE StatusID IN (1,2) AND BrokerUserID = @UserID)   AS MyLiveEnquiries,
  (SELECT COUNT(*) FROM tblFixture WHERE StatusID = 1)                                   AS OnSubs,
  (SELECT COUNT(*) FROM tblFixture WHERE StatusID IN (2,4) AND strftime('%Y', CPDate) = strftime('%Y','now')) AS FixturesYTD,
  (SELECT COALESCE(SUM(Amount),0) FROM tblCommission WHERE InvoiceStatus IN ('RAISED','PAID','OVERDUE') AND strftime('%Y', InvoiceDate) = strftime('%Y','now')) AS CommissionYTD,
  (SELECT COALESCE(SUM(Amount),0) FROM tblCommission WHERE InvoiceStatus IN ('RAISED','OVERDUE')) AS CommissionOutstanding,
  (SELECT COUNT(*) FROM tblCompany WHERE IsActive = 1 AND (KYCStatus <> 'APPROVED' OR KYCExpiryDate < date('now','+30 days'))) AS KycAttention,
  (SELECT COUNT(*) FROM tblVessel WHERE VesselStatus = 'OPEN' AND OpenDate BETWEEN date('now') AND date('now','+14 days')) AS OpenNext14Days;
