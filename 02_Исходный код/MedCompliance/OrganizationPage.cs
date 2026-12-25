using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MedCompliance;

public partial class MainWindow
{
    // ========================================
    // СОЗДАНИЕ ВКЛАДОК ОРГАНИЗАЦИИ
    // ========================================

    private Grid CreateOrganizationTabs(
        string activeTab)
    {
        var tabs = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,*,*,*,*,*"),

            Margin = new Thickness(
                0, 10, 0, 5)
        };

        string[] names =
        {
            "Общая информация",
            "Виды деятельности",
            "Сотрудники",
            "Помещения",
            "Мед. оборудование",
            "Лекарства"
        };

        for (int i = 0; i < names.Length; i++)
        {
            string tabName = names[i];

            var button = new Button
            {
                Content = new TextBlock
                {
                    Text = tabName,

                    FontSize = 13,

                    FontWeight = FontWeight.SemiBold,

                    TextWrapping = TextWrapping.Wrap,

                    TextAlignment = TextAlignment.Center,

                    Foreground = Brush.Parse("#172B40")
                },

                Background = tabName == activeTab
                    ? Brushes.White
                    : Brush.Parse("#B6D9FA"),

                CornerRadius =
                    new CornerRadius(25, 25, 0, 0),

                HorizontalAlignment =
                    HorizontalAlignment.Stretch,

                HorizontalContentAlignment =
                    HorizontalAlignment.Center,

                MinHeight = 48,

                Margin = new Thickness(2),

                Padding = new Thickness(6, 8)
            };

            button.Click += (_, _) =>
            {
                switch (tabName)
                {
                    case "Общая информация":

                        ShowOrganizationInfo();

                        break;

                    case "Сотрудники":

                        ShowEmployeesPage();

                        break;

                    default:

                        ShowOrganizationPlaceholder(
                            tabName);

                        break;
                }
            };

            Grid.SetColumn(button, i);

            tabs.Children.Add(button);
        }

        return tabs;
    }


    // ========================================
    // ОБЩАЯ ИНФОРМАЦИЯ ОБ ОРГАНИЗАЦИИ
    // ========================================

    private void ShowOrganizationInfo()
    {
        PageContent.Children.Clear();

        PageContent.Children.Add(
            CreateOrganizationTabs(
                "Общая информация"));

        using var context = new ClinicDb();

        var organization = context.Organizations
            .AsNoTracking()
            .FirstOrDefault();

        if (organization == null)
        {
            PageContent.Children.Add(
                CreateCard(
                    CreateText(
                        "Организация не найдена.")));

            return;
        }

        var panel = new StackPanel
        {
            Spacing = 20
        };

        panel.Children.Add(
            CreateText(
                "Общая информация об организации",
                24,
                "#104D84",
                true));

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "Название организации",
                organization.Name));

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "OID организации",
                organization.Oid));

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "Адрес",
                organization.Address));

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "ИНН",
                organization.Inn));

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "Телефон",
                organization.Phone));

        int employeeCount = context.Employees.Count(
            x => x.OrganizationId ==
                 organization.Id);

        panel.Children.Add(
            CreateOrganizationInfoRow(
                "Количество сотрудников",
                employeeCount.ToString()));

        PageContent.Children.Add(
            CreateCard(
                panel,
                "#EBF4FF"));
    }


    // Строка с информацией об организации
    private Grid CreateOrganizationInfoRow(
        string title,
        string value)
    {
        var row = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("230,*")
        };

        var label = CreateText(
            title,
            16,
            "#303744",
            true);

        var text = CreateText(
            string.IsNullOrWhiteSpace(value)
                ? "Нет данных"
                : value,
            16,
            "#172B40");

        var field = new Border
        {
            Background = Brush.Parse("#B6D9FA"),

            CornerRadius = new CornerRadius(8),

            Padding = new Thickness(14, 12),

            Child = text
        };

        Grid.SetColumn(label, 0);

        Grid.SetColumn(field, 1);

        row.Children.Add(label);

        row.Children.Add(field);

        return row;
    }


    // ========================================
    // ДОПОЛНИТЕЛЬНЫЕ ВКЛАДКИ
    // ========================================

    private void ShowOrganizationPlaceholder(
        string title)
    {
        PageContent.Children.Clear();

        PageContent.Children.Add(
            CreateOrganizationTabs(title));

        PageContent.Children.Add(
            CreateCard(
                CreateText(
                    "Раздел «" + title +
                    "» находится в разработке.",
                    18)));
    }


    // ========================================
    // РЕЕСТР СОТРУДНИКОВ
    // ========================================

    private void ShowEmployeesPage()
    {
        PageContent.Children.Clear();

        PageContent.Children.Add(
            CreateOrganizationTabs(
                "Сотрудники"));


        // Панель кнопок
        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,

            HorizontalAlignment =
                HorizontalAlignment.Right,

            Spacing = 15
        };


        // Кнопка добавления сотрудника
        var addButton = new Button
        {
            Content = "+ Добавить сотрудника",

            Background = Brush.Parse("#1987F5"),

            Foreground = Brushes.White,

            FontWeight = FontWeight.SemiBold,

            Padding = new Thickness(18, 12),

            CornerRadius = new CornerRadius(5)
        };

        addButton.Click += (_, _) =>
        {
            ShowEmployeeCard(null);
        };


        // Кнопка импорта из ФРМР
        var importButton = new Button
        {
            Content = "Загрузить из отчёта ФРМР",

            Background = Brush.Parse("#1987F5"),

            Foreground = Brushes.White,

            Padding = new Thickness(18, 12),

            IsEnabled = false
        };

        ToolTip.SetTip(
            importButton,
            "Импорт ФРМР пока не подключён.");

        buttonPanel.Children.Add(addButton);

        buttonPanel.Children.Add(importButton);

        PageContent.Children.Add(buttonPanel);


        // Поиск сотрудника
        var searchGrid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("*,120,120")
        };

        var searchBox = new TextBox
        {
            Background = Brushes.White,

            FontSize = 15,

            Margin = new Thickness(0, 0, 10, 0)
        };

        ToolTip.SetTip(
            searchBox,
            "Введите ФИО или должность сотрудника");

        var searchButton = new Button
        {
            Content = "Найти",

            Background = Brushes.White,

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            HorizontalContentAlignment =
                HorizontalAlignment.Center,

            Margin = new Thickness(0, 0, 10, 0)
        };

        var resetButton = new Button
        {
            Content = "Сбросить",

            Background = Brushes.White,

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            HorizontalContentAlignment =
                HorizontalAlignment.Center
        };

        Grid.SetColumn(searchBox, 0);

        Grid.SetColumn(searchButton, 1);

        Grid.SetColumn(resetButton, 2);

        searchGrid.Children.Add(searchBox);

        searchGrid.Children.Add(searchButton);

        searchGrid.Children.Add(resetButton);

        PageContent.Children.Add(searchGrid);


        // Контейнер таблицы сотрудников
        var employeeTable = new StackPanel
        {
            Spacing = 0
        };

        PageContent.Children.Add(employeeTable);


        // Загрузка сотрудников
        void LoadEmployees()
        {
            try
            {
                using var context = new ClinicDb();

                var organization =
                    context.Organizations
                    .AsNoTracking()
                    .FirstOrDefault();

                if (organization == null)
                {
                    employeeTable.Children.Clear();

                    employeeTable.Children.Add(
                        CreateCard(
                            CreateText(
                                "Организация не найдена.")));

                    return;
                }

                string search =
                    searchBox.Text?.Trim() ?? "";

                var employees = context.Employees

                    .AsNoTracking()

                    .Where(x =>
                        x.OrganizationId ==
                        organization.Id)

                    .OrderBy(x => x.Id)

                    .ToList();


                // Фильтрация по ФИО и должности
                if (!string.IsNullOrWhiteSpace(search))
                {
                    employees = employees.Where(
                        x => x.FullName.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase)

                        || x.Position.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase))

                        .ToList();
                }

                employeeTable.Children.Clear();


                // Заголовки таблицы
                employeeTable.Children.Add(
                    CreateEmployeeHeader());


                // Вывод сотрудников
                foreach (var employee in employees)
                {
                    employeeTable.Children.Add(
                        CreateEmployeeRow(employee));
                }


                if (employees.Count == 0)
                {
                    employeeTable.Children.Add(
                        CreateCard(
                            CreateText(
                                "Сотрудники не найдены.",
                                16)));
                }
            }
            catch (Exception ex)
            {
                employeeTable.Children.Clear();

                employeeTable.Children.Add(
                    CreateCard(
                        CreateText(
                            "Ошибка получения данных: " +
                            ex.GetBaseException().Message,
                            15,
                            "#B42323")));
            }
        }


        // Обработчик поиска
        searchButton.Click += (_, _) =>
        {
            LoadEmployees();
        };


        // Сброс поиска
        resetButton.Click += (_, _) =>
        {
            searchBox.Text = "";

            LoadEmployees();
        };


        // Первоначальная загрузка
        LoadEmployees();
    }


    // ========================================
    // ЗАГОЛОВКИ ТАБЛИЦЫ
    // ========================================

    private Border CreateEmployeeHeader()
    {
        var grid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions(
                    "1.5*,1*,1*,1*,1.1*,130"),

            Margin = new Thickness(12, 14)
        };

        string[] headers =
        {
            "ФИО",

            "Должность",

            "Срок действия сертификата",

            "Срок действия аккредитации",

            "Количество дней до окончания аккредитации",

            "Действия"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var text = CreateText(
                headers[i],
                13,
                "#536273",
                true);

            text.Margin =
                new Thickness(5);

            Grid.SetColumn(text, i);

            grid.Children.Add(text);
        }

        return new Border
        {
            Background = Brushes.White,

            BorderBrush = Brush.Parse("#DFE5EB"),

            BorderThickness =
                new Thickness(0, 0, 0, 1),

            Child = grid
        };
    }


    // ========================================
    // СТРОКА СОТРУДНИКА
    // ========================================

    private Border CreateEmployeeRow(
        Employee employee)
    {
        var grid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions(
                    "1.5*,1*,1*,1*,1.1*,130"),

            Margin = new Thickness(12, 10)
        };


        // ФИО сотрудника
        var nameButton = new Button
        {
            Content = CreateText(
                employee.FullName,
                14,
                "#172B40",
                true),

            Background = Brushes.Transparent,

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            HorizontalContentAlignment =
                HorizontalAlignment.Left,

            Padding = new Thickness(5)
        };

        nameButton.Click += (_, _) =>
        {
            ShowEmployeeCard(employee);
        };


        // Должность
        var position = CreateText(
            employee.Position,
            14,
            "#404B59");

        position.Margin =
            new Thickness(5);


        // Срок действия сертификата
        var certificate = CreateText(
            employee.CertificateEndDate?
                .ToString("dd.MM.yyyy") ?? "—",
            14,
            "#404B59");

        certificate.Margin =
            new Thickness(5);


        // Срок действия аккредитации
        var accreditation = CreateText(
            employee.AccreditationEndDate?
                .ToString("dd.MM.yyyy") ?? "—",
            14,
            "#404B59");

        accreditation.Margin =
            new Thickness(5);


        // Цветовой индикатор срока действия
        var status = CreateEmployeeStatus(employee);


        // Кнопки управления
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,

            Spacing = 5,

            VerticalAlignment =
                VerticalAlignment.Center
        };


        var editButton = new Button
        {
            Content = "Изм.",

            FontSize = 13,

            Foreground = Brush.Parse("#104D84"),

            Background = Brush.Parse("#E5F0FF"),

            Padding = new Thickness(9, 6)
        };

        ToolTip.SetTip(
            editButton,
            "Редактировать сотрудника");

        editButton.Click += (_, _) =>
        {
            ShowEmployeeCard(employee);
        };


        var deleteButton = new Button
        {
            Content = "Удалить",

            FontSize = 12,

            Foreground = Brush.Parse("#B42323"),

            Background = Brush.Parse("#FDECEC"),

            Padding = new Thickness(7, 6)
        };

        deleteButton.Click += (_, _) =>
        {
            ConfirmDeleteEmployee(employee);
        };

        actions.Children.Add(editButton);

        actions.Children.Add(deleteButton);


        // Расположение элементов по столбцам
        Grid.SetColumn(nameButton, 0);

        Grid.SetColumn(position, 1);

        Grid.SetColumn(certificate, 2);

        Grid.SetColumn(accreditation, 3);

        Grid.SetColumn(status, 4);

        Grid.SetColumn(actions, 5);


        // Добавление элементов в таблицу
        grid.Children.Add(nameButton);

        grid.Children.Add(position);

        grid.Children.Add(certificate);

        grid.Children.Add(accreditation);

        grid.Children.Add(status);

        grid.Children.Add(actions);


        return new Border
        {
            Background = Brushes.White,

            BorderBrush = Brush.Parse("#E5E7EB"),

            BorderThickness =
                new Thickness(0, 0, 0, 1),

            Child = grid
        };
    }


    // ========================================
    // ОПРЕДЕЛЕНИЕ СТАТУСА АККРЕДИТАЦИИ
    // ========================================

    private Border CreateEmployeeStatus(
        Employee employee)
    {
        int? days = employee.DaysLeft;

        string statusText;

        string backgroundColor;

        string textColor;


        // Дата не указана
        if (days == null)
        {
            statusText = "Нет данных";

            backgroundColor = "#EEEEEE";

            textColor = "#555555";
        }


        // Аккредитация просрочена
        else if (days < 0)
        {
            statusText = "Просрочено";

            backgroundColor = "#FDECEC";

            textColor = "#B42323";
        }


        // Срок заканчивается сегодня
        else if (days == 0)
        {
            statusText = "Сегодня";

            backgroundColor = "#FDECEC";

            textColor = "#B42323";
        }


        // До завершения осталось не более 30 дней
        else if (days <= 30)
        {
            statusText = days + " дн.";

            backgroundColor = "#FDECEC";

            textColor = "#B42323";
        }


        // Аккредитация действительна
        else
        {
            statusText = days + " дн.";

            backgroundColor = "#E5F8F0";

            textColor = "#16794E";
        }


        return new Border
        {
            Background =
                Brush.Parse(backgroundColor),

            CornerRadius =
                new CornerRadius(15),

            Padding =
                new Thickness(9, 5),

            Margin =
                new Thickness(3),

            HorizontalAlignment =
                HorizontalAlignment.Left,

            VerticalAlignment =
                VerticalAlignment.Center,

            Child = CreateText(
                "● " + statusText,
                12,
                textColor,
                true)
        };
    }


    // ========================================
    // СОЗДАНИЕ ПОЛЯ ВВОДА
    // ========================================

    private TextBox CreateEmployeeField(
        string? value)
    {
        return new TextBox
        {
            Text = value ?? "",

            Background =
                Brush.Parse("#B6D9FA"),

            Foreground =
                Brush.Parse("#172B40"),

            BorderBrush =
                Brush.Parse("#B6D9FA"),

            BorderThickness =
                new Thickness(1),

            CornerRadius =
                new CornerRadius(8),

            FontSize = 15,

            MinHeight = 42,

            Padding =
                new Thickness(12, 10),

            VerticalContentAlignment =
                VerticalAlignment.Center
        };
    }


    // Строка с названием и полем ввода
    private Grid CreateEmployeeFieldRow(
        string title,
        TextBox field)
    {
        var grid = new Grid
        {
            ColumnDefinitions =
                new ColumnDefinitions("200,*"),

            Margin =
                new Thickness(0, 3)
        };

        var label = CreateText(
            title,
            15,
            "#303744");

        Grid.SetColumn(label, 0);

        Grid.SetColumn(field, 1);

        grid.Children.Add(label);

        grid.Children.Add(field);

        return grid;
    }


    // ========================================
    // КАРТОЧКА СОТРУДНИКА
    // ========================================

    private async void ShowEmployeeCard(
        Employee? employee)
    {
        bool isNewEmployee = employee == null;

        var window = new Window
        {
            Title = isNewEmployee
                ? "Добавление сотрудника"
                : "Карточка сотрудника",

            Width = 850,

            Height = 720,

            MinWidth = 650,

            MinHeight = 500,

            Background =
                Brush.Parse("#EBF4FF"),

            WindowStartupLocation =
                WindowStartupLocation.CenterOwner
        };


        var panel = new StackPanel
        {
            Spacing = 12,

            Margin = new Thickness(35)
        };


        // Заголовок карточки
        var title = CreateText(
            isNewEmployee
                ? "Добавление сотрудника"
                : "Карточка сотрудника",
            25,
            "#104D84",
            true);

        title.HorizontalAlignment =
            HorizontalAlignment.Center;

        panel.Children.Add(title);


        // Личные данные
        panel.Children.Add(
            CreateText(
                "Личные данные",
                20,
                "#104D84",
                true));


        var fullNameBox =
            CreateEmployeeField(
                employee?.FullName);

        var positionBox =
            CreateEmployeeField(
                employee?.Position);

        var specialtyBox =
            CreateEmployeeField(
                employee?.Specialty);


        panel.Children.Add(
            CreateEmployeeFieldRow(
                "ФИО",
                fullNameBox));

        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Должность",
                positionBox));

        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Специальность",
                specialtyBox));


        // Данные аккредитации
        panel.Children.Add(
            CreateText(
                "Данные об аккредитации",
                20,
                "#104D84",
                true));


        var numberBox =
            CreateEmployeeField(
                employee?.AccreditationNumber);

        var issueDateBox =
            CreateEmployeeField(
                employee?.IssueDate?
                    .ToString("dd.MM.yyyy"));

        var endDateBox =
            CreateEmployeeField(
                employee?.AccreditationEndDate?
                    .ToString("dd.MM.yyyy"));

        var certificateBox =
            CreateEmployeeField(
                employee?.CertificateEndDate?
                    .ToString("dd.MM.yyyy"));


        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Серия и номер",
                numberBox));

        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Дата выдачи",
                issueDateBox));

        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Срок действия",
                endDateBox));

        panel.Children.Add(
            CreateEmployeeFieldRow(
                "Срок сертификата",
                certificateBox));


        panel.Children.Add(
            CreateText(
                "Даты указываются в формате ДД.ММ.ГГГГ",
                13,
                "#536273"));


        // Назначенные роли
        panel.Children.Add(
            CreateText(
                "Назначенные роли",
                20,
                "#104D84",
                true));


        var rolesButton = new Button
        {
            Content = "Редактировать роли",

            Background =
                Brush.Parse("#6EB1F8"),

            Foreground =
                Brush.Parse("#104D84"),

            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            HorizontalContentAlignment =
                HorizontalAlignment.Center,

            Padding = new Thickness(12),

            IsEnabled = false
        };

        ToolTip.SetTip(
            rolesButton,
            "Управление ролями пока не подключено.");

        panel.Children.Add(rolesButton);


        // Сообщение об ошибке
        var errorText = CreateText(
            "",
            14,
            "#B42323");

        panel.Children.Add(errorText);


        // Кнопки управления
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,

            HorizontalAlignment =
                HorizontalAlignment.Right,

            Spacing = 15,

            Margin =
                new Thickness(0, 12, 0, 0)
        };


        var cancelButton = new Button
        {
            Content = "Отмена",

            Background = Brushes.White,

            Foreground =
                Brush.Parse("#104D84"),

            Padding =
                new Thickness(22, 12)
        };


        var saveButton = new Button
        {
            Content = "Сохранить",

            Background =
                Brush.Parse("#1987F5"),

            Foreground =
                Brushes.White,

            Padding =
                new Thickness(22, 12)
        };


        cancelButton.Click += (_, _) =>
        {
            window.Close();
        };


        // Сохранение сотрудника
        saveButton.Click += (_, _) =>
        {
            errorText.Text = "";

            string fullName =
                fullNameBox.Text?.Trim() ?? "";

            string position =
                positionBox.Text?.Trim() ?? "";


            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(fullName))
            {
                errorText.Text =
                    "Введите ФИО сотрудника.";

                return;
            }

            if (string.IsNullOrWhiteSpace(position))
            {
                errorText.Text =
                    "Введите должность сотрудника.";

                return;
            }


            // Проверка даты выдачи
            if (!TryReadEmployeeDate(
                issueDateBox.Text,
                out DateTime? issueDate))
            {
                errorText.Text =
                    "Некорректная дата выдачи. " +
                    "Используйте формат ДД.ММ.ГГГГ.";

                return;
            }


            // Проверка срока аккредитации
            if (!TryReadEmployeeDate(
                endDateBox.Text,
                out DateTime? endDate))
            {
                errorText.Text =
                    "Некорректный срок аккредитации.";

                return;
            }


            // Проверка срока сертификата
            if (!TryReadEmployeeDate(
                certificateBox.Text,
                out DateTime? certificateDate))
            {
                errorText.Text =
                    "Некорректная дата сертификата.";

                return;
            }


            // Проверка последовательности дат
            if (issueDate.HasValue &&
                endDate.HasValue &&
                endDate.Value < issueDate.Value)
            {
                errorText.Text =
                    "Срок действия не может быть " +
                    "раньше даты выдачи.";

                return;
            }


            try
            {
                using var context =
                    new ClinicDb();

                var organization =
                    context.Organizations
                    .FirstOrDefault();

                if (organization == null)
                {
                    errorText.Text =
                        "Организация не найдена.";

                    return;
                }


                Employee currentEmployee;


                // Добавление нового сотрудника
                if (isNewEmployee)
                {
                    currentEmployee =
                        new Employee
                        {
                            OrganizationId =
                                organization.Id
                        };

                    context.Employees.Add(
                        currentEmployee);
                }


                // Изменение существующего сотрудника
                else
                {
                    var existingEmployee =
                        context.Employees.FirstOrDefault(
                            x => x.Id == employee!.Id &&
                            x.OrganizationId ==
                                organization.Id);

                    if (existingEmployee == null)
                    {
                        errorText.Text =
                            "Запись сотрудника не найдена.";

                        return;
                    }

                    currentEmployee =
                        existingEmployee;
                }


                // Заполнение данных
                currentEmployee.FullName =
                    fullName;

                currentEmployee.Position =
                    position;

                currentEmployee.Specialty =
                    specialtyBox.Text?.Trim() ?? "";

                currentEmployee.AccreditationNumber =
                    numberBox.Text?.Trim() ?? "";

                currentEmployee.IssueDate =
                    issueDate;

                currentEmployee.AccreditationEndDate =
                    endDate;

                currentEmployee.CertificateEndDate =
                    certificateDate;


                // Сохранение в SQL Server
                context.SaveChanges();


                // Закрытие карточки
                window.Close();


                // Обновление реестра сотрудников
                ShowEmployeesPage();
            }
            catch (Exception ex)
            {
                errorText.Text =
                    "Ошибка сохранения данных: " +
                    ex.GetBaseException().Message;
            }
        };


        buttons.Children.Add(cancelButton);

        buttons.Children.Add(saveButton);

        panel.Children.Add(buttons);


        // Возможность прокрутки карточки
        window.Content = new ScrollViewer
        {
            Content = panel
        };


        await window.ShowDialog(this);
    }


    // ========================================
    // ПРОВЕРКА КОРРЕКТНОСТИ ДАТЫ
    // ========================================

    private bool TryReadEmployeeDate(
        string? text,
        out DateTime? result)
    {
        result = null;

        // Дата может отсутствовать
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        bool success = DateTime.TryParseExact(
            text.Trim(),
            "dd.MM.yyyy",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime date);

        if (!success)
        {
            return false;
        }

        result = date;

        return true;
    }


    // ========================================
    // ПОДТВЕРЖДЕНИЕ УДАЛЕНИЯ СОТРУДНИКА
    // ========================================

    private async void ConfirmDeleteEmployee(
        Employee employee)
    {
        var dialog = new Window
        {
            Title = "Удаление сотрудника",

            Width = 480,

            Height = 320,

            CanResize = false,

            Background =
                Brush.Parse("#EBF4FF"),

            WindowStartupLocation =
                WindowStartupLocation.CenterOwner
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(30),

            Spacing = 20
        };

        panel.Children.Add(
            CreateText(
                "Удаление сотрудника",
                22,
                "#104D84",
                true));

        panel.Children.Add(
            CreateText(
                "Вы действительно хотите удалить " +
                "сотрудника " +
                employee.FullName + "?",
                16));


        var errorText = CreateText(
            "",
            14,
            "#B42323");

        panel.Children.Add(errorText);


        var buttons = new StackPanel
        {
            Orientation =
                Orientation.Horizontal,

            HorizontalAlignment =
                HorizontalAlignment.Right,

            Spacing = 12
        };


        var cancelButton = new Button
        {
            Content = "Отмена",

            Background = Brushes.White,

            Padding = new Thickness(18, 10)
        };


        var deleteButton = new Button
        {
            Content = "Удалить",

            Background =
                Brush.Parse("#C93333"),

            Foreground = Brushes.White,

            Padding =
                new Thickness(18, 10)
        };


        cancelButton.Click += (_, _) =>
        {
            dialog.Close();
        };


        deleteButton.Click += (_, _) =>
        {
            try
            {
                using var context =
                    new ClinicDb();


                // Проверяем наличие связанных требований
                bool hasRequirements =
                    context.Requirements.Any(
                        x => x.EmployeeId ==
                        employee.Id);


                if (hasRequirements)
                {
                    errorText.Text =
                        "Сотрудник назначен ответственным " +
                        "за требования. Сначала измените " +
                        "ответственного.";

                    return;
                }


                var currentEmployee =
                    context.Employees.FirstOrDefault(
                        x => x.Id == employee.Id &&
                        x.OrganizationId ==
                        employee.OrganizationId);


                if (currentEmployee == null)
                {
                    errorText.Text =
                        "Сотрудник не найден.";

                    return;
                }


                context.Employees.Remove(
                    currentEmployee);

                context.SaveChanges();

                dialog.Close();

                ShowEmployeesPage();
            }
            catch (Exception ex)
            {
                errorText.Text =
                    "Не удалось удалить сотрудника: " +
                    ex.GetBaseException().Message;
            }
        };


        buttons.Children.Add(cancelButton);

        buttons.Children.Add(deleteButton);

        panel.Children.Add(buttons);

        dialog.Content = new ScrollViewer
        {
            Content = panel
        };

        await dialog.ShowDialog(this);
    }
}