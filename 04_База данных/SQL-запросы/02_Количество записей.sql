USE MedComplianceAvaloniaDemo;
SELECT N'Организации' AS [Таблица], COUNT(*) AS [Записей] FROM dbo.Organizations
UNION ALL SELECT N'Сотрудники',COUNT(*) FROM dbo.Employees
UNION ALL SELECT N'Требования',COUNT(*) FROM dbo.Requirements
UNION ALL SELECT N'Документы',COUNT(*) FROM dbo.Documents
UNION ALL SELECT N'ВКК',COUNT(*) FROM dbo.QualityEvents
UNION ALL SELECT N'Связи',COUNT(*) FROM dbo.DocumentRequirements;
