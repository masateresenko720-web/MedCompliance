using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MedCompliance;

public partial class MainWindow
{
    // Статусы требований

    private static readonly string[] RequirementStatuses =
    {
        "Выполнено",
        "Не выполнено",
        "Требует проверки",
        "Истекает срок"
    };

    // Создание кнопок

    private Button CreateCheckButton(string text)
    {
        return new Button
        {
            Content = text,

            Background = Brush.Parse("#FFFFFF"),

            Foreground = Brush.Parse("#14559B"),

            BorderBrush = Brush.Parse("#81B9F5"),

            BorderThickness = new Thickness(1),

            CornerRadius = new CornerRadius(6),

            Padding = new Thickness(12, 8),

            FontSize = 14,

            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    // Создание кнопок перехода

    private Button CreateCheckLink(string text)
    {
        return new Button
        {
            Content = new TextBlock
            {
                Text = text,

                FontSize = 14,

                Foreground = Brush.Parse("#164B88"),

                TextDecorations = TextDecorations.Underline,

                TextWrapping = TextWrapping.Wrap
            },

            Background = Brushes.Transparent,

            BorderThickness = new Thickness(0),

            Padding = new Thickness(2),

            HorizontalAlignment = HorizontalAlignment.Left,

            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // Создание строки таблицы

    private Border CreateCheckRow(
        string columns,
        bool isHeader,
        params Control[] controls)
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(columns)
        };

        for (int i = 0; i < controls.Length; i++)
        {
            var control = controls[i];

            control.Margin = new Thickness(6, 5);

            control.VerticalAlignment =
                VerticalAlignment.Center;

            Grid.SetColumn(control, i);

            grid.Children.Add(control);
        }

        return new Border
        {
            Background = isHeader
                ? Brush.Parse("#F3F7FC")
                : Brushes.White,

            BorderBrush = Brush.Parse("#E1E7EF"),

            BorderThickness = new Thickness(0, 0, 0, 1),

            Padding = new Thickness(8, 6),

            Child = grid
        };
    }

    // Цветовые обозначения статусов и рисков

    private Border CreateCheckBadge(string value)
    {
        string background = "#E8F0FD";

        string foreground = "#235EA8";

        switch (value)
        {
            case "Выполнено":
            case "Низкий":

                background = "#DCFCE7";
                foreground = "#15803D";

                break;

            case "Не выполнено":
            case "Высокий":

                background = "#FEE2E2";
                foreground = "#B91C1C";

                break;

            case "Требует проверки":
            case "Средний":

                background = "#FEF3C7";
                foreground = "#A16207";

                break;

            case "Истекает срок":

                background = "#FFEDD5";
                foreground = "#C2410C";

                break;
        }

        return new Border
        {
            Background = Brush.Parse(background),

            CornerRadius = new CornerRadius(10),

            Padding = new Thickness(8, 5),

            HorizontalAlignment = HorizontalAlignment.Left,

            Child = CreateText(
                value,
                12,
                foreground,
                true)
        };
    }

    // Раздел "Проверки"

    private void ShowInspectionsPage()
    {
        LoadRequirements();

        CreatePageTitle(
            "Готовность организации к проверкам " +
            "контролирующих органов");

        var cardsGrid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,*,*"),

            Margin = new Thickness(0, 10, 0, 0)
        };

        for (int i = 0;
             i < ClinicDb.Agencies.Length;
             i++)
        {
            string authority = ClinicDb.Agencies[i];

            var items = requirements
                .Where(x => x.Authority == authority)
                .ToList();

            int completed = items.Count(
                x => x.Status == CompletedStatus);

            int? percentage = CalculateReadiness(items);

            var panel = new StackPanel
            {
                Spacing = 18
            };

            var title = CreateText(
                authority,
                18,
                "#183D68",
                true);

            title.HorizontalAlignment =
                HorizontalAlignment.Center;

            title.TextAlignment = TextAlignment.Center;

            panel.Children.Add(title);

            var circle = CreateProgressCircle(percentage);

            circle.HorizontalAlignment =
                HorizontalAlignment.Center;

            panel.Children.Add(circle);

            panel.Children.Add(
                CreateText(
                    $"Выполнено требований: " +
                    $"{completed} из {items.Count}",
                    15,
                    "#253C57",
                    true));

            var detailsButton = CreateCheckLink(
                "Перейти к подробностям");

            detailsButton.Click += (_, _) =>
            {
                ShowInspectionDetails(authority);
            };

            panel.Children.Add(detailsButton);

            var card = CreateCard(panel);

            card.Margin = new Thickness(8);

            Grid.SetColumn(card, i);

            cardsGrid.Children.Add(card);
        }

        PageContent.Children.Add(cardsGrid);
    }

    // Блок с показателем готовности

    private StackPanel CreateInspectionMetric(
        string title,
        string value)
    {
        var panel = new StackPanel
        {
            Spacing = 15,

            Margin = new Thickness(8)
        };

        var titleText = CreateText(
            title,
            17,
            "#183D68",
            true);

        titleText.TextAlignment = TextAlignment.Center;

        titleText.HorizontalAlignment =
            HorizontalAlignment.Center;

        var valueText = CreateText(
            value,
            38,
            "#102B4C",
            true);

        valueText.HorizontalAlignment =
            HorizontalAlignment.Center;

        valueText.TextAlignment = TextAlignment.Center;

        panel.Children.Add(titleText);

        panel.Children.Add(valueText);

        return panel;
    }

    // Подробная информация о проверке

    private void ShowInspectionDetails(string authority)
    {
        LoadRequirements();

        CreatePageTitle(authority);

        var backButton = CreateCheckButton(
            "← Назад к проверкам");

        backButton.Click += (_, _) =>
        {
            ShowInspectionsPage();
        };

        PageContent.Children.Add(backButton);

        var items = requirements
            .Where(x => x.Authority == authority)
            .ToList();

        int completed = items.Count(
            x => x.Status == CompletedStatus);

        int remaining = items.Count - completed;

        int? percentage = CalculateReadiness(items);

        var statistics = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,*,*")
        };

        var first = CreateInspectionMetric(
            "Процент готовности",
            percentage.HasValue
                ? percentage.Value + "%"
                : "Нет данных");

        var second = CreateInspectionMetric(
            "Выполнено требований",
            completed.ToString());

        var third = CreateInspectionMetric(
            "Осталось требований",
            remaining.ToString());

        Grid.SetColumn(first, 0);
        Grid.SetColumn(second, 1);
        Grid.SetColumn(third, 2);

        statistics.Children.Add(first);
        statistics.Children.Add(second);
        statistics.Children.Add(third);

        PageContent.Children.Add(
            CreateCard(statistics, "#EAF3FF"));

        var problemsTitle = CreateText(
            "Список выявленных проблем",
            23,
            "#123D67",
            true);

        problemsTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        PageContent.Children.Add(problemsTitle);

        var problems = items
            .Where(x => x.Status != CompletedStatus)
            .OrderBy(x =>
                x.RiskLevel == "Высокий" ? 0 :
                x.RiskLevel == "Средний" ? 1 : 2)
            .ThenBy(x => x.Id)
            .ToList();

        var table = new StackPanel();

        const string columns = "3*,1.5*,1.2*,1*";

        table.Children.Add(
            CreateCheckRow(
                columns,
                true,

                CreateText(
                    "Требование",
                    13,
                    "#526780",
                    true),

                CreateText(
                    "Категория",
                    13,
                    "#526780",
                    true),

                CreateText(
                    "Риск",
                    13,
                    "#526780",
                    true),

                CreateText(
                    "Действие",
                    13,
                    "#526780",
                    true)));

        foreach (var item in problems)
        {
            var openButton = CreateCheckLink("Перейти");

            openButton.Click += async (_, _) =>
            {
                bool saved =
                    await OpenRequirementCard(item);

                if (saved)
                {
                    ShowInspectionDetails(authority);
                }
            };

            table.Children.Add(
                CreateCheckRow(
                    columns,
                    false,

                    CreateText(
                        item.Title,
                        14,
                        "#1E293B",
                        true),

                    CreateText(
                        item.Category,
                        13,
                        "#475569"),

                    CreateCheckBadge(item.RiskLevel),

                    openButton));
        }

        if (problems.Count == 0)
        {
            table.Children.Add(
                CreateCard(
                    CreateText(
                        items.Count == 0
                            ? "Применимые требования отсутствуют."
                            : "Все требования выполнены.",
                        16,
                        "#15803D",
                        true)));
        }

        PageContent.Children.Add(table);
    }

    // Раздел "Требования"

    private void ShowRequirementsPage()
    {
        LoadRequirements();

        CreatePageTitle("Требования");

        var searchBox = new TextBox
        {
            PlaceholderText = "Поиск требования",

            FontSize = 15,

            MinHeight = 42,

            Background = Brushes.White,

            Foreground = Brush.Parse("#183D68"),

            Padding = new Thickness(12, 8),

            Margin = new Thickness(0, 0, 10, 0)
        };

        var statusFilter = new ComboBox
        {
            ItemsSource = new[]
            {
                "Все статусы",
                "Выполнено",
                "Не выполнено",
                "Требует проверки",
                "Истекает срок"
            },

            SelectedIndex = 0,

            MinHeight = 42,

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            Background = Brushes.White,

            Foreground = Brush.Parse("#183D68"),

            Margin = new Thickness(0, 0, 10, 0)
        };

        var resetButton = CreateCheckButton("Сбросить");

        var filters = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,220,Auto")
        };

        Grid.SetColumn(searchBox, 0);
        Grid.SetColumn(statusFilter, 1);
        Grid.SetColumn(resetButton, 2);

        filters.Children.Add(searchBox);
        filters.Children.Add(statusFilter);
        filters.Children.Add(resetButton);

        PageContent.Children.Add(filters);

        var counter = CreateText(
            "",
            15,
            "#123D67",
            true);

        PageContent.Children.Add(counter);

        var table = new StackPanel();

        PageContent.Children.Add(table);

        void RefreshRequirementsTable()
        {
            table.Children.Clear();

            string query = searchBox.Text?.Trim() ?? "";

            string selectedStatus =
                statusFilter.SelectedItem?.ToString()
                ?? "Все статусы";

            IEnumerable<Requirement> result =
                requirements;

            if (!string.IsNullOrWhiteSpace(query))
            {
                result = result.Where(x =>
                    x.Title.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase)

                    || x.Category.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase)

                    || x.Authority.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase)

                    || x.LegalBasis.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase));
            }

            if (selectedStatus != "Все статусы")
            {
                result = result.Where(
                    x => x.Status == selectedStatus);
            }

            var filtered = result
                .OrderBy(x => x.Id)
                .ToList();

            counter.Text =
                $"Найдено требований: {filtered.Count} " +
                $"из {requirements.Count}";

            const string columns =
                "2.3*,1.6*,1.5*,1.3*,1.6*,0.9*";

            table.Children.Add(
                CreateCheckRow(
                    columns,
                    true,

                    CreateText(
                        "Наименование",
                        12,
                        "#526780",
                        true),

                    CreateText(
                        "Нормативное основание",
                        12,
                        "#526780",
                        true),

                    CreateText(
                        "Статус выполнения",
                        12,
                        "#526780",
                        true),

                    CreateText(
                        "Категория",
                        12,
                        "#526780",
                        true),

                    CreateText(
                        "Проверка",
                        12,
                        "#526780",
                        true),

                    CreateText(
                        "Действие",
                        12,
                        "#526780",
                        true)));

            foreach (var item in filtered)
            {
                var openButton =
                    CreateCheckLink("Перейти");

                openButton.Click += async (_, _) =>
                {
                    bool saved =
                        await OpenRequirementCard(item);

                    if (saved)
                    {
                        LoadRequirements();

                        RefreshRequirementsTable();
                    }
                };

                table.Children.Add(
                    CreateCheckRow(
                        columns,
                        false,

                        CreateText(
                            item.Title,
                            13,
                            "#1E293B",
                            true),

                        CreateText(
                            item.LegalBasis,
                            12,
                            "#475569"),

                        CreateCheckBadge(item.Status),

                        CreateText(
                            item.Category,
                            12,
                            "#475569"),

                        CreateText(
                            item.Authority,
                            12,
                            "#475569"),

                        openButton));
            }

            if (filtered.Count == 0)
            {
                table.Children.Add(
                    CreateCard(
                        CreateText(
                            "По заданным параметрам " +
                            "требования не найдены.",
                            16,
                            "#526780")));
            }
        }

        searchBox.TextChanged += (_, _) =>
        {
            RefreshRequirementsTable();
        };

        statusFilter.SelectionChanged += (_, _) =>
        {
            RefreshRequirementsTable();
        };

        resetButton.Click += (_, _) =>
        {
            searchBox.Text = "";

            statusFilter.SelectedIndex = 0;

            RefreshRequirementsTable();
        };

        RefreshRequirementsTable();
    }

    // Создание блока с информацией о требовании

    private Border CreateRequirementField(string value)
    {
        return new Border
        {
            Background = Brush.Parse("#C6E2FF"),

            CornerRadius = new CornerRadius(8),

            Padding = new Thickness(12),

            Child = CreateText(
                string.IsNullOrWhiteSpace(value)
                    ? "Не указано"
                    : value,
                15,
                "#183D68")
        };
    }

    // Карточка требования

    private async Task<bool> OpenRequirementCard(
        Requirement item)
    {
        var dialog = new Window
        {
            Title = "Карточка требования",

            Width = 780,

            Height = 680,

            MinWidth = 540,

            MinHeight = 420,

            WindowStartupLocation =
                WindowStartupLocation.CenterOwner,

            Background = Brush.Parse("#EAF3FF")
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(28),

            Spacing = 12
        };

        var title = CreateText(
            item.Title,
            23,
            "#123D67",
            true);

        title.HorizontalAlignment =
            HorizontalAlignment.Center;

        title.TextAlignment = TextAlignment.Center;

        panel.Children.Add(title);

        panel.Children.Add(
            CreateText(
                "Описание",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateRequirementField(item.Description));

        panel.Children.Add(
            CreateText(
                "Нормативное основание",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateRequirementField(item.LegalBasis));

        panel.Children.Add(
            CreateText(
                "Категория",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateRequirementField(item.Category));

        panel.Children.Add(
            CreateText(
                "Контролирующий орган",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateRequirementField(item.Authority));

        panel.Children.Add(
            CreateText(
                "Уровень риска",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateCheckBadge(item.RiskLevel));

        panel.Children.Add(
            CreateText(
                "Статус выполнения",
                16,
                "#123D67",
                true));

        var statusBox = new ComboBox
        {
            ItemsSource = RequirementStatuses,

            SelectedIndex = Array.IndexOf(
                RequirementStatuses,
                item.Status),

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            Background = Brushes.White,

            MinHeight = 40
        };

        panel.Children.Add(statusBox);

        panel.Children.Add(
            CreateText(
                "Ответственный сотрудник",
                16,
                "#123D67",
                true));

        var employees = db.Employees
            .AsNoTracking()
            .Where(x =>
                x.OrganizationId == item.OrganizationId)
            .OrderBy(x => x.FullName)
            .ToList();

        var employeeNames = employees
            .Select(x => x.FullName)
            .ToList();

        employeeNames.Insert(0, "Не назначен");

        int selectedEmployee = employees.FindIndex(
            x => x.Id == item.EmployeeId);

        var employeeBox = new ComboBox
        {
            ItemsSource = employeeNames,

            SelectedIndex = selectedEmployee + 1,

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            Background = Brushes.White,

            MinHeight = 40
        };

        panel.Children.Add(employeeBox);

        panel.Children.Add(
            CreateText(
                "Срок выполнения",
                16,
                "#123D67",
                true));

        panel.Children.Add(
            CreateRequirementField(
                item.Deadline?.ToString("dd.MM.yyyy")
                ?? "Не установлен"));

        var message = CreateText(
            "",
            14,
            "#B91C1C",
            true);

        panel.Children.Add(message);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,

            Spacing = 12,

            HorizontalAlignment =
                HorizontalAlignment.Right
        };

        var cancelButton = CreateCheckButton("Отмена");

        var saveButton = CreateCheckButton(
            "Сохранить");

        saveButton.Background = Brush.Parse("#1565C0");

        saveButton.Foreground = Brushes.White;

        cancelButton.Click += (_, _) =>
        {
            dialog.Close(false);
        };

        saveButton.Click += (_, _) =>
        {
            try
            {
                if (statusBox.SelectedItem
                    is not string newStatus)
                {
                    message.Text =
                        "Выберите статус требования.";

                    return;
                }

                int index = employeeBox.SelectedIndex;

                if (index < 0 ||
                    index > employees.Count)
                {
                    message.Text =
                        "Выберите ответственного сотрудника.";

                    return;
                }

                int? employeeId = index == 0
                    ? null
                    : employees[index - 1].Id;

                using var context = new ClinicDb();

                var requirement = context.Requirements
                    .FirstOrDefault(x =>
                        x.Id == item.Id
                        && x.OrganizationId ==
                            item.OrganizationId
                        && x.IsApplicable);

                if (requirement == null)
                {
                    message.Text =
                        "Требование не найдено.";

                    return;
                }

                if (employeeId.HasValue)
                {
                    bool employeeExists =
                        context.Employees.Any(x =>
                            x.Id == employeeId.Value
                            && x.OrganizationId ==
                                item.OrganizationId);

                    if (!employeeExists)
                    {
                        message.Text =
                            "Сотрудник больше недоступен.";

                        return;
                    }
                }

                requirement.Status = newStatus;

                requirement.EmployeeId = employeeId;

                context.SaveChanges();

                dialog.Close(true);
            }
            catch (Exception)
            {
                message.Text =
                    "Не удалось сохранить изменения. " +
                    "Проверьте подключение к базе данных.";
            }
        };

        buttons.Children.Add(cancelButton);

        buttons.Children.Add(saveButton);

        panel.Children.Add(buttons);

        dialog.Content = new ScrollViewer
        {
            Content = panel
        };

        return await dialog.ShowDialog<bool>(this);
    }
}