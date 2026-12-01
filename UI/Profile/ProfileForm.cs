using RentHome.Auth;
using RentHome.Repositories;
using RentHome.UI;
using System.Drawing.Drawing2D;

namespace RentHome.UI.Profile;

public sealed class ProfileForm : UserControl
{
    private readonly CurrentUser _initialUser;
    private readonly ProfileRepository _repository = new();
    private readonly TextBox _name = new();
    private readonly TextBox _email = new();
    private readonly TextBox _phone = new();
    private readonly Label _role = new();
    private PictureBox _avatar = new();
    private Label _avatarInitials = new();
    private readonly Label _status = new();
    private readonly Button _save = new();
    private string? _savedAvatarPath;
    private string? _selectedAvatarPath;

    public event Action<CurrentUser>? ProfileUpdated;

    public ProfileForm(CurrentUser user)
    {
        _initialUser = user;
        Dock = DockStyle.Fill;
        BackColor = Palette.Background;
        BuildInterface();
        Load += async (_, _) => await LoadProfileAsync();
    }

    private void BuildInterface()
    {
        var root = new Panel { Dock = DockStyle.Top, Height = 600, BackColor = Palette.Background };
        var card = new Panel { Location = new Point(0, 0), Size = new Size(760, 520), BackColor = Palette.Surface, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        card.Paint += (_, e) => { using var p = new Pen(Palette.Border); e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1); };
        var heading = new Label { Text = "Личные данные", Location = new Point(28, 24), AutoSize = true, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Palette.Text };
        var subtitle = new Label { Text = "Управляйте информацией своего аккаунта RentHome", Location = new Point(30, 58), AutoSize = true, Font = new Font("Segoe UI", 9.5F), ForeColor = Palette.Muted };

        _avatar = new PictureBox { Location = new Point(32, 105), Size = new Size(112, 112), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Palette.AccentLight };
        _avatarInitials = new Label { Location = _avatar.Location, Size = _avatar.Size, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Palette.Accent, BackColor = Color.Transparent };
        var choose = MakeButton("Изменить фото", 164, 42);
        choose.Location = new Point(164, 125);
        choose.Click += (_, _) => ChooseAvatar();
        var hint = new Label { Text = "JPG, PNG или BMP", Location = new Point(164, 171), AutoSize = true, ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F) };

        AddField(card, "ФИО", _name, 30, 245, 330);
        AddField(card, "Электронная почта", _email, 390, 245, 330);
        AddField(card, "Телефон", _phone, 30, 340, 330);
        _role.Location = new Point(390, 366); _role.Size = new Size(330, 36); _role.Font = new Font("Segoe UI", 10, FontStyle.Bold); _role.ForeColor = Palette.Accent;
        var roleLabel = new Label { Text = "Тип аккаунта", Location = new Point(390, 340), AutoSize = true, ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F) };
        _email.ReadOnly = true; _email.BackColor = Color.FromArgb(244, 246, 247);

        _save.Text = "Сохранить изменения"; _save.Size = new Size(190, 44); _save.Location = new Point(30, 445); _save.FlatStyle = FlatStyle.Flat; _save.FlatAppearance.BorderSize = 0; _save.BackColor = Palette.Accent; _save.ForeColor = Color.White; _save.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold); _save.Cursor = Cursors.Hand;
        _save.Click += async (_, _) => await SaveProfileAsync();
        _status.Location = new Point(240, 451); _status.Size = new Size(480, 34); _status.ForeColor = Palette.Muted; _status.Font = new Font("Segoe UI", 9);
        card.Controls.AddRange(new Control[] { heading, subtitle, _avatar, _avatarInitials, choose, hint, roleLabel, _role, _save, _status });
        root.Controls.Add(card);
        Controls.Add(root);
        Resize += (_, _) => { card.Width = Math.Max(560, Math.Min(760, ClientSize.Width - 4)); };
    }

    private static void AddField(Control parent, string caption, TextBox box, int x, int y, int width)
    {
        var label = new Label { Text = caption, Location = new Point(x, y), AutoSize = true, ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F) };
        box.Location = new Point(x, y + 25); box.Size = new Size(width, 36); box.Font = new Font("Segoe UI", 10); box.BorderStyle = BorderStyle.FixedSingle;
        parent.Controls.Add(label); parent.Controls.Add(box);
    }

    private static Button MakeButton(string text, int width, int height) => new()
    {
        Text = text, Size = new Size(width, height), FlatStyle = FlatStyle.Flat,
        BackColor = Palette.AccentLight, ForeColor = Palette.Accent,
        Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand,
        UseVisualStyleBackColor = false
    };

    private async Task LoadProfileAsync()
    {
        try
        {
            var user = await _repository.GetProfileAsync(_initialUser.UserId);
            _name.Text = user.FullName; _email.Text = user.Email; _phone.Text = user.Phone ?? "";
            _role.Text = user.RoleDisplayName; _savedAvatarPath = user.AvatarPath;
            SetAvatarPreview(_savedAvatarPath);
        }
        catch (Exception ex) { _status.Text = "Не удалось загрузить профиль: " + ex.Message; _status.ForeColor = Color.Firebrick; }
    }

    private void ChooseAvatar()
    {
        using var dialog = new OpenFileDialog { Title = "Выберите фотографию профиля", Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var test = Image.FromFile(dialog.FileName);
            _selectedAvatarPath = dialog.FileName;
            SetAvatarPreview(_selectedAvatarPath);
            _status.Text = "Фото выбрано. Нажмите «Сохранить изменения»."; _status.ForeColor = Palette.Muted;
        }
        catch { MessageBox.Show(this, "Не удалось открыть это изображение.", "Фото профиля", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private async Task SaveProfileAsync()
    {
        _save.Enabled = false; _status.Text = "Сохранение..."; _status.ForeColor = Palette.Muted;
        string? newAvatarPath = _savedAvatarPath;
        try
        {
            if (!string.IsNullOrWhiteSpace(_selectedAvatarPath))
            {
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentHome", "Avatars");
                Directory.CreateDirectory(directory);
                string extension = Path.GetExtension(_selectedAvatarPath).ToLowerInvariant();
                string destination = Path.Combine(directory, $"user_{_initialUser.UserId}{extension}");
                File.Copy(_selectedAvatarPath, destination, true);
                newAvatarPath = destination;
            }
            await _repository.UpdateProfileAsync(_initialUser.UserId, _name.Text, _phone.Text, newAvatarPath);
            var updated = await _repository.GetProfileAsync(_initialUser.UserId);
            _savedAvatarPath = updated.AvatarPath; _selectedAvatarPath = null;
            ProfileUpdated?.Invoke(updated);
            _status.Text = "Изменения успешно сохранены."; _status.ForeColor = Palette.Accent;
        }
        catch (Exception ex) { _status.Text = ex.Message; _status.ForeColor = Color.Firebrick; }
        finally { _save.Enabled = true; }
    }

    private void SetAvatarPreview(string? path)
    {
        Image? image = null;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try { using var source = Image.FromFile(path); image = new Bitmap(source); } catch { }
        }
        var old = _avatar.Image; _avatar.Image = image; old?.Dispose();
        _avatar.Visible = image != null; _avatarInitials.Visible = image == null;
        _avatarInitials.Text = string.IsNullOrWhiteSpace(_name.Text) ? _initialUser.Initials : MakeInitials(_name.Text);
    }

    private static string MakeInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 ? (parts[0][..1] + parts[^1][..1]).ToUpperInvariant() : (parts.FirstOrDefault() ?? "?")[..1].ToUpperInvariant();
    }
}
