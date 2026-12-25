using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MedCompliance;

public partial class MainWindow : Window
{
    // Подключение к базе данных
    private readonly ClinicDb db = new ClinicDb();

    // Список нормативных требований
    private List<Requirement> requirements = new();

    // Статус выполненного требования
    private const string CompletedStatus = "Выполнено";


    // Инициализация главного окна
    public MainWindow()
    {
        InitializeComponent();

        LoginPanel.IsVisible = true;

        MainPanel.IsVisible = false;

        Closed += (_, _) => db.Dispose();
    }


    // ========================================
    // АВТОРИЗАЦИЯ ПОЛЬЗОВАТЕЛЯ
    // ========================================

    private void Login_Click(
        object? sender,
        RoutedEventArgs e)
    {
        string login = LoginBox.Text?.Trim() ?? "";

        string password = PasswordBox.Text ?? "";

        LoginError.Text = "";


        // Проверка заполнения полей
        if (string.IsNullOrWhiteSpace(login) ||
            string.IsNullOrWhiteSpace(password))
        {
            LoginError.Text =
                "Заполните логин и пароль.";

            return;
        }


        // Демонстрационная проверка учётных данных
        if (login != "demo" ||
            password != "Practice-10")
        {
            LoginError.Text =
                "Неверный логин или пароль.";

            PasswordBox.Text = "";

            return;
        }


        try
        {
            // Подключение к базе данных
            db.Prepare();

            // Получение требований
            LoadRequirements();

            // Формирование главной страницы
            ShowHomePage();

            // Открытие основного интерфейса
            LoginPanel.IsVisible = false;

            MainPanel.IsVisible = true;

            PasswordBox.Text = "";

            LoginError.Text = "";
        }
        catch (Exception ex)
        {
            LoginError.Text =
                "Ошибка подключения к базе данных: " +
                ex.GetBaseException().Message;
        }
    }


    // Получение требований из базы данных
    private void LoadRequirements()
    {
        requirements = db.Requirements

            .AsNoTracking()

            .Where(x => x.IsApplicable)

            .OrderBy(x => x.Id)

            .ToList();
    }


    // Кнопка восстановления пароля
    private void ForgotPassword_Click(
        object? sender,
        RoutedEventArgs e)
    {
        LoginError.Text =
            "В учебной версии восстановление пароля " +
            "не подключено.";
    }


    // Выход из приложения
    private void Logout_Click(
        object? sender,
        RoutedEventArgs e)
    {
        MainPanel.IsVisible = false;

        LoginPanel.IsVisible = true;

        LoginBox.Text = "";

        PasswordBox.Text = "";

        LoginError.Text = "";

        PageContent.Children.Clear();

        requirements.Clear();
    }


    // ========================================
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
    // ========================================

    // Создание текста
    private TextBlock CreateText(
        string text,
        double fontSize = 15,
        string color = "#123D67",
        bool bold = false)
    {
        return new TextBlock
        {
            Text = text,

            FontSize = fontSize,

            Foreground = Brush.Parse(color),

            FontWeight = bold
                ? FontWeight.Bold
                : FontWeight.Normal,

            TextWrapping = TextWrapping.Wrap,

            VerticalAlignment = VerticalAlignment.Center
        };
    }


    // Создание информационной карточки
    private Border CreateCard(
        Control content,
        string background = "#FFFFFF")
    {
        return new Border
        {
            Background = Brush.Parse(background),

            CornerRadius = new CornerRadius(15),

            Padding = new Thickness(20),

            Child = content
        };
    }


    // Создание заголовка страницы
    private void CreatePageTitle(string title)
    {
        PageContent.Children.Clear();

        var heading = CreateText(
            title,
            26,
            "#123D67",
            true);

        heading.HorizontalAlignment =
            HorizontalAlignment.Center;

        PageContent.Children.Add(heading);
    }


    // ========================================
    // РАСЧЁТ ГОТОВНОСТИ
    // ========================================

    private int? CalculateReadiness(
        List<Requirement> items)
    {
        int total = items.Count;

        if (total == 0)
        {
            return null;
        }

        int completed = items.Count(
            x => x.Status == CompletedStatus);

        double result =
            completed * 100.0 / total;

        return (int)Math.Round(
            result,
            MidpointRounding.AwayFromZero);
    }


    // ========================================
    // СОЗДАНИЕ КРУГОВОЙ ДИАГРАММЫ
    // ========================================

    private Control CreateProgressCircle(
        int? percentage)
    {
        if (percentage == null)
        {
            return CreateText(
                "Нет данных",
                17);
        }

        var circleGrid = new Grid
        {
            Width = 165,

            Height = 165,

            HorizontalAlignment =
                HorizontalAlignment.Center
        };


        // Фоновая окружность
        var backgroundCircle = new Ellipse
        {
            Stroke = Brush.Parse("#E5E7EB"),

            StrokeThickness = 10
        };

        circleGrid.Children.Add(
            backgroundCircle);


        // Заполненная часть диаграммы
        if (percentage.Value > 0)
        {
            var progressArc = new Arc
            {
                Stroke = Brush.Parse("#0755AA"),

                StrokeThickness = 10,

                StartAngle = -90,

                SweepAngle =
                    percentage.Value * 3.6
            };

            circleGrid.Children.Add(progressArc);
        }


        // Текст процента внутри окружности
        var percentText = CreateText(
            percentage.Value + "%",
            36,
            "#303744",
            true);

        percentText.HorizontalAlignment =
            HorizontalAlignment.Center;

        percentText.VerticalAlignment =
            VerticalAlignment.Center;

        circleGrid.Children.Add(percentText);

        return circleGrid;
    }


    // ========================================
    // КАРТОЧКИ СТАТИСТИКИ
    // ========================================

    private Border CreateStatisticCard(
        string title,
        int value)
    {
        var panel = new StackPanel
        {
            Spacing = 12,

            VerticalAlignment =
                VerticalAlignment.Center
        };

        var valueText = CreateText(
            value.ToString(),
            30,
            "#111827",
            true);

        var titleText = CreateText(
            title,
            15,
            "#424B57");

        panel.Children.Add(valueText);

        panel.Children.Add(titleText);

        var card = CreateCard(
            panel,
            "#EBF4FF");

        card.MinHeight = 130;

        card.Margin =
            new Thickness(6);

        return card;
    }


    // ========================================
    // ЛИНЕЙНЫЕ ИНДИКАТОРЫ
    // ========================================

    private StackPanel CreateAuthorityProgress(
        string authority)
    {
        var selectedRequirements = requirements

            .Where(x =>
                x.Authority == authority)

            .ToList();

        int? percent = CalculateReadiness(
            selectedRequirements);

        var panel = new StackPanel
        {
            Spacing = 8,

            Margin = new Thickness(
                0, 5, 0, 10)
        };

        var title = CreateText(
            authority,
            16,
            "#123D67",
            true);

        panel.Children.Add(title);


        var progressGrid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,55")
        };

        var progress = new ProgressBar
        {
            Minimum = 0,

            Maximum = 100,

            Value = percent ?? 0,

            Height = 12,

            Foreground = Brush.Parse("#0755AA"),

            Background = Brush.Parse("#E8E8E8"),

            VerticalAlignment =
                VerticalAlignment.Center
        };

        var percentText = CreateText(
            percent.HasValue
                ? percent.Value + "%"
                : "—",
            15,
            "#123D67",
            true);

        percentText.HorizontalAlignment =
            HorizontalAlignment.Center;

        Grid.SetColumn(progress, 0);

        Grid.SetColumn(percentText, 1);

        progressGrid.Children.Add(progress);

        progressGrid.Children.Add(percentText);

        panel.Children.Add(progressGrid);

        return panel;
    }


    // ========================================
    // ГЛАВНАЯ СТРАНИЦА
    // ========================================

    private void ShowHomePage()
    {
        var organization = db.Organizations

            .AsNoTracking()

            .FirstOrDefault();

        if (organization == null)
        {
            CreatePageTitle(
                "Организация не найдена");

            return;
        }

        CreatePageTitle(organization.Name);


        // Получение статистики из базы данных
        int employeeCount = db.Employees.Count(
            x => x.OrganizationId ==
            organization.Id);

        int documentCount = db.Documents.Count(
            x => x.OrganizationId ==
            organization.Id);

        int requirementCount = requirements.Count;


        // Верхние карточки
        var statistics = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,*,*"),

            MaxWidth = 850,

            HorizontalAlignment =
                HorizontalAlignment.Left,

            Width = 720
        };

        var requirementCard =
            CreateStatisticCard(
                "Количество требований",
                requirementCount);

        var employeeCard =
            CreateStatisticCard(
                "Количество сотрудников",
                employeeCount);

        var documentCard =
            CreateStatisticCard(
                "Количество документов",
                documentCount);

        Grid.SetColumn(requirementCard, 0);

        Grid.SetColumn(employeeCard, 1);

        Grid.SetColumn(documentCard, 2);

        statistics.Children.Add(requirementCard);

        statistics.Children.Add(employeeCard);

        statistics.Children.Add(documentCard);

        PageContent.Children.Add(statistics);


        // Центральная часть главной страницы
        var middleGrid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("230,*,*"),

            Margin = new Thickness(
                0, 25, 0, 0)
        };


        // Общая готовность
        var readinessPanel = new StackPanel
        {
            Spacing = 18
        };

        int? readiness =
            CalculateReadiness(requirements);

        readinessPanel.Children.Add(
            CreateProgressCircle(readiness));

        var readinessTitle = CreateText(
            "Процент общей готовности к проверке",
            16,
            "#303744",
            true);

        readinessTitle.TextAlignment =
            TextAlignment.Center;

        readinessPanel.Children.Add(
            readinessTitle);

        var readinessCard =
            CreateCard(readinessPanel);

        readinessCard.Margin =
            new Thickness(6);

        Grid.SetColumn(readinessCard, 0);

        middleGrid.Children.Add(
            readinessCard);


        // Готовность по надзорным органам
        var authorityPanel = new StackPanel
        {
            Spacing = 10,

            Margin = new Thickness(
                20, 10, 20, 10)
        };

        authorityPanel.Children.Add(
            CreateAuthorityProgress(
                "Роспотребнадзор"));

        authorityPanel.Children.Add(
            CreateAuthorityProgress(
                "Роскомнадзор"));

        authorityPanel.Children.Add(
            CreateAuthorityProgress(
                "Росздравнадзор"));

        Grid.SetColumn(authorityPanel, 1);

        middleGrid.Children.Add(
            authorityPanel);


        // Критические нарушения
        var risksPanel = new StackPanel
        {
            Spacing = 15
        };

        risksPanel.Children.Add(
            CreateText(
                "Список критических нарушений",
                18,
                "#104D84",
                true));

        var risks = requirements

            .Where(x =>
                x.Status != CompletedStatus &&
                x.RiskLevel == "Высокий")

            .ToList();

        if (risks.Count == 0)
        {
            risksPanel.Children.Add(
                CreateText(
                    "Критические нарушения отсутствуют.",
                    15,
                    "#16794E"));
        }
        else
        {
            foreach (var risk in risks)
            {
                risksPanel.Children.Add(
                    CreateText(
                        "• " + risk.Title,
                        15,
                        "#222222"));
            }
        }

        var risksCard = CreateCard(
            risksPanel);

        risksCard.Margin =
            new Thickness(6);

        Grid.SetColumn(risksCard, 2);

        middleGrid.Children.Add(
            risksCard);

        PageContent.Children.Add(
            middleGrid);


        // Срочные задачи
        var tasksPanel = new StackPanel
        {
            Spacing = 15
        };

        var tasksTitle = CreateText(
            "Срочные задачи",
            20,
            "#104D84",
            true);

        tasksTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        tasksPanel.Children.Add(
            tasksTitle);

        var tasks = requirements

            .Where(x =>
                x.Status != CompletedStatus &&
                x.Deadline != null)

            .OrderBy(x => x.Deadline)

            .Take(5)

            .ToList();

        if (tasks.Count == 0)
        {
            tasksPanel.Children.Add(
                CreateText(
                    "Срочные задачи отсутствуют.",
                    15,
                    "#16794E"));
        }
        else
        {
            foreach (var task in tasks)
            {
                string date = task.Deadline?
                    .ToString("dd.MM.yyyy") ?? "";

                tasksPanel.Children.Add(
                    CreateText(
                        "• " + task.Title +
                        " — до " + date,
                        15,
                        "#222222"));
            }
        }

        var tasksCard = CreateCard(
            tasksPanel);

        tasksCard.Margin =
            new Thickness(6);

        tasksCard.MaxWidth = 800;

        tasksCard.HorizontalAlignment =
            HorizontalAlignment.Stretch;

        PageContent.Children.Add(
            tasksCard);
    }


    // ========================================
    // ОБРАБОТЧИКИ КНОПОК МЕНЮ
    // ========================================

    private void Home_Click(
        object? sender,
        RoutedEventArgs e)
    {
        LoadRequirements();

        ShowHomePage();
    }


    private void Organization_Click(
    object? sender,
    RoutedEventArgs e)
    {
        ShowEmployeesPage();
    }


    private void Inspections_Click(
    object? sender,
    RoutedEventArgs e)
    {
        ShowInspectionsPage();
    }


    private void Requirements_Click(
     object? sender,
     RoutedEventArgs e)
    {
        ShowRequirementsPage();
    }


    private void Documents_Click(
    object? sender,
    RoutedEventArgs e)
    {
        DayPage(Documents26);
    }


    private void Quality_Click(
    object? sender,
    RoutedEventArgs e)
    {
        DayPage(Quality26);
    }


    private void Calendar_Click(
    object? sender,
    RoutedEventArgs e)
    {
        DayPage(() => Dates26(false));
    }


    private void Settings_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CreatePageTitle("Настройки");

        PageContent.Children.Add(
            CreateCard(
                CreateText(
                    "Настройки приложения")));
    }


    private void Notifications_Click(
    object? sender,
    RoutedEventArgs e)
    {
        DayPage(() => Dates26(true));
    }


    private void Profile_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CreatePageTitle("Профиль пользователя");

        PageContent.Children.Add(
            CreateCard(
                CreateText(
                    "Пользователь: demo",
                    18)));
    }


    private void Help_Click(
        object? sender,
        RoutedEventArgs e)
    {
        CreatePageTitle("Помощь");

        PageContent.Children.Add(
            CreateCard(
                CreateText(
                    "МедКомплаенс — учебное приложение " +
                    "для контроля готовности медицинской " +
                    "организации к проверкам.",
                    17)));
    }
}