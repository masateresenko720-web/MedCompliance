USE MedComplianceAvaloniaDemo;
WITH T AS (SELECT COUNT(*) AS Total, COUNT(CASE WHEN Status=N'Выполнено' THEN 1 END) AS Done FROM dbo.Requirements WHERE IsApplicable=1)
SELECT Total, Done, Total-Done AS Remaining, CAST(ROUND(100.0*Done/NULLIF(Total,0),0) AS int) AS [Готовность, %] FROM T;
