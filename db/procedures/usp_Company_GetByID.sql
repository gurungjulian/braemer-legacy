-- usp_Company_GetByID
SELECT c.*, u.FullName AS AccountManager
  FROM tblCompany c LEFT JOIN tblUser u ON u.UserID = c.AccountManagerUserID
 WHERE c.CompanyID = @CompanyID;
