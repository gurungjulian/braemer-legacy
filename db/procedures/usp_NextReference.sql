-- usp_NextReference  (@Prefix = 'ENQ' or 'FX')
-- Known race condition under concurrent saves (FD-1402). Won't fix.
SELECT COALESCE(MAX(CAST(SUBSTR(Ref, LENGTH(@Prefix) + 7) AS INTEGER)), 0) + 1
  FROM (SELECT EnquiryRef AS Ref FROM tblEnquiry WHERE @Prefix = 'ENQ'
        UNION ALL
        SELECT FixtureRef FROM tblFixture WHERE @Prefix = 'FX')
 WHERE Ref LIKE @Prefix || '-' || strftime('%Y','now') || '-%';
