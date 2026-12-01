using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Messages;

public sealed class MessagingForm : UserControl
{
    private readonly CurrentUser _user;
    private readonly MessagingRepository _repository = new();
    private readonly Panel _threadPanel = new();
    private readonly FlowLayoutPanel _messagesPanel = new();
    private readonly Label _conversationTitle = new();
    private readonly Label _status = new();
    private readonly TextBox _messageInput = new();
    private readonly Button _sendButton = new();
    private readonly Button _refreshButton = new();
    private readonly List<MessageThread> _threads = new();
    private MessageThread? _selectedThread;
    private bool _loading;

    public MessagingForm(CurrentUser user, int? initialPropertyId = null, int? initialLandlordId = null,
        string? initialOwnerName = null, string? initialPropertyTitle = null)
    {
        if (user.Role is not ("Tenant" or "Landlord" or "Admin"))
            throw new UnauthorizedAccessException("Сообщения доступны только авторизованным пользователям.");
        _user = user;
        Dock = DockStyle.Fill;
        BackColor = Palette.Background;
        BuildInterface();
        Load += async (_, _) =>
        {
            await LoadThreadsAsync();
            if (initialPropertyId.HasValue && initialLandlordId.HasValue && user.Role == "Tenant")
            {
                _selectedThread = new MessageThread(initialPropertyId.Value, user.UserId,
                    initialLandlordId.Value, initialPropertyTitle ?? "Объявление",
                    initialOwnerName ?? "Владелец", "", DateTime.Now, 0);
                await LoadSelectedConversationAsync();
            }
        };
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Palette.Background, Padding = new Padding(0) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 285));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var left = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(14) };
        var leftHeader = new Panel { Dock = DockStyle.Top, Height = 46 };
        var leftTitle = new Label { Text = "Переписки", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Palette.Text, Location = new Point(0, 7), AutoSize = true };
        _refreshButton.Text = "↻"; _refreshButton.Size = new Size(34, 32); _refreshButton.Location = new Point(220, 3);
        _refreshButton.FlatStyle = FlatStyle.Flat; _refreshButton.FlatAppearance.BorderSize = 0; _refreshButton.BackColor = Palette.AccentLight; _refreshButton.ForeColor = Palette.Accent;
        _refreshButton.Click += async (_, _) => await LoadThreadsAsync();
        leftHeader.Controls.AddRange(new Control[] { leftTitle, _refreshButton });
        _threadPanel.Dock = DockStyle.Fill; _threadPanel.AutoScroll = true; _threadPanel.BackColor = Palette.Surface;
        left.Controls.Add(_threadPanel); left.Controls.Add(leftHeader);

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Palette.Background, Padding = new Padding(16, 0, 0, 0) };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 106));
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(16, 0, 12, 0) };
        _conversationTitle.Text = "Выберите переписку"; _conversationTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold); _conversationTitle.ForeColor = Palette.Text; _conversationTitle.AutoEllipsis = true; _conversationTitle.Location = new Point(15, 17); _conversationTitle.Size = new Size(620, 26);
        header.Controls.Add(_conversationTitle);
        _messagesPanel.Dock = DockStyle.Fill; _messagesPanel.FlowDirection = FlowDirection.TopDown; _messagesPanel.WrapContents = false; _messagesPanel.AutoScroll = true; _messagesPanel.Padding = new Padding(12); _messagesPanel.BackColor = Palette.Background;
        var composer = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(12) };
        _messageInput.Multiline = true; _messageInput.ScrollBars = ScrollBars.Vertical; _messageInput.MaxLength = 2000; _messageInput.Font = new Font("Segoe UI", 9.5F); _messageInput.Location = new Point(12, 12); _messageInput.Size = new Size(510, 64); _messageInput.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _sendButton.Text = "Отправить"; _sendButton.Size = new Size(112, 42); _sendButton.Location = new Point(535, 23); _sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _sendButton.FlatStyle = FlatStyle.Flat; _sendButton.FlatAppearance.BorderSize = 0; _sendButton.BackColor = Palette.Accent; _sendButton.ForeColor = Color.White; _sendButton.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        _sendButton.Click += async (_, _) => await SendMessageAsync();
        _status.Text = "Сообщения доступны участникам переписки по объявлению."; _status.ForeColor = Palette.Muted; _status.Font = new Font("Segoe UI", 8.5F); _status.Location = new Point(14, 79); _status.AutoSize = true;
        composer.Controls.AddRange(new Control[] { _messageInput, _sendButton, _status });
        right.Controls.Add(header, 0, 0); right.Controls.Add(_messagesPanel, 0, 1); right.Controls.Add(composer, 0, 2);
        root.Controls.Add(left, 0, 0); root.Controls.Add(right, 1, 0);
        Controls.Add(root);
        _sendButton.Enabled = false; _messageInput.Enabled = false;
        Resize += (_, _) => LayoutComposer();
    }

    private void LayoutComposer()
    {
        if (_messageInput.IsDisposed || _sendButton.IsDisposed) return;
        _messageInput.Width = Math.Max(180, _messageInput.Parent!.ClientSize.Width - 155);
        _sendButton.Left = _messageInput.Right + 10;
    }

    private async Task LoadThreadsAsync()
    {
        if (_loading) return;
        _loading = true;
        _refreshButton.Enabled = false;
        try
        {
            int? oldProperty = _selectedThread?.PropertyId;
            int? oldTenant = _selectedThread?.TenantId;
            _threads.Clear();
            _threads.AddRange(await _repository.GetThreadsAsync(_user));
            RenderThreads();
            if (_selectedThread != null)
            {
                var existing = _threads.FirstOrDefault(t => t.PropertyId == oldProperty && t.TenantId == oldTenant);
                if (existing != null) _selectedThread = existing;
                await LoadSelectedConversationAsync();
            }
            else if (_threads.Count > 0)
            {
                _selectedThread = _threads[0];
                await LoadSelectedConversationAsync();
            }
            else
            {
                _conversationTitle.Text = "Выберите переписку";
                _messagesPanel.Controls.Clear();
                _status.Text = "Пока нет сообщений. Написать владельцу можно из карточки объявления.";
            }
        }
        catch (Exception ex) { ShowError("Не удалось загрузить переписки: " + ex.Message); }
        finally { _loading = false; _refreshButton.Enabled = true; }
    }

    private void RenderThreads()
    {
        _threadPanel.SuspendLayout();
        _threadPanel.Controls.Clear();
        int y = 0;
        foreach (var thread in _threads)
        {
            bool selected = _selectedThread?.PropertyId == thread.PropertyId && _selectedThread?.TenantId == thread.TenantId;
            var button = new Button
            {
                Text = $"{thread.OtherParticipantName}\n{thread.PropertyTitle}\n{Truncate(thread.LastMessage, 34)}" + (thread.UnreadCount > 0 ? $"   • {thread.UnreadCount}" : ""),
                TextAlign = ContentAlignment.MiddleLeft, Location = new Point(0, y), Size = new Size(238, 76),
                FlatStyle = FlatStyle.Flat, BackColor = selected ? Palette.AccentLight : Palette.Surface,
                ForeColor = Palette.Text, Font = new Font("Segoe UI", 8.5F), Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false, Tag = thread
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += async (_, _) =>
            {
                _selectedThread = thread;
                RenderThreads();
                await LoadSelectedConversationAsync();
            };
            _threadPanel.Controls.Add(button);
            y += 82;
        }
        _threadPanel.ResumeLayout();
    }

    private async Task LoadSelectedConversationAsync()
    {
        if (_selectedThread == null) return;
        try
        {
            _conversationTitle.Text = $"{_selectedThread.OtherParticipantName} — {_selectedThread.PropertyTitle}";
            _sendButton.Enabled = true; _messageInput.Enabled = true;
            var messages = await _repository.GetMessagesAsync(_selectedThread, _user);
            await _repository.MarkAsReadAsync(_selectedThread, _user);
            RenderMessages(messages);
            _status.Text = "Переписка по выбранному объявлению."; _status.ForeColor = Palette.Muted;
            RenderThreads();
        }
        catch (Exception ex) { ShowError("Не удалось открыть переписку: " + ex.Message); }
    }

    private void RenderMessages(IReadOnlyList<ChatMessage> messages)
    {
        _messagesPanel.SuspendLayout();
        _messagesPanel.Controls.Clear();
        foreach (var message in messages)
        {
            var bubble = new Panel
            {
                Width = Math.Max(260, _messagesPanel.ClientSize.Width - 48), Height = 76,
                BackColor = message.IsMine ? Palette.AccentLight : Palette.Surface,
                Margin = new Padding(message.IsMine ? 100 : 0, 4, message.IsMine ? 0 : 100, 4),
                Padding = new Padding(10)
            };
            var who = new Label { Text = message.IsMine ? "Вы" : message.SenderName, Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Palette.Accent, Location = new Point(10, 7), AutoSize = true };
            var body = new Label { Text = message.MessageText, Font = new Font("Segoe UI", 9), ForeColor = Palette.Text, Location = new Point(10, 25), Size = new Size(bubble.Width - 22, 30), AutoEllipsis = true };
            var time = new Label { Text = message.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), Font = new Font("Segoe UI", 7.5F), ForeColor = Palette.Muted, Location = new Point(10, 55), AutoSize = true };
            bubble.Controls.AddRange(new Control[] { who, body, time });
            _messagesPanel.Controls.Add(bubble);
        }
        _messagesPanel.ResumeLayout();
        if (_messagesPanel.Controls.Count > 0) _messagesPanel.ScrollControlIntoView(_messagesPanel.Controls[^1]);
    }

    private async Task SendMessageAsync()
    {
        if (_selectedThread == null) return;
        string text = _messageInput.Text.Trim();
        if (text.Length == 0) return;
        _sendButton.Enabled = false;
        try
        {
            await _repository.SendMessageAsync(_selectedThread, _user, text);
            _messageInput.Clear();
            await LoadThreadsAsync();
            _status.Text = "Сообщение отправлено."; _status.ForeColor = Palette.Accent;
        }
        catch (Exception ex) { ShowError("Не удалось отправить сообщение: " + ex.Message); }
        finally { _sendButton.Enabled = _selectedThread != null; }
    }

    private void ShowError(string message)
    {
        _status.Text = message; _status.ForeColor = Color.Firebrick;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
