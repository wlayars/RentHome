using RentHome.Data;
using RentHome.Auth;
using RentHome.UI;
using RentHome.UI.Catalog;
using RentHome.UI.Bookings;
using RentHome.UI.Landlord;
using RentHome.UI.Admin;
using RentHome.UI.Profile;
using RentHome.UI.Messages;
using RentHome.UI.Notifications;
using RentHome.UI.Reviews;
using RentHome.Repositories;
using RentHome.Models;
using System.Drawing.Drawing2D;

namespace RentHome;

public sealed class MainForm : Form
{
    private const int SidebarWidth = 236;
    private readonly Panel _sidebar = new();
    private readonly Panel _content = new();
    private readonly Label _pageTitle = new();
    private readonly List<Button> _navButtons = new();
    private Button? _signInButton;
    private Button? _databaseButton;
    private Panel? _dashboard;
    private Label? _accountNameLabel;
    private Label? _accountRoleLabel;
    private Label? _accountAvatarLabel;
    private CurrentUser? _currentUser;
    private readonly OverviewRepository _overviewRepository = new();

    public MainForm()
    {
        Text = "RentHome — аренда жилья";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1050, 700);
        Size = new Size(1440, 900);
        BackColor = Palette.Background;
        Font = new Font("Segoe UI", 9.5F);
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildLayout();
        ShowDashboard();
        SetCurrentUser(null);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Palette.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SidebarWidth));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        BuildSidebar();
        BuildMainArea();
        root.Controls.Add(_sidebar, 0, 0);
        root.Controls.Add(BuildWorkspace(), 1, 0);
    }

    private void BuildSidebar()
    {
        _sidebar.Dock = DockStyle.Fill;
        _sidebar.BackColor = Palette.Sidebar;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Palette.Sidebar
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        _sidebar.Controls.Add(layout);

        var brand = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Sidebar };
        var logo = new Label
        {
            Text = "⌂", Font = new Font("Segoe UI Symbol", 31, FontStyle.Bold),
            ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(18, 24, 48, 54)
        };
        var brandName = new Label
        {
            Text = "RentHome", Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.White, AutoSize = false,
            Bounds = new Rectangle(70, 29, 150, 29)
        };
        var brandCaption = new Label
        {
            Text = "ПРОСТРАНСТВО ДЛЯ ЖИЗНИ", Font = new Font("Segoe UI", 6.8F, FontStyle.Bold),
            ForeColor = Palette.SidebarMuted, AutoSize = true,
            Location = new Point(72, 61)
        };
        brand.Controls.AddRange(new Control[] { logo, brandName, brandCaption });

        var menu = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = Padding.Empty, Padding = new Padding(12, 8, 12, 8),
            BackColor = Palette.Sidebar
        };
        menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        menu.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        menu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var menuTitle = new Label
        {
            Text = "МЕНЮ", Dock = DockStyle.Fill,
            ForeColor = Palette.SidebarMuted, Font = new Font("Segoe UI", 8, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0)
        };
        var navList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true,
            BackColor = Palette.Sidebar, Padding = Padding.Empty, Margin = Padding.Empty
        };
        string[] pages = { "Обзор", "Каталог жилья", "Избранное", "Мои бронирования", "Мои объекты", "Сообщения", "Уведомления", "Отзывы", "Профиль", "Панель администратора" };
        foreach (string page in pages)
        {
            Button button = CreateNavButton(page);
            navList.Controls.Add(button);
            _navButtons.Add(button);
        }
        menu.Controls.Add(menuTitle, 0, 0);
        menu.Controls.Add(navList, 0, 1);

        var rolePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(31, 43, 57) };
        var avatar = new Label
        {
            Text = "Г", TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.White,
            BackColor = Palette.Accent, Bounds = new Rectangle(18, 23, 40, 40)
        };
        _accountAvatarLabel = avatar;
        _accountNameLabel = new Label
        {
            Text = "Гость", ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Bounds = new Rectangle(70, 20, 145, 22)
        };
        _accountRoleLabel = new Label
        {
            Text = "Режим просмотра", ForeColor = Palette.SidebarMuted,
            Font = new Font("Segoe UI", 8.5F), Bounds = new Rectangle(70, 43, 150, 20)
        };
        rolePanel.Controls.AddRange(new Control[] { avatar, _accountNameLabel, _accountRoleLabel });

        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(menu, 0, 1);
        layout.Controls.Add(rolePanel, 0, 2);
    }

    private Control BuildWorkspace()
    {
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = Padding.Empty, Padding = Padding.Empty,
            BackColor = Palette.Background
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var topbar = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Padding = new Padding(30, 0, 28, 0) };
        var breadcrumb = new Label
        {
            Text = "RENTHOME  /  ЛИЧНОЕ ПРОСТРАНСТВО", ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true,
            Location = new Point(30, 14)
        };
        _pageTitle.Text = "Обзор";
        _pageTitle.Font = new Font("Segoe UI", 17, FontStyle.Bold);
        _pageTitle.ForeColor = Palette.Text;
        _pageTitle.AutoSize = true;
        _pageTitle.Location = new Point(28, 35);
        _signInButton = CreateTopButton("Войти", Palette.Accent, Color.White, 104);
        _databaseButton = CreateTopButton("Проверить БД", Palette.AccentLight, Palette.Accent, 126);
        _signInButton.Click += (_, _) => OpenAuthentication();
        _databaseButton.Click += CheckDatabaseAsync;
        topbar.Controls.AddRange(new Control[] { breadcrumb, _pageTitle, _databaseButton, _signInButton });
        topbar.Resize += (_, _) => PositionTopButtons(topbar);
        PositionTopButtons(topbar);

        _content.Dock = DockStyle.Fill;
        _content.AutoScroll = true;
        _content.BackColor = Palette.Background;
        _content.Padding = new Padding(28, 24, 28, 28);
        workspace.Controls.Add(topbar, 0, 0);
        workspace.Controls.Add(_content, 0, 1);
        return workspace;
    }

    private void BuildMainArea() { }

    private static Button CreateTopButton(string text, Color background, Color foreground, int width)
    {
        var button = new Button
        {
            Text = text, Size = new Size(width, 38), FlatStyle = FlatStyle.Flat,
            BackColor = background, ForeColor = foreground,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(background, 0.08F);
        return button;
    }

    private void PositionTopButtons(Panel topbar)
    {
        if (_signInButton == null || _databaseButton == null) return;
        _signInButton.Location = new Point(Math.Max(12, topbar.ClientSize.Width - 28 - _signInButton.Width), 22);
        _databaseButton.Location = new Point(Math.Max(12, _signInButton.Left - 12 - _databaseButton.Width), 22);
    }

    private async void CheckDatabaseAsync(object? sender, EventArgs e)
    {
        if (_databaseButton == null) return;
        _databaseButton.Enabled = false;
        _databaseButton.Text = "Проверка...";
        try
        {
            bool connected = await DbConnectionFactory.TestConnectionAsync();
            MessageBox.Show(connected ? "Подключение успешно! База данных RentHomeDb доступна." : "SQL Server ответил, но текущая база данных не RentHomeDb. Проверьте строку подключения.",
                "Проверка базы данных", MessageBoxButtons.OK, connected ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось подключиться к базе данных. Проверьте SQL Server, базу RentHomeDb и строку подключения.\n\nПодробности: " + ex.Message,
                "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _databaseButton.Enabled = true;
            _databaseButton.Text = "Проверить БД";
        }
    }

    private void OpenAuthentication()
    {
        if (_currentUser != null)
        {
            var answer = MessageBox.Show("Выйти из аккаунта?", "RentHome",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer == DialogResult.Yes) SetCurrentUser(null);
            return;
        }

        using var dialog = new AuthForm();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.AuthenticatedUser != null)
            SetCurrentUser(dialog.AuthenticatedUser);
    }

    private void SetCurrentUser(CurrentUser? user)
    {
        _currentUser = user;
        bool signedIn = user != null;

        if (_accountNameLabel != null) _accountNameLabel.Text = user?.FullName ?? "Гость";
        if (_accountRoleLabel != null) _accountRoleLabel.Text = user?.RoleDisplayName ?? "Режим просмотра";
        if (_accountAvatarLabel != null)
        {
            _accountAvatarLabel.Text = user?.Initials ?? "Г";
            _accountAvatarLabel.BackgroundImage?.Dispose();
            _accountAvatarLabel.BackgroundImage = null;
            if (!string.IsNullOrWhiteSpace(user?.AvatarPath) && File.Exists(user.AvatarPath))
            {
                try
                {
                    using var source = Image.FromFile(user.AvatarPath);
                    _accountAvatarLabel.BackgroundImage = new Bitmap(source);
                    _accountAvatarLabel.BackgroundImageLayout = ImageLayout.Zoom;
                    _accountAvatarLabel.Text = string.Empty;
                }
                catch { _accountAvatarLabel.Text = user.Initials; }
            }
        }
        if (_signInButton != null) _signInButton.Text = signedIn ? "Выйти" : "Войти";

        foreach (var button in _navButtons)
        {
            string page = (string)button.Tag!;
            button.Visible = page switch
            {
                "Обзор" or "Каталог жилья" => true,
                "Избранное" or "Мои бронирования" => user?.Role == "Tenant" || user?.Role == "Admin",
                "Профиль" => signedIn,
                "Мои объекты" => user?.Role == "Landlord" || user?.Role == "Admin",
                "Сообщения" or "Уведомления" or "Отзывы" => user?.Role is "Tenant" or "Landlord" or "Admin",
                "Панель администратора" => user?.Role == "Admin",
                _ => false
            };
        }

        if (!signedIn) Navigate("Обзор");
        else Navigate(user!.Role == "Admin" ? "Панель администратора" :
                      user.Role == "Landlord" ? "Мои объекты" : "Обзор");
    }

    private Button CreateNavButton(string text)
    {
        var button = new Button
        {
            Text = "  " + GetNavIcon(text) + "     " + text,
            TextAlign = ContentAlignment.MiddleLeft,
            Size = new Size(204, 42), FlatStyle = FlatStyle.Flat,
            BackColor = Palette.Sidebar, ForeColor = Palette.SidebarMuted,
            Font = new Font("Segoe UI", 9.5F), Cursor = Cursors.Hand,
            Tag = text, Margin = new Padding(0, 0, 0, 6),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 53, 69);
        button.Click += (_, _) => Navigate(text);
        return button;
    }

    private static string GetNavIcon(string page) => page switch
    {
        "Обзор" => "▦", "Каталог жилья" => "⌂", "Избранное" => "♡",
        "Мои бронирования" => "▣", "Мои объекты" => "⌂", "Сообщения" => "✉", "Уведомления" => "♢", "Отзывы" => "☆", "Профиль" => "◉", "Панель администратора" => "⚙", _ => "•"
    };

    private void Navigate(string page)
    {
        _pageTitle.Text = page;
        UpdateNavSelection(page);
        if (page == "Обзор") ShowDashboard();
        else if (page == "Каталог жилья") ShowCatalog();
        else if (page == "Избранное") ShowCatalog(favoritesOnly: true);
        else if (page == "Мои бронирования" && _currentUser != null) ShowBookings();
        else if (page == "Мои объекты" && _currentUser != null) ShowLandlord();
        else if (page == "Панель администратора" && _currentUser?.Role == "Admin") ShowAdmin();
        else if (page == "Профиль" && _currentUser != null) ShowProfile();
        else if (page == "Сообщения" && _currentUser != null) ShowMessages();
        else if (page == "Уведомления" && _currentUser != null) ShowNotifications();
        else if (page == "Отзывы" && _currentUser != null) ShowReviews();
        else ShowComingSoon(page);
    }

    private void ShowCatalog(bool favoritesOnly = false)
    {
        _content.SuspendLayout();
        _content.Controls.Clear();
        var catalog = new CatalogForm(_currentUser, favoritesOnly)
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        _content.Controls.Add(catalog);
        _content.ResumeLayout();
    }

    private void ShowDashboard()
    {
        _content.SuspendLayout();
        _content.Controls.Clear();
        _dashboard = new Panel { Dock = DockStyle.Top, Height = 530, BackColor = Palette.Background, Margin = Padding.Empty };
        _dashboard.Resize += (_, _) => LayoutDashboard();

        var hero = new Panel { BackColor = Palette.Sidebar, Height = 176 };
        hero.Paint += (_, e) =>
        {
            using var brush = new LinearGradientBrush(hero.ClientRectangle, Color.FromArgb(35, 73, 80), Color.FromArgb(28, 42, 58), 0F);
            e.Graphics.FillRectangle(brush, hero.ClientRectangle);
        };
        var heroTitle = new Label
        {
            Text = "Найдите место,\nкоторое станет домом", ForeColor = Color.White,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            Location = new Point(30, 25), Size = new Size(560, 76),
            BackColor = Color.Transparent, AutoEllipsis = false
        };
        var heroText = new Label
        {
            Text = "Удобная аренда квартир и домов — от поиска до заселения.",
            ForeColor = Color.FromArgb(213, 225, 229), Font = new Font("Segoe UI", 9.5F),
            Location = new Point(32, 119), Size = new Size(620, 22), BackColor = Color.Transparent
        };
        var explore = new Button
        {
            Text = "Перейти в каталог  →", Size = new Size(205, 44),
            BackColor = Color.White, ForeColor = Palette.Accent, FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        explore.FlatAppearance.BorderSize = 0;
        explore.Click += (_, _) => Navigate("Каталог жилья");
        hero.Controls.AddRange(new Control[] { heroTitle, heroText, explore });

        var stats = new TableLayoutPanel
        {
            Height = 106, ColumnCount = 3, RowCount = 1,
            BackColor = Palette.Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        for (int i = 0; i < 3; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333F));
        stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        stats.Controls.Add(CreateStatCard("Объявления", "—", "Доступно для просмотра", "⌂"), 0, 0);
        stats.Controls.Add(CreateStatCard("Бронирования", "—", "Всего в системе", "▣"), 1, 0);
        stats.Controls.Add(CreateStatCard("Избранное", "—", "Сохранённые варианты", "♡"), 2, 0);

        var sectionTitle = new Label
        {
            Text = "Популярные варианты", Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = Palette.Text, AutoSize = true
        };
        var sectionDescription = new Label
        {
            Text = "Свежие объявления, прошедшие модерацию и доступные для просмотра.",
            Font = new Font("Segoe UI", 9.5F), ForeColor = Palette.Muted, AutoSize = true
        };
        var featured = new FlowLayoutPanel
        {
            Height = 300, BackColor = Palette.Background, AutoScroll = true,
            WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        _dashboard.Controls.AddRange(new Control[] { hero, stats, sectionTitle, sectionDescription, featured });
        _content.Controls.Add(_dashboard);
        LayoutDashboard();
        _content.ResumeLayout();
        UpdateNavSelection("Обзор");
        _ = LoadDashboardDataAsync(stats, featured);
    }

    private void LayoutDashboard()
    {
        if (_dashboard == null || _dashboard.Controls.Count < 5) return;
        int width = Math.Max(320, _content.ClientSize.Width - _content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
        var hero = _dashboard.Controls[0];
        var stats = (TableLayoutPanel)_dashboard.Controls[1];
        var sectionTitle = _dashboard.Controls[2];
        var sectionDescription = _dashboard.Controls[3];

        hero.Location = new Point(0, 0);
        hero.Size = new Size(width, 176);
        var explore = hero.Controls.OfType<Button>().First();
        explore.Location = new Point(Math.Max(24, width - explore.Width - 28), 66);

        stats.Location = new Point(0, 196);
        stats.Size = new Size(width, 106);
        int gap = 12;
        for (int i = 0; i < 3; i++)
        {
            var card = stats.GetControlFromPosition(i, 0);
            if (card == null) continue;
            card.Margin = new Padding(0, 0, i == 2 ? 0 : gap, 0);
        }

        sectionTitle.Location = new Point(0, 326);
        sectionDescription.Location = new Point(0, 356);
        var featured = _dashboard.Controls[4];
        featured.Location = new Point(0, 386);
        featured.Size = new Size(width, 300);
        _dashboard.Height = 710;
    }

    private Panel CreateStatCard(string title, string value, string note, string icon)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Surface, Margin = new Padding(0, 0, 12, 0) };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var iconLabel = new Label
        {
            Text = icon, Font = new Font("Segoe UI Symbol", 20), ForeColor = Palette.Accent,
            BackColor = Palette.AccentLight, TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(46, 46), Location = new Point(16, 29)
        };
        var titleLabel = new Label
        {
            Text = title, Font = new Font("Segoe UI", 9), ForeColor = Palette.Muted,
            Location = new Point(76, 13), AutoSize = true
        };
        var valueLabel = new Label
        {
            Text = value, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Palette.Text,
            Location = new Point(76, 31), AutoSize = true
        };
        var noteLabel = new Label
        {
            Text = note, Font = new Font("Segoe UI", 8), ForeColor = Palette.Muted,
            Location = new Point(76, 72), AutoSize = false, Size = new Size(190, 18), AutoEllipsis = true
        };
        card.Controls.AddRange(new Control[] { iconLabel, titleLabel, valueLabel, noteLabel });
        card.Tag = valueLabel;
        return card;
    }

    private async Task LoadDashboardDataAsync(TableLayoutPanel stats, FlowLayoutPanel featured)
    {
        try
        {
            var data = await _overviewRepository.GetOverviewAsync(_currentUser?.UserId);
            if (IsDisposed || stats.IsDisposed || featured.IsDisposed) return;
            SetStatValue(stats, 0, data.Properties.ToString());
            SetStatValue(stats, 1, data.Bookings.ToString());
            SetStatValue(stats, 2, data.Favorites.ToString());
            featured.SuspendLayout();
            featured.Controls.Clear();
            if (data.Featured.Count == 0)
            {
                featured.Controls.Add(new Label
                {
                    Text = "Пока нет опубликованных объявлений.\nОдобренные администратором объекты появятся здесь автоматически.",
                    BackColor = Palette.Surface, ForeColor = Palette.Muted,
                    Font = new Font("Segoe UI", 10), TextAlign = ContentAlignment.MiddleCenter,
                    Size = new Size(Math.Max(300, featured.ClientSize.Width - 24), 120), Margin = new Padding(0)
                });
            }
            else
            {
                foreach (var property in data.Featured)
                    featured.Controls.Add(CreateFeaturedCard(property));
            }
            featured.ResumeLayout();
        }
        catch (Exception ex)
        {
            if (IsDisposed || featured.IsDisposed) return;
            featured.Controls.Clear();
            featured.Controls.Add(new Label
            {
                Text = "Не удалось загрузить данные обзора.\n" + ex.Message,
                ForeColor = Color.Firebrick, Font = new Font("Segoe UI", 9),
                AutoSize = true, Padding = new Padding(12)
            });
        }
    }

    private static void SetStatValue(TableLayoutPanel stats, int index, string value)
    {
        if (stats.GetControlFromPosition(index, 0)?.Tag is Label label) label.Text = value;
    }

    private Control CreateFeaturedCard(PropertyListing property)
    {
        var card = new Panel
        {
            Size = new Size(300, 274), BackColor = Palette.Surface,
            Margin = new Padding(0, 0, 14, 14), Cursor = Cursors.Hand
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var photo = new PictureBox
        {
            Location = new Point(1, 1), Size = new Size(298, 132),
            BackColor = Color.FromArgb(229, 235, 234), SizeMode = PictureBoxSizeMode.Zoom
        };
        CatalogFormPhotoLoader.Load(photo, property.MainPhotoPath);
        var city = new Label
        {
            Text = property.City, Location = new Point(14, 143), AutoSize = true,
            ForeColor = Palette.Accent, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
        };
        var title = new Label
        {
            Text = property.Title, Location = new Point(14, 164), Size = new Size(270, 42),
            ForeColor = Palette.Text, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            AutoEllipsis = true
        };
        var details = new Label
        {
            Text = $"{property.Rooms} комн. · до {property.Guests} гостей",
            Location = new Point(14, 211), AutoSize = true,
            ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F)
        };
        var price = new Label
        {
            Text = $"{property.PricePerNight:N0} ₽ / ночь", Location = new Point(14, 237),
            AutoSize = true, ForeColor = Palette.Accent,
            Font = new Font("Segoe UI", 11, FontStyle.Bold)
        };
        card.Controls.AddRange(new Control[] { photo, city, title, details, price });
        void OpenDetails(object? sender, EventArgs e)
        {
            using var dialog = new PropertyDetailsForm(property.PropertyId, _currentUser);
            dialog.ShowDialog(this);
        }
        card.Click += OpenDetails;
        foreach (Control child in card.Controls) child.Click += OpenDetails;
        return card;
    }

    private void ShowLandlord()
    {
        if (_currentUser == null) return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new LandlordDashboardForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowAdmin()
    {
        if (_currentUser?.Role != "Admin") return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new AdminDashboardForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowMessages()
    {
        if (_currentUser == null) return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new MessagingForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowNotifications()
    {
        if (_currentUser == null) return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new NotificationsForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowReviews()
    {
        if (_currentUser == null) return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new ReviewsForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowProfile()
    {
        if (_currentUser == null) return;
        _content.SuspendLayout();
        _content.Controls.Clear();
        var profile = new ProfileForm(_currentUser) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        profile.ProfileUpdated += updated =>
        {
            _currentUser = updated;
            if (_accountNameLabel != null) _accountNameLabel.Text = updated.FullName;
            if (_accountRoleLabel != null) _accountRoleLabel.Text = updated.RoleDisplayName;
            if (_accountAvatarLabel != null)
            {
                _accountAvatarLabel.Text = updated.Initials;
                _accountAvatarLabel.BackgroundImage?.Dispose();
                _accountAvatarLabel.BackgroundImage = null;
                if (!string.IsNullOrWhiteSpace(updated.AvatarPath) && File.Exists(updated.AvatarPath))
                {
                    try { using var source = Image.FromFile(updated.AvatarPath); _accountAvatarLabel.BackgroundImage = new Bitmap(source); _accountAvatarLabel.BackgroundImageLayout = ImageLayout.Zoom; _accountAvatarLabel.Text = string.Empty; }
                    catch { }
                }
            }
        };
        _content.Controls.Add(profile);
        _content.ResumeLayout();
    }

    private void ShowBookings()
    {
        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(new MyBookingsForm(_currentUser!) { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _content.ResumeLayout();
    }

    private void ShowComingSoon(string page)
    {
        _content.SuspendLayout();
        _content.Controls.Clear();
        var panel = new Panel { Dock = DockStyle.Top, Height = 210, BackColor = Palette.Surface, Padding = new Padding(28), Margin = Padding.Empty };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        var title = new Label
        {
            Text = page, Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Palette.Text, Location = new Point(28, 28), AutoSize = true
        };
        var description = new Label
        {
            Text = "Этот раздел подготовлен для следующего этапа разработки.\nЗдесь появится функциональность RentHome и работа с базой данных.",
            Font = new Font("Segoe UI", 10), ForeColor = Palette.Muted,
            Location = new Point(30, 78), Size = new Size(700, 58)
        };
        panel.Controls.AddRange(new Control[] { title, description });
        _content.Controls.Add(panel);
        _content.ResumeLayout();
    }

    private void UpdateNavSelection(string page)
    {
        foreach (var button in _navButtons)
        {
            bool active = string.Equals((string?)button.Tag, page, StringComparison.Ordinal);
            button.BackColor = active ? Palette.Accent : Palette.Sidebar;
            button.ForeColor = active ? Color.White : Palette.SidebarMuted;
        }
    }
}
