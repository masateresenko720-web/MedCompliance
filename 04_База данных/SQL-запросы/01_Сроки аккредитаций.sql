SELECT
    Id AS [Идентификатор],

    FullName AS [ФИО],

    Position AS [Должность],

    Specialty AS [Специальность],

    AccreditationNumber AS [Номер аккредитации],

    AccreditationEndDate AS [Срок действия],

    DATEDIFF(
        DAY,
        CAST(GETDATE() AS DATE),
        AccreditationEndDate
    ) AS [Осталось дней]

FROM dbo.Employees

ORDER BY Id;