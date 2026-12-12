-- usp_Report_BrokerLeague
-- Commission credited per broker for a year, converted to USD at the latest FX rate.
SELECT u.UserID, u.FullName, u.Desk, o.OfficeCode,
       COUNT(DISTINCT cm.FixtureID) AS Fixtures,
       ROUND(SUM(cm.Amount * s.SplitPct / 100.0 *
             COALESCE((SELECT fx.RateToUSD FROM tblFxRate fx WHERE fx.Currency = cm.Currency ORDER BY fx.AsOfDate DESC LIMIT 1), 1)), 2) AS CommissionUSD,
       ROUND(SUM(CASE WHEN cm.InvoiceStatus = 'PAID' THEN cm.Amount * s.SplitPct / 100.0 ELSE 0 END), 2) AS CollectedUSD
  FROM tblCommissionSplit s
  JOIN tblCommission cm ON cm.CommissionID = s.CommissionID
  JOIN tblUser u        ON u.UserID = s.UserID
  LEFT JOIN tblOffice o ON o.OfficeID = u.OfficeID
 WHERE strftime('%Y', cm.InvoiceDate) = @Year
   AND cm.InvoiceStatus NOT IN ('CANCELLED','WRITTEN_OFF')
 GROUP BY u.UserID, u.FullName, u.Desk, o.OfficeCode
 ORDER BY CommissionUSD DESC;
