using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace MedCompliance;

// Модель медицинской организации
public class Organization
{
    public int Id { get; set; }

    public string Name { get; set; } =
        "ООО «Здоровье»";

    public string Oid { get; set; } =
        "DEMO-001";

    public string Address { get; set; } = "";

    public string Inn { get; set; } = "";

    public string Phone { get; set; } = "";

    public bool IsConfigured { get; set; } = true;
}


// Модель сотрудника
public class Employee
{
    public int Id { get; set; }

    public int OrganizationId { get; set; }

    public string FullName { get; set; } = "";

    public string Position { get; set; } = "";

    public string Specialty { get; set; } = "";

    public string AccreditationNumber { get; set; } = "";

    public DateTime? IssueDate { get; set; }

    public DateTime? AccreditationEndDate { get; set; }

    public DateTime? CertificateEndDate { get; set; }

    // Расчёт количества дней до окончания аккредитации
    public int? DaysLeft
    {
        get
        {
            if (AccreditationEndDate == null)
            {
                return null;
            }

            return (AccreditationEndDate.Value.Date
                - DateTime.Today).Days;
        }
    }
}


// Модель нормативного требования
public class Requirement
{
    public int Id { get; set; }

    public int OrganizationId { get; set; }

    public int? EmployeeId { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public string LegalBasis { get; set; } =
        "Учебный пример";

    public string Category { get; set; } = "";

    public string Authority { get; set; } = "";

    public string Status { get; set; } =
        "Не выполнено";

    public string RiskLevel { get; set; } =
        "Средний";

    public bool IsApplicable { get; set; } = true;

    public DateTime? Deadline { get; set; }

    public List<Document> Documents { get; set; }
        = new();
}


// Модель документа
public class Document
{
    public int Id { get; set; }

    public int OrganizationId { get; set; }

    public string Title { get; set; } = "";

    public string Category { get; set; } = "";

    public string StoredFileName { get; set; } = "";

    public DateTime CreatedAt { get; set; }
        = DateTime.Today;

    public DateTime? ExpirationDate { get; set; }

    public bool IsApproved { get; set; }
}


// Модель мероприятия внутреннего контроля качества
public class QualityEvent
{
    public int Id { get; set; }

    public int OrganizationId { get; set; }

    public Organization? Organization { get; set; }

    public string Title { get; set; } = "";

    public DateTime PlannedDate { get; set; }
}

// Контекст базы данных
public class ClinicDb : DbContext
{
    // Таблица организаций
    public DbSet<Organization> Organizations
        => Set<Organization>();

    // Таблица сотрудников
    public DbSet<Employee> Employees
        => Set<Employee>();

    // Таблица нормативных требований
    public DbSet<Requirement> Requirements
        => Set<Requirement>();

    // Таблица документов
    public DbSet<Document> Documents
        => Set<Document>();

    // Таблица мероприятий ВКК
    public DbSet<QualityEvent> QualityEvents
        => Set<QualityEvent>();

    // Подключение к SQL Server
    protected override void OnConfiguring(
        DbContextOptionsBuilder options)
    {
        options.UseSqlServer(
            @"Server=(localdb)\MSSQLLocalDB;Database=MedComplianceAvaloniaDemo;Integrated Security=true;TrustServerCertificate=true");
    }

    // Настройка связей между таблицами
    protected override void OnModelCreating(
        ModelBuilder builder)
    {
        builder.Entity<Employee>()
            .HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId);

        builder.Entity<Document>()
            .HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId);

        builder.Entity<Requirement>()
            .HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId);

        builder.Entity<Requirement>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<Requirement>()
            .HasMany(x => x.Documents)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "DocumentRequirements",

                j => j.HasOne<Document>()
                    .WithMany()
                    .HasForeignKey("DocumentId")
                    .OnDelete(DeleteBehavior.NoAction),

                j => j.HasOne<Requirement>()
                    .WithMany()
                    .HasForeignKey("RequirementId")
            );
    }

    // Перечень надзорных органов
    public static readonly string[] Agencies =
    {
    "Роспотребнадзор",
    "Роскомнадзор",
    "Росздравнадзор"
};


    // Первоначальное создание и заполнение базы данных
    public void Prepare()
    {
        // Создание базы данных и таблиц
        Database.EnsureCreated();

        // Проверка наличия организации
        if (Organizations.Any())
        {
            return;
        }

        using var transaction = Database.BeginTransaction();

        // Создание медицинской организации
        var organization = new Organization
        {
            Name = "ООО «Здоровье»",
            Oid = "DEMO-001",
            Address = "г. Примерск, ул. Учебная, д. 10",
            Inn = "0000000000",
            Phone = "0000000000",
            IsConfigured = true
        };

        Organizations.Add(organization);

        SaveChanges();


        // Создание первого сотрудника
        var doctor = new Employee
        {
            OrganizationId = organization.Id,

            FullName = "Иванов Иван Алексеевич",

            Position = "Хирург",

            Specialty = "Хирургия",

            AccreditationNumber = "DEMO-001",

            IssueDate = DateTime.Today.AddYears(-2),

            AccreditationEndDate =
                DateTime.Today.AddDays(485)
        };

        Employees.Add(doctor);


        // Создание второго сотрудника
        var therapist = new Employee
        {
            OrganizationId = organization.Id,

            FullName = "Петрова Анна Сергеевна",

            Position = "Терапевт",

            Specialty = "Терапия",

            AccreditationNumber = "DEMO-002",

            IssueDate = DateTime.Today.AddYears(-4),

            AccreditationEndDate =
                DateTime.Today.AddDays(4)
        };

        Employees.Add(therapist);

        SaveChanges();


        // Перечень тестовых нормативных требований
        string[] titles =
        {
        "Журнал уборки",

        "План уборок",

        "Инструкция персонала",

        "Учёт инвентаря",

        "Контроль дезинфекции",

        "СОП по отходам",

        "Политика обработки данных",

        "Назначение ответственного",

        "Журнал доступа",

        "Обучение персонала",

        "Учёт систем",

        "Проверка документации",

        "Наличие аккредитаций у врачей",

        "Оснащение кабинета УЗИ",

        "Лицензия",

        "Поверка оборудования",

        "Должностные инструкции",

        "Журнал бланков",

        "Контроль документации",

        "Приказы"
    };


        // Создание записей требований
        for (int i = 0; i < titles.Length; i++)
        {
            var requirement = new Requirement
            {
                OrganizationId = organization.Id,

                EmployeeId = doctor.Id,

                Title = titles[i],

                Description =
                    "Проверить наличие и актуальность " +
                    "подтверждения по пункту «" +
                    titles[i] + "».",

                LegalBasis = "Учебный пример",

                Authority = Agencies[Math.Min(2, i / 6)],

                Category = i == 12
                    ? "Сотрудники"
                    : i is 13 or 15
                    ? "Оборудование"
                    : "Документы",

                RiskLevel = i is 0 or 12
                    ? "Высокий"
                    : "Средний",

                Deadline = DateTime.Today.AddDays(i + 1),

                IsApplicable = true,

                Status = i is 0 or 5 or 8 or 12 or 17
                    ? "Не выполнено"
                    : i is 11 or 18
                    ? "Требует проверки"
                    : "Выполнено"
            };

            Requirements.Add(requirement);
        }

        SaveChanges();

        transaction.Commit();
    }
}
