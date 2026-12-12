-- usp_Commission_List   (@OutstandingOnly = 1 for RAISED/OVERDUE)
SELECT cm.CommissionID, cm.InvoiceNo, cm.Currency, cm.Amount, cm.InvoiceDate, cm.DueDate, cm.PaidDate, cm.InvoiceStatus,
       CAST(julianday('now') - julianday(cm.DueDate) AS INTEGER) AS DaysOverdue,
       f.FixtureID, f.FixtureRef, v.VesselName, c.CompanyName AS PayerName,
       (SELECT GROUP_CONCAT(u.Initials || ' ' || CAST(s.SplitPct AS INTEGER) || '%', ', ')
          FROM tblCommissionSplit s JOIN tblUser u ON u.UserID = s.UserID WHERE s.CommissionID = cm.CommissionID) AS Splits
  FROM tblCommission cm
  JOIN tblFixture f  ON f.FixtureID = cm.FixtureID
  JOIN tblVessel v   ON v.VesselID = f.VesselID
  JOIN tblCompany c  ON c.CompanyID = cm.PayerCompanyID
 WHERE (@OutstandingOnly = 0 OR cm.InvoiceStatus IN ('RAISED','OVERDUE'))
   AND (@FixtureID IS NULL OR cm.FixtureID = @FixtureID)
 ORDER BY cm.InvoiceDate DESC;
