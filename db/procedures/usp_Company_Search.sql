-- usp_Company_Search   NOTE: ORDER BY is string-replaced by CompanyDAL (/*SORT*/)
SELECT c.CompanyID, c.CompanyName, c.ShortName, c.CompanyType, c.Country, c.City, c.CreditRating,
       c.KYCStatus, c.KYCExpiryDate, c.IsActive, u.FullName AS AccountManager,
       (SELECT COUNT(*) FROM tblFixture f WHERE f.OwnerCompanyID = c.CompanyID OR f.ChartererCompanyID = c.CompanyID) AS FixtureCount
  FROM tblCompany c
  LEFT JOIN tblUser u ON u.UserID = c.AccountManagerUserID
 WHERE (@Keyword IS NULL OR c.CompanyName LIKE '%' || @Keyword || '%' OR c.ShortName LIKE '%' || @Keyword || '%')
   AND (@CompanyType IS NULL OR c.CompanyType LIKE '%' || @CompanyType || '%')
   AND (@Country IS NULL OR c.Country = @Country)
   AND (@ShowInactive = 1 OR c.IsActive = 1)
 ORDER BY /*SORT*/ c.CompanyName
 LIMIT @PageSize OFFSET @Offset;
