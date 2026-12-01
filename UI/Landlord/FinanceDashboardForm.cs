using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;

namespace RentHome.UI.Landlord;

public sealed class FinanceDashboardForm : Form
{
    private readonly int _ownerId;
    private readonly FinanceRepository _repository = new();
    private readonly ComboBox _period = new();
    private readonly Label _revenueValue = new();
    private readonly Label _bookingsValue = new();
    private readonly Label _averageValue = new();
    private readonly Label _pendingValue = new();
    private readonly Label _pendingCaption = new();
    private readonly Panel _chart = new();
    private readonly DataGridView _transactions = new();
    private FinanceDashboardData _data = new();
    private bool _loading;
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public FinanceDashboardForm(int ownerId)
    {
        _ownerId = ownerId;
        Text = "RentHome — финансовая аналитика";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(920, 700);
        Size = new Size(1180, 820);
        Font = new Font("Segoe UI", 9.5F);
        BackColor = Palette.Background;
        ForeColor = Palette.Text;
        BuildInterface();
        Shown += async (_, _) => await LoadDataAsync();
        ThemeManager.Apply(this);
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(22), BackColor = Palette.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Background };
        var title = new Label
        {
            Text = "Финансовая аналитика", AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Palette.Text,
            Location = new Point(0, 8)
        };
        var subtitle = new Label
        {
            Text = "Доходы по вашим объектам и история бронирований",
            AutoSize = true, Font = new Font("Segoe UI", 8.5F), ForeColor = Palette.Muted,
            Location = new Point(2, 37)
        };
        _period.DropDownStyle = ComboBoxStyle.DropDownList;
        _period.Items.AddRange(new object[] { "Последние 3 месяца", "Последние 6 месяцев", "Последние 12 месяцев" });
        _period.SelectedIndex = 2;
        _period.Width = 175; _period.Height = 34; _period.Location = new Point(0, 10);
        _period.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _period.SelectedIndexChanged += async (_, _) => { if (!_loading && IsHandleCreated) await LoadDataAsync(); };
        var refresh = MakeButton("Обновить", 100);
        refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        refresh.Click += async (_, _) => await LoadDataAsync();
        var export = MakeButton("Экспорт CSV", 118, true);
        export.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        export.Click += (_, _) => ExportCsv();
        header.Controls.AddRange(new Control[] { title, subtitle, _period, refresh, export });
        header.Resize += (_, _) =>
        {
            export.Location = new Point(header.ClientSize.Width - export.Width, 10);
            refresh.Location = new Point(export.Left - 8 - refresh.Width, 10);
            _period.Location = new Point(refresh.Left - 8 - _period.Width, 10);
        };
        root.Controls.Add(header, 0, 0);

        var metrics = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
            BackColor = Palette.Background, Padding = new Padding(0, 5, 0, 8)
        };
        for (int i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        metrics.Controls.Add(CreateMetricCard("Доход владельца", _revenueValue, null, Palette.Accent), 0, 0);
        metrics.Controls.Add(CreateMetricCard("Оплаченные аренды", _bookingsValue, null, Palette.Text), 1, 0);
        metrics.Controls.Add(CreateMetricCard("Средний доход с аренды", _averageValue, null, Palette.Text), 2, 0);
        metrics.Controls.Add(CreateMetricCard("Ожидают оплаты", _pendingValue, _pendingCaption, Palette.Gold), 3, 0);
        root.Controls.Add(metrics, 0, 1);

        var chartCard = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(16), Margin = new Padding(0, 6, 0, 10) };
        var chartTitle = new Label
        {
            Text = "Динамика дохода", AutoSize = true, Location = new Point(16, 12),
            ForeColor = Palette.Text, Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        _chart.Dock = DockStyle.Fill; _chart.BackColor = Palette.Surface;
        _chart.Padding = new Padding(8, 36, 8, 8);
        _chart.Paint += DrawChart;
        chartCard.Controls.Add(_chart);
        chartCard.Controls.Add(chartTitle);
        root.Controls.Add(chartCard, 0, 2);

        var history = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(14) };
        var historyTitle = new Label
        {
            Text = "История бронирований", Dock = DockStyle.Top, Height = 32,
            ForeColor = Palette.Text, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft
        };
        ConfigureGrid(_transactions);
        history.Controls.Add(_transactions);
        history.Controls.Add(historyTitle);
        root.Controls.Add(history, 0, 3);
    }

    private static Control CreateMetricCard(string caption, Label value, Label? detail, Color valueColor)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(14) };
        var captionLabel = new Label
        {
            Text = caption, AutoSize = false, Dock = DockStyle.Top, Height = 25,
            ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F)
        };
        value.Text = "—"; value.Dock = DockStyle.Top; value.Height = 38;
        value.ForeColor = valueColor; value.Font = new Font("Segoe UI", 17, FontStyle.Bold);
        card.Controls.Add(value);
        card.Controls.Add(captionLabel);
        if (detail != null)
        {
            detail.Text = ""; detail.Dock = DockStyle.Top; detail.Height = 20;
            detail.ForeColor = Palette.Muted; detail.Font = new Font("Segoe UI", 8F);
            card.Controls.Add(detail);
        }
        return card;
    }

    private static Button MakeButton(string text, int width, bool accent = false)
    {
        var button = new Button
        {
            Text = text, Width = width, Height = 34, FlatStyle = FlatStyle.Flat,
            BackColor = accent ? Palette.Accent : Palette.SurfaceElevated,
            ForeColor = accent ? Color.FromArgb(8, 25, 25) : Palette.Text,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Palette.Border;
        button.FlatAppearance.BorderSize = accent ? 0 : 1;
        return button;
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill; grid.ReadOnly = true;
        grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible = false; grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = Palette.Surface; grid.GridColor = Palette.Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Palette.SurfaceElevated;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Palette.Text;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        grid.DefaultCellStyle.BackColor = Palette.Surface;
        grid.DefaultCellStyle.ForeColor = Palette.Text;
        grid.DefaultCellStyle.SelectionBackColor = Palette.AccentLight;
        grid.DefaultCellStyle.SelectionForeColor = Palette.Text;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Palette.SurfaceElevated;
        grid.RowTemplate.Height = 34;
    }

    private async Task LoadDataAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            UseWaitCursor = true;
            int months = _period.SelectedIndex switch { 0 => 3, 1 => 6, _ => 12 };
            _data = await _repository.GetDashboardAsync(_ownerId, months);
            _revenueValue.Text = Money(_data.Revenue);
            _bookingsValue.Text = _data.PaidBookings.ToString(Ru);
            _averageValue.Text = Money(_data.AverageBooking);
            _pendingValue.Text = _data.AwaitingPaymentBookings.ToString(Ru);
            _pendingCaption.Text = $"На сумму {Money(_data.AwaitingPaymentAmount)}";
            _transactions.DataSource = _data.Transactions.Select(x => new
            {
                Бронь = x.BookingId,
                Объект = x.PropertyTitle,
                Арендатор = x.TenantName,
                Заезд = x.CheckIn.ToString("dd.MM.yyyy"),
                Выезд = x.CheckOut.ToString("dd.MM.yyyy"),
                Доход = Money(x.OwnerAmount),
                Статус = StatusText(x.Status),
                Дата = x.CreatedAt.ToString("dd.MM.yyyy")
            }).ToList();
            _chart.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось загрузить финансовую аналитику.\n\n" + ex.Message,
                "RentHome — финансы", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { UseWaitCursor = false; _loading = false; }
    }

    private void DrawChart(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var area = _chart.ClientRectangle;
        area.Inflate(-12, -8);
        area.Y += 22;
        if (_data.MonthlyRevenue.Count == 0 || area.Width < 80 || area.Height < 70)
        {
            TextRenderer.DrawText(g, "Пока нет оплаченных бронирований за выбранный период", Font,
                area, Palette.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        decimal max = Math.Max(1m, _data.MonthlyRevenue.Max(x => x.Revenue));
        int count = _data.MonthlyRevenue.Count;
        float slot = area.Width / (float)count;
        float barWidth = Math.Max(8f, Math.Min(42f, slot * 0.52f));
        using var barBrush = new SolidBrush(Palette.Accent);
        using var emptyBrush = new SolidBrush(Palette.SurfaceElevated);
        using var labelBrush = new SolidBrush(Palette.Muted);
        using var gridPen = new Pen(Palette.Border, 1);
        float baseline = area.Bottom - 25;
        g.DrawLine(gridPen, area.Left, baseline, area.Right, baseline);

        for (int i = 0; i < count; i++)
        {
            var point = _data.MonthlyRevenue[i];
            float x = area.Left + slot * i + (slot - barWidth) / 2f;
            float maxHeight = Math.Max(10, area.Height - 48);
            float height = (float)(point.Revenue / max) * maxHeight;
            var rect = new RectangleF(x, baseline - height, barWidth, Math.Max(3, height));
            g.FillRectangle(point.Revenue > 0 ? barBrush : emptyBrush, rect);
            string month = point.Month.ToString("MMM", Ru);
            var labelRect = new RectangleF(area.Left + slot * i, baseline + 5, slot, 18);
            TextRenderer.DrawText(g, month, Font, Rectangle.Round(labelRect), Palette.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private void ExportCsv()
    {
        if (_data.Transactions.Count == 0)
        {
            MessageBox.Show("Нет бронирований для экспорта.", "Экспорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV-файл (*.csv)|*.csv",
            FileName = $"RentHome_Finance_{DateTime.Today:yyyy-MM-dd}.csv",
            Title = "Экспорт финансового отчёта"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var csv = new StringBuilder();
        csv.AppendLine("Бронь;Объект;Арендатор;Заезд;Выезд;Дата заявки;Сумма;Комиссия;Доход владельца;Статус");
        foreach (var x in _data.Transactions)
        {
            csv.AppendLine(string.Join(";", new[]
            {
                x.BookingId.ToString(Ru), Csv(x.PropertyTitle), Csv(x.TenantName),
                x.CheckIn.ToString("dd.MM.yyyy"), x.CheckOut.ToString("dd.MM.yyyy"),
                x.CreatedAt.ToString("dd.MM.yyyy HH:mm"), x.GrossAmount.ToString("0.00", Ru),
                x.ServiceFee.ToString("0.00", Ru), x.OwnerAmount.ToString("0.00", Ru), Csv(StatusText(x.Status))
            }));
        }
        File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
        MessageBox.Show("Отчёт успешно сохранён.", "Экспорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    private static string Money(decimal value) => value.ToString("N2", Ru) + " ₽";
    private static string StatusText(string status) => status switch
    {
        "Pending" => "Ожидает подтверждения", "Confirmed" => "Подтверждено",
        "Paid" => "Оплачено", "Completed" => "Завершено",
        "Cancelled" => "Отменено", "Rejected" => "Отклонено", _ => status
    };
}
