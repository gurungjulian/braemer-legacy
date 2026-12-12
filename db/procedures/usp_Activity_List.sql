-- usp_Activity_List
SELECT a.ActivityID, a.ActivityType, a.Subject, a.Notes, a.ActivityDate,
       a.CompanyID, c.CompanyName, a.EnquiryID, e.EnquiryRef, a.FixtureID, f.FixtureRef,
       ct.FirstName || ' ' || ct.LastName AS ContactName, u.Initials AS UserInitials, u.FullName AS UserName
  FROM tblActivity a
  JOIN tblUser u         ON u.UserID = a.UserID
  LEFT JOIN tblCompany c ON c.CompanyID = a.CompanyID
  LEFT JOIN tblContact ct ON ct.ContactID = a.ContactID
  LEFT JOIN tblEnquiry e ON e.EnquiryID = a.EnquiryID
  LEFT JOIN tblFixture f ON f.FixtureID = a.FixtureID
 WHERE (@CompanyID IS NULL OR a.CompanyID = @CompanyID)
   AND (@EnquiryID IS NULL OR a.EnquiryID = @EnquiryID)
   AND (@FixtureID IS NULL OR a.FixtureID = @FixtureID)
   AND (@ActivityType IS NULL OR a.ActivityType = @ActivityType)
 ORDER BY a.ActivityDate DESC
 LIMIT @Top;
