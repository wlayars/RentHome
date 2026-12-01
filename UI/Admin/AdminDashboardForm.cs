using RentHome.Auth;
using RentHome.Repositories;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace RentHome.UI.Admin;

/// <summary>Центр управления платформой: модерация, пользователи, аналитика и журнал действий.</summary>
public sealed class AdminDashboardForm : UserControl
{
    private static readonly Color Surface = Color.FromArgb(27, 34, 43);
    private static readonly Color SurfaceAlt = Color.FromArgb(35, 44, 55);
    private static readonly Color Background = Color.FromArgb(19, 25, 33);
    private static readonly Color Teal = Color.FromArgb(45, 212, 191);
    private static readonly Color TextMain = Color.FromArgb(232, 239, 245);
    private static readonly Color TextMuted = Color.FromArgb(151, 165, 179);

    private readonly CurrentUser _user;
    private readonly AdminRepository _repo = new();
    private readonly DataGridView _properties = new();
    private readonly DataGridView _users = new();
    private readonly DataGridView _stats = new();
    private readonly DataGridView _audit = new();
    private readonly Label _moderationHint = new();
    private readonly Label _status = new();

    public AdminDashboardForm(CurrentUser user)
    {
        if (user.Role != "Admin") throw new UnauthorizedAccessException("Раздел доступен только администратору.");
        _user = user;
        Dock = DockStyle.Fill; BackColor = Background; Padding = new Padding(18);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Background };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var heading = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        heading.Controls.Add(new Label { Text = "Центр управления", Dock = DockStyle.Top, Height = 34, ForeColor = TextMain, Font = new Font("Segoe UI", 18, FontStyle.Bold) });
        heading.Controls.Add(new Label { Text = "Модерация, пользователи, показатели платформы и история действий", Dock = DockStyle.Bottom, Height = 24, ForeColor = TextMuted, Font = new Font("Segoe UI", 9) });

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5F), Padding = new Point(14, 7) };
        tabs.DrawMode = TabDrawMode.OwnerDrawFixed; tabs.ItemSize = new Size(150, 34); tabs.SizeMode = TabSizeMode.Fixed;
        tabs.DrawItem += (_, e) =>
        {
            var selected = e.Index == tabs.SelectedIndex;
            using var brush = new SolidBrush(selected ? SurfaceAlt : Background);
            e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, new Font("Segoe UI", 9, selected ? FontStyle.Bold : FontStyle.Regular), e.Bounds, selected ? Teal : TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        var moderation = CreateTab("Модерация");
        ConfigureGrid(_properties); _moderationHint.Text = "Объявления, ожидающие проверки, находятся в начале списка.";
        StyleHint(_moderationHint);
        var propertyBar = CreateToolbar();
        propertyBar.Controls.Add(MakeButton("Одобрить", async () => await ChangePropertyStatusAsync("Approved"), true));
        propertyBar.Controls.Add(MakeButton("Отклонить", async () => await ChangePropertyStatusAsync("Rejected")));
        propertyBar.Controls.Add(MakeButton("Заблокировать", async () => await ChangePropertyStatusAsync("Blocked")));
        propertyBar.Controls.Add(MakeButton("На проверку", async () => await ChangePropertyStatusAsync("Pending")));
        propertyBar.Controls.Add(MakeButton("Обновить", LoadPropertiesAsync));
        moderation.Controls.Add(_properties); moderation.Controls.Add(_moderationHint); moderation.Controls.Add(propertyBar);

        var accounts = CreateTab("Пользователи"); ConfigureGrid(_users);
        var userBar = CreateToolbar();
        userBar.Controls.Add(MakeButton("Заблокировать", async () => await ChangeUserBlockAsync(true)));
        userBar.Controls.Add(MakeButton("Разблокировать", async () => await ChangeUserBlockAsync(false), true));
        userBar.Controls.Add(MakeButton("Обновить", LoadUsersAsync));
        accounts.Controls.Add(_users); accounts.Controls.Add(userBar);

        var analytics = CreateTab("Аналитика"); ConfigureGrid(_stats);
        var statsBar = CreateToolbar(); statsBar.Controls.Add(MakeButton("Обновить показатели", LoadStatsAsync, true));
        analytics.Controls.Add(_stats); analytics.Controls.Add(statsBar);

        var auditTab = CreateTab("Журнал действий"); ConfigureGrid(_audit);
        var auditBar = CreateToolbar(); auditBar.Controls.Add(MakeButton("Обновить журнал", LoadAuditAsync, true));
        auditTab.Controls.Add(_audit); auditTab.Controls.Add(auditBar);

        tabs.TabPages.AddRange([moderation, accounts, analytics, auditTab]);
        tabs.SelectedIndexChanged += async (_, _) => await RefreshSelectedTabAsync(tabs.SelectedIndex);
        _status.Text = "Подключение к базе данных RentHome"; _status.ForeColor = TextMuted; _status.Font = new Font("Segoe UI", 8.5F);
        root.Controls.Add(heading, 0, 0); root.Controls.Add(tabs, 0, 1); root.Controls.Add(_status, 0, 2); Controls.Add(root);
        Load += async (_, _) => { await LoadPropertiesAsync(); await LoadUsersAsync(); await LoadStatsAsync(); await LoadAuditAsync(); };
    }

    private static TabPage CreateTab(string title) => new(title) { BackColor = Background, Padding = new Padding(10) };
    private static FlowLayoutPanel CreateToolbar() => new() { Dock = DockStyle.Top, Height = 48, Padding = new Padding(0, 5, 0, 5), WrapContents = false, BackColor = Background };
    private static void StyleHint(Label label) { label.Dock = DockStyle.Top; label.Height = 30; label.ForeColor = TextMuted; label.TextAlign = ContentAlignment.MiddleLeft; label.Font = new Font("Segoe UI", 8.5F); }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill; grid.BackgroundColor = Surface; grid.BorderStyle = BorderStyle.None;
        grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true;
        grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.RowHeadersVisible = false;
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceAlt; grid.ColumnHeadersDefaultCellStyle.ForeColor = Teal;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold); grid.ColumnHeadersHeight = 38;
        grid.DefaultCellStyle.BackColor = Surface; grid.DefaultCellStyle.ForeColor = TextMain;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9); grid.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        grid.RowTemplate.Height = 36; grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(30, 38, 48);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(26, 92, 88); grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.GridColor = Color.FromArgb(48, 59, 71);
    }

    private static Button MakeButton(string text, Func<Task> action, bool primary = false)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat, BackColor = primary ? Color.FromArgb(20, 115, 106) : SurfaceAlt,
            ForeColor = primary ? Color.White : TextMain, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
        button.FlatAppearance.BorderColor = primary ? Teal : Color.FromArgb(61, 75, 89);
        button.Click += async (_, _) => { try { button.Enabled = false; await action(); } catch (Exception ex) { ShowError(ex); } finally { button.Enabled = true; } };
        return button;
    }

    private async Task RefreshSelectedTabAsync(int index)
    {
        if (index == 0) await LoadPropertiesAsync(); else if (index == 1) await LoadUsersAsync();
        else if (index == 2) await LoadStatsAsync(); else if (index == 3) await LoadAuditAsync();
    }

    private async Task LoadPropertiesAsync()
    {
        _properties.DataSource = await _repo.GetPropertiesAsync(_user.Role);
        if (_properties.Columns.Contains("ID")) _properties.Columns["ID"].FillWeight = 35;
        if (_properties.Columns.Contains("Цена за ночь, ₽")) _properties.Columns["Цена за ночь, ₽"].DefaultCellStyle.Format = "N2";
        int pending = 0; foreach (DataGridViewRow row in _properties.Rows) if (Convert.ToString(row.Cells["Статус"].Value) == "Pending") pending++;
        _moderationHint.Text = $"Всего объявлений: {_properties.Rows.Count}    •    Ожидают проверки: {pending}";
        SetStatus("Список объявлений обновлён");
    }

    private async Task ChangePropertyStatusAsync(string status)
    {
        if (_properties.CurrentRow == null) { MessageBox.Show("Выберите объявление."); return; }
        int id = Convert.ToInt32(_properties.CurrentRow.Cells["ID"].Value);
        await _repo.SetPropertyStatusAsync(_user.Role, _user.UserId, id, status);
        await LoadPropertiesAsync(); await LoadStatsAsync(); await LoadAuditAsync();
        MessageBox.Show(status switch { "Approved" => "Объявление опубликовано и доступно в каталоге.", "Rejected" => "Объявление отклонено.", "Blocked" => "Объявление заблокировано.", _ => "Объявление возвращено на модерацию." }, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task LoadUsersAsync()
    {
        _users.DataSource = await _repo.GetUsersAsync(_user.Role);
        if (_users.Columns.Contains("ID")) _users.Columns["ID"].FillWeight = 35;
        SetStatus("Список пользователей обновлён");
    }

    private async Task ChangeUserBlockAsync(bool blocked)
    {
        if (_users.CurrentRow == null) { MessageBox.Show("Выберите пользователя."); return; }
        int id = Convert.ToInt32(_users.CurrentRow.Cells["ID"].Value);
        string name = Convert.ToString(_users.CurrentRow.Cells["Имя"].Value) ?? "пользователя";
        if (MessageBox.Show($"{(blocked ? "Заблокировать" : "Разблокировать")} аккаунт «{name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await _repo.SetUserBlockedAsync(_user.Role, _user.UserId, id, blocked);
        await LoadUsersAsync(); await LoadStatsAsync(); await LoadAuditAsync();
        MessageBox.Show(blocked ? "Пользователь заблокирован." : "Пользователь разблокирован.");
    }

    private async Task LoadStatsAsync()
    {
        _stats.DataSource = await _repo.GetStatisticsAsync(_user.Role);
        if (_stats.Columns.Contains("Значение")) _stats.Columns["Значение"].DefaultCellStyle.Format = "N0";
        SetStatus("Показатели платформы обновлены");
    }
    private async Task LoadAuditAsync() { _audit.DataSource = await _repo.GetAuditLogAsync(_user.Role); SetStatus("Журнал действий обновлён"); }
    private void SetStatus(string message) { _status.Text = $"●  {message}  •  {DateTime.Now:dd.MM.yyyy HH:mm}"; _status.ForeColor = Teal; }
    private static void ShowError(Exception ex) => MessageBox.Show(ex.Message, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
