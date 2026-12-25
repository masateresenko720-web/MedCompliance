using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Microsoft.EntityFrameworkCore;

namespace MedCompliance;

public partial class MainWindow
{
    private void DayPage(Action show)
    {
        try { show(); }
        catch (Exception ex)
        {
            CreatePageTitle("Ошибка загрузки");
            PageContent.Children.Add(CreateCard(
                CreateText(ex.GetBaseException().Message)));
        }
    }

    private StackPanel DayCard()
    {
        var panel = new StackPanel { Spacing = 10 };
        PageContent.Children.Add(CreateCard(panel));
        return panel;
    }

    private static DateTime ReadDay(TextBox box)
    {
        if (!DateTime.TryParseExact(box.Text?.Trim(), "dd.MM.yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new Exception("Введите дату в формате ДД.ММ.ГГГГ.");
        return day;
    }

    private static int Org(ClinicDb c) =>
        c.Organizations.Select(x => x.Id).Single();

    private void Documents26()
    {
        CreatePageTitle("Документы");
        using var c = new ClinicDb();
        int org = Org(c);
        var docs = c.Documents.AsNoTracking()
            .Where(x => x.OrganizationId == org)
            .OrderByDescending(x => x.Id).ToList();
        var reqs = c.Requirements.AsNoTracking()
            .Where(x => x.OrganizationId == org && x.IsApplicable)
            .Include(x => x.Documents).OrderBy(x => x.Title).ToList();

        var form = DayCard();
        var title = new TextBox { PlaceholderText = "Название документа" };
        var category = new ComboBox
        {
            ItemsSource = new[] { "Журнал", "СОП", "Приказ", "Акт", "Другое" },
            SelectedIndex = 0, Width = 260
        };
        var end = new TextBox { PlaceholderText = "Срок действия до ДД.ММ.ГГГГ (необязательно)" };
        var link = new ComboBox
        {
            ItemsSource = reqs.Select(x => x.Title).Prepend("Без привязки").ToList(),
            SelectedIndex = 0, Width = 420
        };
        var pick = CreateCheckButton("Выбрать файл");
        var name = CreateText("Файл не выбран");
        var save = CreateCheckButton("Загрузить документ");
        var error = CreateText("", 14, "#B42323");
        IStorageFile? file = null;
        form.Children.Add(CreateText("Новый документ", 19, "#123D67", true));
        form.Children.Add(title);
        form.Children.Add(CreateText("Категория"));
        form.Children.Add(category);
        form.Children.Add(end);
        form.Children.Add(CreateText("Связанное требование"));
        form.Children.Add(link);
        form.Children.Add(pick);
        form.Children.Add(name);
        form.Children.Add(save);
        form.Children.Add(error);

        pick.Click += async (_, _) =>
        {
            try
            {
                var files = await StorageProvider.OpenFilePickerAsync(
                    new FilePickerOpenOptions { Title = "Выберите PDF или DOCX" });
                if (files.Count == 0) return;
                file = files[0];
                name.Text = file.Name;
                error.Text = "";
            }
            catch (Exception ex) { error.Text = ex.Message; }
        };

        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            string? path = null;
            bool stored = false;
            try
            {
                var source = file ?? throw new Exception("Выберите файл.");
                string text = title.Text?.Trim() ?? "";
                if (text.Length == 0) throw new Exception("Введите название.");
                string ext = Path.GetExtension(source.Name).ToLowerInvariant();
                if (ext != ".pdf" && ext != ".docx")
                    throw new Exception("Выберите PDF или DOCX.");
                DateTime? until = string.IsNullOrWhiteSpace(end.Text) ? null : ReadDay(end);
                using var ctx = new ClinicDb();
                var doc = new Document
                {
                    Title = text, OrganizationId = org,
                    Category = category.SelectedItem!.ToString()!,
                    ExpirationDate = until,
                    StoredFileName = Guid.NewGuid().ToString("N") + ext
                };
                if (link.SelectedIndex > 0)
                {
                    int id = reqs[link.SelectedIndex - 1].Id;
                    var req = ctx.Requirements.Single(x =>
                        x.Id == id && x.OrganizationId == org && x.IsApplicable);
                    req.Documents.Add(doc);
                }
                ctx.Documents.Add(doc);
                string folder = Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                    "MedCompliance", "Files");
                Directory.CreateDirectory(folder);
                using (var input = await source.OpenReadAsync())
                using (var output = new FileStream(Path.Combine(folder, doc.StoredFileName),
                    FileMode.CreateNew, FileAccess.Write))
                {
                    path = output.Name;
                    await input.CopyToAsync(output);
                }
                ctx.SaveChanges();
                stored = true;
            }
            catch (Exception ex)
            {
                error.Text = ex.GetBaseException().Message;
                if (path != null && !stored)
                {
                    try { File.Delete(path); }
                    catch { error.Text += " Проверьте копию файла: " + path; }
                }
            }
            finally { save.IsEnabled = true; }
            if (stored) DayPage(Documents26);
        };

        var list = DayCard();
        var search = new TextBox { PlaceholderText = "Поиск по названию" };
        var filter = new ComboBox
        {
            ItemsSource = docs.Select(x => x.Category).Distinct()
                .Prepend("Все категории").ToList(),
            SelectedIndex = 0, Width = 260
        };
        var rows = new StackPanel { Spacing = 10 };
        list.Children.Add(CreateText("Реестр документов", 19, "#123D67", true));
        list.Children.Add(search);
        list.Children.Add(filter);
        list.Children.Add(rows);
        void Draw()
        {
            rows.Children.Clear();
            foreach (var doc in docs.Where(x => x.Title.Contains(
                search.Text?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)
                && (filter.SelectedIndex == 0 || x.Category == filter.SelectedItem?.ToString())))
            {
                string links = string.Join(", ", reqs.Where(r =>
                    r.Documents.Any(d => d.Id == doc.Id)).Select(r => r.Title));
                string date = doc.ExpirationDate?.ToString("dd.MM.yyyy") ?? "не задан";
                rows.Children.Add(CreateText($"{doc.Title} · {doc.Category}\n" +
                    $"Загружен {doc.CreatedAt:dd.MM.yyyy}. Срок до: {date}\n" +
                    "Требования: " + (links == "" ? "нет" : links)));
            }
            if (rows.Children.Count == 0) rows.Children.Add(CreateText("Документы не найдены."));
        }
        search.TextChanged += (_, _) => Draw();
        filter.SelectionChanged += (_, _) => Draw();
        Draw();
    }

    private void Quality26()
    {
        CreatePageTitle("Внутренний контроль качества");
        using var c = new ClinicDb();
        int org = Org(c);
        var form = DayCard();
        var title = new TextBox { PlaceholderText = "Название проверки" };
        var date = new TextBox { Text = DateTime.Today.ToString("dd.MM.yyyy") };
        var save = CreateCheckButton("Добавить в план");
        var error = CreateText("", 14, "#B42323");
        form.Children.Add(title);
        form.Children.Add(CreateText("Дата проверки (ДД.ММ.ГГГГ)"));
        form.Children.Add(date);
        form.Children.Add(save);
        form.Children.Add(error);
        save.Click += (_, _) =>
        {
            try
            {
                string text = title.Text?.Trim() ?? "";
                if (text == "") throw new Exception("Введите название проверки.");
                var day = ReadDay(date);
                using var ctx = new ClinicDb();
                if (ctx.QualityEvents.Any(x => x.OrganizationId == org &&
                    x.Title == text && x.PlannedDate == day))
                    throw new Exception("Такая проверка уже есть в плане.");
                ctx.QualityEvents.Add(new QualityEvent
                {
                    OrganizationId = org, Title = text, PlannedDate = day
                });
                ctx.SaveChanges();
                DayPage(Quality26);
            }
            catch (Exception ex) { error.Text = ex.GetBaseException().Message; }
        };
        var plan = DayCard();
        plan.Children.Add(CreateText("План проверок", 19, "#123D67", true));
        foreach (var group in c.QualityEvents.AsNoTracking()
            .Where(x => x.OrganizationId == org).OrderBy(x => x.PlannedDate)
            .ToList().GroupBy(x => x.PlannedDate.Year))
        {
            plan.Children.Add(CreateText(group.Key + " год", 17, "#123D67", true));
            foreach (var e in group)
                plan.Children.Add(CreateText($"{e.PlannedDate:dd.MM.yyyy} — {e.Title}"));
        }
        if (plan.Children.Count == 1) plan.Children.Add(CreateText("План пока пуст."));
    }

    private void Dates26(bool alerts)
    {
        CreatePageTitle(alerts ? "Уведомления" : "Календарь");
        using var c = new ClinicDb();
        int org = Org(c);
        var events = new List<(DateTime Day, string Kind, string Name)>();
        void Add(DateTime? date, string kind, string name)
        {
            if (date.HasValue) events.Add((date.Value.Date, kind, name));
        }
        foreach (var x in c.Employees.AsNoTracking().Where(x => x.OrganizationId == org))
        {
            Add(x.AccreditationEndDate, "Аккредитация", x.FullName);
            Add(x.CertificateEndDate, "Сертификат", x.FullName);
        }
        foreach (var x in c.Documents.AsNoTracking().Where(x => x.OrganizationId == org))
            Add(x.ExpirationDate, "Документ", x.Title);
        foreach (var x in c.QualityEvents.AsNoTracking().Where(x => x.OrganizationId == org))
            Add(x.PlannedDate, "ВКК", x.Title);
        foreach (var x in c.Requirements.AsNoTracking().Where(x =>
            x.OrganizationId == org && x.IsApplicable && x.Status != CompletedStatus))
            Add(x.Deadline, "Требование", x.Title);

        var panel = DayCard();
        var date = new TextBox { Text = DateTime.Today.ToString("dd.MM.yyyy") };
        var mode = new ComboBox
        {
            ItemsSource = new[] { "День", "Неделя", "Месяц" },
            SelectedIndex = 2, Width = 200
        };
        var kind = new ComboBox
        {
            ItemsSource = new[] { "Все события", "ВКК", "Документ",
                "Требование", "Аккредитация", "Сертификат" },
            SelectedIndex = 0, Width = 250
        };
        var apply = CreateCheckButton("Показать");
        if (!alerts)
        {
            panel.Children.Add(CreateText("Дата внутри периода (ДД.ММ.ГГГГ)"));
            panel.Children.Add(date);
            panel.Children.Add(mode);
        }
        else panel.Children.Add(CreateText("Прошедшие даты и события на ближайшие 30 дней"));
        panel.Children.Add(kind);
        panel.Children.Add(apply);
        var rows = new StackPanel { Spacing = 12 };
        panel.Children.Add(rows);
        void Draw()
        {
            rows.Children.Clear();
            try
            {
                var today = DateTime.Today;
                var day = alerts ? today : ReadDay(date);
                var start = mode.SelectedIndex switch
                {
                    0 => day,
                    1 => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
                    _ => new DateTime(day.Year, day.Month, 1)
                };
                int days = mode.SelectedIndex switch
                {
                    0 => 1, 1 => 7, _ => DateTime.DaysInMonth(day.Year, day.Month)
                };
                foreach (var e in events.OrderBy(x => x.Day))
                {
                    if (kind.SelectedIndex > 0 && kind.SelectedItem?.ToString() != e.Kind) continue;
                    int left = (e.Day - today).Days;
                    if (alerts ? left > 30 : e.Day < start || (e.Day - start).Days >= days) continue;
                    string note = left < 0 ? $"дата прошла ({-left} дн. назад)"
                        : left == 0 ? "сегодня" : $"через {left} дн.";
                    rows.Children.Add(CreateText(
                        $"{e.Day:dd.MM.yyyy} · {e.Kind} · {e.Name} — {note}",
                        15, left < 0 ? "#B42323" : left == 0 ? "#935200" : "#123D67"));
                }
                if (rows.Children.Count == 0) rows.Children.Add(CreateText("Событий нет."));
            }
            catch (Exception ex) { rows.Children.Add(CreateText(ex.Message)); }
        }
        apply.Click += (_, _) => Draw();
        Draw();
    }
}
