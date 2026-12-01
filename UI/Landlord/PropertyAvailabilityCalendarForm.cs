using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Landlord;

public sealed class PropertyAvailabilityCalendarForm : Form
{
    private readonly int _propertyId, _ownerId;
    private readonly string _propertyTitle;
    private readonly PropertyCalendarRepository _repository = new();
    private readonly TableLayoutPanel _days = new();
    private readonly Label _monthTitle = new();
    private readonly Label _selectedInfo = new();
    private readonly DataGridView _bookings = new();
    private readonly DataGridView _blocks = new();
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _selectedDate;
    private IReadOnlyList<PropertyCalendarRepository.CalendarBooking> _monthBookings = Array.Empty<PropertyCalendarRepository.CalendarBooking>();
    private IReadOnlyList<PropertyCalendarRepository.CalendarBlock> _monthBlocks = Array.Empty<PropertyCalendarRepository.CalendarBlock>();

    public PropertyAvailabilityCalendarForm(int propertyId, int ownerId, string propertyTitle)
    {
        _propertyId = propertyId; _ownerId = ownerId; _propertyTitle = propertyTitle;
        Text = "RentHome — календарь аренды"; StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(850, 680); Size = new Size(1040, 790);
        Font = new Font("Segoe UI", 9.5f); BackColor = Palette.Background; ForeColor = Palette.Text;
        BuildInterface();
        Shown += async (_, _) => await LoadMonthAsync();
        ThemeManager.Apply(this);
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(18), BackColor = Palette.Background };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Background };
        var title = new Label { Text = _propertyTitle, AutoSize = true, Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Palette.Text, Location = new Point(0, 8) };
        header.Controls.Add(title);
        var prev = MakeButton("‹", 42); prev.Dock = DockStyle.Right; prev.Click += async (_, _) => { _month = _month.AddMonths(-1); await LoadMonthAsync(); };
        var next = MakeButton("›", 42); next.Dock = DockStyle.Right; next.Click += async (_, _) => { _month = _month.AddMonths(1); await LoadMonthAsync(); };
        _monthTitle.Dock = DockStyle.Right; _monthTitle.Width = 170; _monthTitle.TextAlign = ContentAlignment.MiddleCenter; _monthTitle.Font = new Font("Segoe UI", 11, FontStyle.Bold); _monthTitle.ForeColor = Palette.Text;
        header.Controls.Add(_monthTitle); header.Controls.Add(next); header.Controls.Add(prev);
        root.Controls.Add(header, 0, 0);

        _days.Dock = DockStyle.Fill; _days.ColumnCount = 7; _days.RowCount = 7; _days.Margin = new Padding(0, 6, 0, 6); _days.BackColor = Palette.Surface;
        for (int c = 0; c < 7; c++) _days.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
        _days.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        for (int r = 1; r < 7; r++) _days.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6));
        string[] weekdays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
        for (int i = 0; i < weekdays.Length; i++) _days.Controls.Add(new Label { Text = weekdays[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Palette.Muted, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, i, 0);
        root.Controls.Add(_days, 0, 1);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 5, 0, 0), BackColor = Palette.Background };
        actions.Controls.Add(MakeButton("＋ Закрыть даты", 150, async () => await AddBlockDialogAsync()));
        actions.Controls.Add(MakeButton("Снять блокировку", 170, async () => await RemoveSelectedBlockAsync()));
        _selectedInfo.AutoSize = true; _selectedInfo.ForeColor = Palette.Muted; _selectedInfo.Padding = new Padding(12, 9, 0, 0); _selectedInfo.Text = "Выберите дату в календаре";
        actions.Controls.Add(_selectedInfo);
        root.Controls.Add(actions, 0, 2);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var bookingsPage = new TabPage("Бронирования") { BackColor = Palette.Surface };
        var blocksPage = new TabPage("Закрытые периоды") { BackColor = Palette.Surface };
        ConfigureGrid(_bookings); ConfigureGrid(_blocks);
        bookingsPage.Controls.Add(_bookings); blocksPage.Controls.Add(_blocks);
        tabs.TabPages.Add(bookingsPage); tabs.TabPages.Add(blocksPage);
        root.Controls.Add(tabs, 0, 3);
    }

    private static Button MakeButton(string text, int width, Func<Task>? action = null)
    {
        var b = new Button { Text = text, Width = width, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Palette.SurfaceElevated, ForeColor = Palette.Text, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0) };
        b.FlatAppearance.BorderColor = Palette.Border;
        if (action != null) b.Click += async (_, _) => await action();
        return b;
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible = false; grid.BackgroundColor = Palette.Surface; grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersDefaultCellStyle.BackColor = Palette.SurfaceElevated;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Palette.Text; grid.DefaultCellStyle.BackColor = Palette.Surface;
        grid.DefaultCellStyle.ForeColor = Palette.Text; grid.DefaultCellStyle.SelectionBackColor = Palette.AccentLight;
        grid.DefaultCellStyle.SelectionForeColor = Palette.Text; grid.GridColor = Palette.Border;
    }

    private async Task LoadMonthAsync()
    {
        try
        {
            _monthTitle.Text = _month.ToString("MMMM yyyy", new System.Globalization.CultureInfo("ru-RU"));
            var data = await _repository.GetMonthAsync(_propertyId, _ownerId, _month);
            _monthBookings = data.Bookings; _monthBlocks = data.Blocks;
            _bookings.DataSource = _monthBookings.Select(x => new { BookingId = x.BookingId, Заезд = x.CheckIn.ToString("dd.MM.yyyy"), Выезд = x.CheckOut.ToString("dd.MM.yyyy"), Арендатор = x.Tenant, Статус = BookingStatus(x.Status) }).ToList();
            if (_bookings.Columns.Contains("BookingId"))
            {
                _bookings.Columns["BookingId"].HeaderText = "№";
                _bookings.Columns["BookingId"].FillWeight = 35;
            }
            _blocks.DataSource = _monthBlocks.Select(x => new { x.BlockId, Начало = x.StartDate.ToString("dd.MM.yyyy"), Конец = x.EndDate.ToString("dd.MM.yyyy"), Причина = x.Reason ?? "—" }).ToList();
            if (_blocks.Columns.Contains("BlockId")) _blocks.Columns["BlockId"].Visible = false;
            RenderCalendar();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Календарь", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private static string BookingStatus(string status) => status switch { "Pending" => "Ожидает", "Confirmed" => "Подтверждено", "Paid" => "Оплачено", "Completed" => "Завершено", _ => status };

    private void RenderCalendar()
    {
        while (_days.Controls.Count > 7) _days.Controls.RemoveAt(7);
        DateTime first = new(_month.Year, _month.Month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        int days = DateTime.DaysInMonth(_month.Year, _month.Month);
        for (int cell = 0; cell < 42; cell++)
        {
            int day = cell - offset + 1;
            if (day < 1 || day > days)
            {
                _days.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = new Padding(2), BackColor = Palette.Background }, cell % 7, cell / 7 + 1);
                continue;
            }
            DateTime date = new(_month.Year, _month.Month, day);
            bool booked = _monthBookings.Any(x => date >= x.CheckIn.Date && date < x.CheckOut.Date);
            var block = _monthBlocks.FirstOrDefault(x => date >= x.StartDate.Date && date < x.EndDate.Date);
            bool isSelected = _selectedDate?.Date == date.Date;
            var button = new Button { Text = day.ToString(), Dock = DockStyle.Fill, Margin = new Padding(2), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = isSelected ? 2 : 1; button.FlatAppearance.BorderColor = isSelected ? Palette.Accent : Palette.Border;
            if (booked) { button.BackColor = Color.FromArgb(88, 47, 58); button.ForeColor = Color.FromArgb(255, 190, 196); button.Text += "\nЗанято"; }
            else if (block != null) { button.BackColor = Color.FromArgb(82, 68, 42); button.ForeColor = Color.FromArgb(255, 220, 150); button.Text += "\nЗакрыто"; }
            else if (date < DateTime.Today) { button.BackColor = Palette.Background; button.ForeColor = Palette.Muted; }
            else { button.BackColor = Palette.SurfaceElevated; button.ForeColor = Palette.Text; }
            button.Click += (_, _) => { _selectedDate = date; _selectedInfo.Text = date.ToString("dd MMMM yyyy", new System.Globalization.CultureInfo("ru-RU")); RenderCalendar(); };
            _days.Controls.Add(button, cell % 7, cell / 7 + 1);
        }
    }

    private async Task AddBlockDialogAsync()
    {
        using var dialog = new Form { Text = "Закрыть период", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ClientSize = new Size(390, 245), BackColor = Palette.Background, ForeColor = Palette.Text };
        var from = new DateTimePicker { Format = DateTimePickerFormat.Short, MinDate = DateTime.Today, Value = _selectedDate is { } d && d >= DateTime.Today ? d : DateTime.Today.AddDays(1), Location = new Point(24, 48), Width = 150 };
        var to = new DateTimePicker { Format = DateTimePickerFormat.Short, MinDate = DateTime.Today.AddDays(1), Location = new Point(205, 48), Width = 150 };
        to.Value = from.Value.AddDays(1); to.MinDate = from.Value.AddDays(1);
        from.ValueChanged += (_, _) => { to.MinDate = from.Value.Date.AddDays(1); if (to.Value <= from.Value) to.Value = to.MinDate; };
        var reason = new TextBox { Location = new Point(24, 112), Width = 330, PlaceholderText = "Причина (необязательно)" };
        var save = MakeButton("Закрыть период", 150); save.Location = new Point(205, 174); save.Click += async (_, _) =>
        {
            try { await _repository.AddBlockAsync(_propertyId, _ownerId, from.Value, to.Value, reason.Text); dialog.DialogResult = DialogResult.OK; dialog.Close(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось закрыть даты", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        dialog.Controls.AddRange(new Control[] { new Label { Text = "Начало периода", Location = new Point(24, 22), AutoSize = true, ForeColor = Palette.Muted }, new Label { Text = "Конец периода (не включительно)", Location = new Point(205, 22), AutoSize = true, ForeColor = Palette.Muted }, from, to, reason, save });
        ThemeManager.Apply(dialog);
        if (dialog.ShowDialog(this) == DialogResult.OK) await LoadMonthAsync();
    }

    private async Task RemoveSelectedBlockAsync()
    {
        if (_blocks.CurrentRow == null) { MessageBox.Show("Выберите период во вкладке «Закрытые периоды»."); return; }
        int id = Convert.ToInt32(_blocks.CurrentRow.Cells["BlockId"].Value);
        if (MessageBox.Show("Снова открыть выбранный период для бронирования?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { await _repository.RemoveBlockAsync(_propertyId, _ownerId, id); await LoadMonthAsync(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Календарь", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
