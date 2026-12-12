-- usp_Contact_ListByCompany
SELECT * FROM tblContact WHERE CompanyID = @CompanyID AND IsActive = 1
 ORDER BY IsPrimary DESC, LastName;
