using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Notifications;

public sealed class NotificationsForm : UserControl
{
    private readonly CurrentUser _user;
    private readonly NotificationRepository _repository = new();
    private readonly FlowLayoutPanel _list = new();
    private readonly Label _summary = new();
    private readonly Button _refresh = new();
    private readonly Button _markAll = new();
    private bool _loading;

    public NotificationsForm(CurrentUser user)
    {
        _user = user;
        Dock = DockStyle.Fill;
        BackColor = Palette.Background;
        BuildInterface();
        Load += async (_, _) => await LoadNotificationsAsync();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(22), BackColor = Palette.Background };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(16) };
        var title = new Label { Text = "Уведомления", Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Palette.Text, Location = new Point(14, 5), AutoSize = true };
        _summary.Text = "Загрузка…"; _summary.Font = new Font("Segoe UI", 8.5F); _summary.ForeColor = Palette.Muted; _summary.Location = new Point(16, 42); _summary.AutoSize = true;
        StyleButton(_refresh, "↻", 36); _refresh.Location = new Point(700, 10); _refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refresh.Click += async (_, _) => await LoadNotificationsAsync();
        StyleButton(_markAll, "Прочитать все", 132); _markAll.Location = new Point(560, 10); _markAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _markAll.Click += async (_, _) => await MarkAllAsync();
        header.Controls.AddRange(new Control[] { title, _summary, _markAll, _refresh });
        _list.Dock = DockStyle.Fill; _list.AutoScroll = true; _list.FlowDirection = FlowDirection.TopDown; _list.WrapContents = false; _list.Padding = new Padding(2, 12, 2, 12); _list.BackColor = Palette.Background;
        root.Controls.Add(header, 0, 0); root.Controls.Add(_list, 0, 1); Controls.Add(root);
        Resize += (_, _) => { _refresh.Left = header.ClientSize.Width - 54; _markAll.Left = _refresh.Left - 142; };
    }

    private static void StyleButton(Button button, string text, int width)
    {
        button.Text = text; button.Size = new Size(width, 34); button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0; button.BackColor = Palette.AccentLight; button.ForeColor = Palette.Accent;
        button.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold); button.Cursor = Cursors.Hand;
    }

    private async Task LoadNotificationsAsync()
    {
        if (_loading) return;
        _loading = true; _refresh.Enabled = false;
        try
        {
            var items = await _repository.GetAsync(_user);
            Render(items);
            int unread = items.Count(x => !x.IsRead);
            _summary.Text = $"Всего: {items.Count}   •   Непрочитанных: {unread}";
            _markAll.Enabled = unread > 0;
        }
        catch (Exception ex) { _summary.Text = "Не удалось загрузить уведомления: " + ex.Message; }
        finally { _loading = false; _refresh.Enabled = true; }
    }

    private void Render(IReadOnlyList<NotificationItem> items)
    {
        _list.SuspendLayout(); _list.Controls.Clear();
        if (items.Count == 0)
        {
            _list.Controls.Add(new Label { Text = "Пока уведомлений нет.\nЗдесь появятся новые сообщения и изменения бронирований.", Font = new Font("Segoe UI", 11), ForeColor = Palette.Muted, AutoSize = true, Padding = new Padding(20) });
        }
        foreach (var item in items)
        {
            var card = new Panel { Width = Math.Max(420, _list.ClientSize.Width - 40), Height = 104, BackColor = item.IsRead ? Palette.Surface : Palette.AccentLight, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(14) };
            var heading = new Label { Text = (item.IsRead ? "" : "●  ") + item.Title, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Palette.Text, Location = new Point(14, 10), AutoSize = true };
            var body = new Label { Text = item.Body, Font = new Font("Segoe UI", 9), ForeColor = Palette.Text, Location = new Point(14, 36), Size = new Size(card.Width - 175, 42), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var date = new Label { Text = item.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), Font = new Font("Segoe UI", 8), ForeColor = Palette.Muted, Location = new Point(14, 78), AutoSize = true };
            card.Controls.AddRange(new Control[] { heading, body, date });
            if (!item.IsRead)
            {
                var read = new Button { Text = "Прочитано", Size = new Size(112, 30), Location = new Point(card.Width - 128, 35), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Palette.Surface, ForeColor = Palette.Accent, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
                read.FlatAppearance.BorderSize = 0;
                read.Click += async (_, _) => { await _repository.MarkReadAsync(item.NotificationId, _user); await LoadNotificationsAsync(); };
                card.Controls.Add(read);
            }
            _list.Controls.Add(card);
        }
        _list.ResumeLayout();
    }

    private async Task MarkAllAsync()
    {
        _markAll.Enabled = false;
        try { await _repository.MarkAllReadAsync(_user); await LoadNotificationsAsync(); }
        catch (Exception ex) { _summary.Text = "Ошибка: " + ex.Message; _markAll.Enabled = true; }
    }
}
