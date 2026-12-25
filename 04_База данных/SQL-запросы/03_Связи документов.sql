USE MedComplianceAvaloniaDemo;
SELECT d.Title AS [Документ],d.Category,d.ExpirationDate,r.Title AS [Требование],r.Status
FROM dbo.Documents d LEFT JOIN dbo.DocumentRequirements dr ON d.Id=dr.DocumentId
LEFT JOIN dbo.Requirements r ON dr.RequirementId=r.Id ORDER BY d.Id;
