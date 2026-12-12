-- usp_Company_SearchCount  (keep in sync with usp_Company_Search)
SELECT COUNT(*) FROM tblCompany c
 WHERE (@Keyword IS NULL OR c.CompanyName LIKE '%' || @Keyword || '%' OR c.ShortName LIKE '%' || @Keyword || '%')
   AND (@CompanyType IS NULL OR c.CompanyType LIKE '%' || @CompanyType || '%')
   AND (@Country IS NULL OR c.Country = @Country)
   AND (@ShowInactive = 1 OR c.IsActive = 1);
