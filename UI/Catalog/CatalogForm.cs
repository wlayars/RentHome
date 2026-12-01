using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Catalog;

public sealed class CatalogForm : UserControl
{
    private readonly CurrentUser? _user;
    private readonly bool _favoritesOnly;
    private readonly PropertyRepository _properties = new();
    private readonly FavoritesRepository _favorites = new();
    private readonly TextBox _search = new();
    private readonly ComboBox _city = new();
    private readonly ComboBox _rooms = new();
    private readonly ComboBox _sort = new();
    private readonly TextBox _minPrice = new();
    private readonly TextBox _maxPrice = new();
    private readonly FlowLayoutPanel _cards = new();
    private readonly Label _resultCount = new();
    private readonly Label _emptyState = new();
    private readonly Button _applyButton = new();
    private readonly Button _resetButton = new();
    private readonly Label _status = new();
    private bool _loading;

    public CatalogForm(CurrentUser? user, bool favoritesOnly = false)
    {
        _user = user;
        _favoritesOnly = favoritesOnly;
        Dock = DockStyle.Fill;
        BackColor = Palette.Background;
        BuildInterface();
        Load += async (_, _) => await LoadCatalogAsync();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = Palette.Background, Padding = Padding.Empty, Margin = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var heading = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Background };
        heading.Controls.Add(new Label
        {
            Text = _favoritesOnly ? "Сохранённые варианты" : "Подберите жильё для поездки",
            Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Palette.Text,
            AutoSize = true, Location = new Point(0, 3)
        });
        _resultCount.Text = "Загрузка предложений...";
        _resultCount.ForeColor = Palette.Muted;
        _resultCount.Font = new Font("Segoe UI", 9);
        _resultCount.AutoSize = true;
        _resultCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        heading.Controls.Add(_resultCount);
        heading.Resize += (_, _) => _resultCount.Location = new Point(Math.Max(0, heading.ClientSize.Width - _resultCount.Width), 13);
        root.Controls.Add(heading, 0, 0);

        var filters = new Panel
        {
            Dock = DockStyle.Top, Height = 142, BackColor = Palette.Surface,
            Padding = new Padding(16), Margin = new Padding(0, 8, 0, 16)
        };
        filters.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, filters.Width - 1, filters.Height - 1);
        };
        ConfigureInput(_search, "Название, город или адрес", 300);
        ConfigureInput(_minPrice, "От, ₽", 105);
        ConfigureInput(_maxPrice, "До, ₽", 105);
        ConfigureCombo(_city, 160);
        ConfigureCombo(_rooms, 125);
        ConfigureCombo(_sort, 175);
        _rooms.Items.AddRange(new object[] { "Любое число комнат", "1", "2", "3", "4", "5+" });
        _rooms.SelectedIndex = 0;
        _sort.Items.AddRange(new object[] { "Сначала новые", "Сначала дешевле", "Сначала дороже", "Больше комнат" });
        _sort.SelectedIndex = 0;

        _applyButton.Text = "Найти жильё";
        StyleButton(_applyButton, Palette.Accent, Color.White, 126);
        _resetButton.Text = "Сбросить";
        StyleButton(_resetButton, Palette.AccentLight, Palette.Accent, 100);
        _applyButton.Click += async (_, _) => await LoadCatalogAsync();
        _resetButton.Click += async (_, _) =>
        {
            _search.Clear(); _minPrice.Clear(); _maxPrice.Clear();
            _city.SelectedIndex = _city.Items.Count > 0 ? 0 : -1;
            _rooms.SelectedIndex = 0; _sort.SelectedIndex = 0;
            await LoadCatalogAsync();
        };
        _search.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await LoadCatalogAsync(); } };

        var row1 = new FlowLayoutPanel { Location = new Point(16, 14), Size = new Size(1100, 40), WrapContents = false, BackColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        _search.Width = 300; row1.Controls.Add(_search);
        _city.Width = 160; row1.Controls.Add(_city);
        _rooms.Width = 145; row1.Controls.Add(_rooms);
        _sort.Width = 185; row1.Controls.Add(_sort);
        var row2 = new FlowLayoutPanel { Location = new Point(16, 66), Size = new Size(1100, 40), WrapContents = false, BackColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        row2.Controls.Add(new Label { Text = "Цена за ночь:", Width = 105, Height = 34, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Palette.Muted });
        _minPrice.Width = 105; row2.Controls.Add(_minPrice);
        row2.Controls.Add(new Label { Text = "—", Width = 20, Height = 34, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Palette.Muted });
        _maxPrice.Width = 105; row2.Controls.Add(_maxPrice);
        row2.Controls.Add(_applyButton); row2.Controls.Add(_resetButton);
        filters.Controls.Add(row1); filters.Controls.Add(row2);
        filters.Resize += (_, _) => { row1.Width = filters.ClientSize.Width - 32; row2.Width = filters.ClientSize.Width - 32; };
        root.Controls.Add(filters, 0, 1);

        var resultsHost = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Background };
        _cards.Dock = DockStyle.Fill;
        _cards.AutoScroll = true;
        _cards.WrapContents = true;
        _cards.FlowDirection = FlowDirection.LeftToRight;
        _cards.Padding = new Padding(0, 0, 8, 12);
        _cards.BackColor = Palette.Background;
        _emptyState.Text = "По заданным условиям ничего не найдено";
        _emptyState.Dock = DockStyle.Top;
        _emptyState.Height = 100;
        _emptyState.TextAlign = ContentAlignment.MiddleCenter;
        _emptyState.ForeColor = Palette.Muted;
        _emptyState.Font = new Font("Segoe UI", 11);
        _emptyState.Visible = false;
        _status.Dock = DockStyle.Bottom;
        _status.Height = 26;
        _status.ForeColor = Palette.Muted;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        resultsHost.Controls.Add(_cards);
        resultsHost.Controls.Add(_emptyState);
        resultsHost.Controls.Add(_status);
        root.Controls.Add(resultsHost, 0, 2);
        root.SetRowSpan(filters, 1);
    }

    private static void ConfigureInput(TextBox input, string placeholder, int width)
    {
        input.Width = width; input.Height = 34; input.Font = new Font("Segoe UI", 9.5F);
        input.BorderStyle = BorderStyle.FixedSingle; input.Margin = new Padding(0, 0, 10, 0);
        input.PlaceholderText = placeholder;
    }

    private static void ConfigureCombo(ComboBox combo, int width)
    {
        combo.Width = width; combo.Height = 34; combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.Font = new Font("Segoe UI", 9.2F); combo.Margin = new Padding(0, 0, 10, 0);
    }

    private static void StyleButton(Button button, Color background, Color foreground, int width)
    {
        button.Size = new Size(width, 34); button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0; button.BackColor = background;
        button.ForeColor = foreground; button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        button.Cursor = Cursors.Hand; button.UseVisualStyleBackColor = false;
        button.Margin = new Padding(0, 0, 8, 0);
    }

    private async Task LoadCatalogAsync()
    {
        if (_loading) return;
        _loading = true;
        _applyButton.Enabled = _resetButton.Enabled = false;
        _status.Text = "Загружаем объявления из RentHomeDb...";
        try
        {
            if (_favoritesOnly && _user?.Role != "Tenant" && _user?.Role != "Admin")
            {
                RenderCards(Array.Empty<PropertyListing>(), new HashSet<int>());
                _resultCount.Text = "Требуется вход";
                _status.Text = "Войдите как арендатор, чтобы просматривать избранное.";
                return;
            }

            if (_city.Items.Count == 0)
            {
                _city.Items.Add("Все города");
                foreach (string city in await _properties.GetCitiesAsync()) _city.Items.Add(city);
                _city.SelectedIndex = 0;
            }

            decimal? min = ParsePrice(_minPrice.Text, "Минимальная цена");
            decimal? max = ParsePrice(_maxPrice.Text, "Максимальная цена");
            if (min.HasValue && max.HasValue && min.Value > max.Value)
            {
                MessageBox.Show("Минимальная цена не может быть больше максимальной.", "Проверьте фильтр", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int? rooms = _rooms.SelectedIndex switch
            {
                1 => 1, 2 => 2, 3 => 3, 4 => 4, 5 => 5, _ => null
            };
            string sort = _sort.SelectedIndex switch { 1 => "price_asc", 2 => "price_desc", 3 => "rooms", _ => "newest" };
            var list = await _properties.SearchAsync(new PropertyCatalogFilter
            {
                SearchText = _search.Text,
                City = _city.SelectedItem?.ToString(),
                MinPrice = min, MaxPrice = max, Rooms = rooms, SortBy = sort
            });

            HashSet<int> favoriteIds = new();
            if (_user?.Role == "Tenant" || _user?.Role == "Admin")
                favoriteIds = await _favorites.GetPropertyIdsAsync(_user.UserId);
            if (_favoritesOnly)
            {
                list = list.Where(p => favoriteIds.Contains(p.PropertyId)).ToList();
            }
            RenderCards(list, favoriteIds);
            _resultCount.Text = $"Найдено: {list.Count}";
            _status.Text = list.Count == 0 ? "Попробуйте изменить параметры поиска." : "Показаны опубликованные объявления, прошедшие модерацию.";
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "Проверьте фильтры", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            _cards.Controls.Clear();
            _emptyState.Visible = true;
            _emptyState.Text = "Не удалось загрузить каталог. Проверьте подключение к базе данных.";
            _resultCount.Text = "Ошибка загрузки";
            _status.Text = ex.Message;
        }
        finally
        {
            _loading = false;
            _applyButton.Enabled = _resetButton.Enabled = true;
        }
    }

    private static decimal? ParsePrice(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!decimal.TryParse(value.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out decimal result) || result < 0)
            throw new FormatException($"Поле «{fieldName}» должно содержать неотрицательное число.");
        return result;
    }

    private void RenderCards(IReadOnlyList<PropertyListing> properties, HashSet<int> favoriteIds)
    {
        _cards.SuspendLayout();
        _cards.Controls.Clear();
        _emptyState.Visible = properties.Count == 0;
        foreach (var property in properties)
            _cards.Controls.Add(CreatePropertyCard(property, favoriteIds.Contains(property.PropertyId)));
        _cards.ResumeLayout();
    }

    private Control CreatePropertyCard(PropertyListing property, bool isFavorite)
    {
        var card = new Panel
        {
            Size = new Size(300, 326), BackColor = Palette.Surface,
            Margin = new Padding(0, 0, 16, 16)
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var photo = new PictureBox
        {
            Location = new Point(1, 1), Size = new Size(298, 156),
            BackColor = Color.FromArgb(229, 235, 234), SizeMode = PictureBoxSizeMode.Zoom
        };
        LoadPhoto(photo, property.MainPhotoPath);
        var city = new Label
        {
            Text = property.City, Location = new Point(16, 169), AutoSize = true,
            ForeColor = Palette.Accent, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
        };
        var title = new Label
        {
            Text = property.Title, Location = new Point(16, 191), Size = new Size(260, 40),
            ForeColor = Palette.Text, Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoEllipsis = true
        };
        var facts = new Label
        {
            Text = $"{property.Rooms} комн.   ·   до {property.Guests} гостей",
            Location = new Point(16, 234), Size = new Size(265, 20),
            ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F)
        };
        var price = new Label
        {
            Text = $"{property.PricePerNight:N0} ₽", Location = new Point(16, 261),
            AutoSize = true, ForeColor = Palette.Text, Font = new Font("Segoe UI", 13, FontStyle.Bold)
        };
        var perNight = new Label
        {
            Text = "/ ночь", Location = new Point(112, 266), AutoSize = true,
            ForeColor = Palette.Muted, Font = new Font("Segoe UI", 8.5F)
        };
        var details = new Button { Text = "Подробнее", Location = new Point(16, 292), Size = new Size(174, 28) };
        StyleButton(details, Palette.Accent, Color.White, 174);
        details.Location = new Point(16, 291);
        details.Click += (_, _) => OpenDetails(property.PropertyId);
        var favorite = new Button
        {
            Text = isFavorite ? "♥" : "♡", Location = new Point(238, 289), Size = new Size(44, 32),
            FlatStyle = FlatStyle.Flat, BackColor = Palette.AccentLight,
            ForeColor = isFavorite ? Color.Firebrick : Palette.Accent,
            Font = new Font("Segoe UI Symbol", 16), Cursor = Cursors.Hand,
            Enabled = _user?.Role == "Tenant" || _user?.Role == "Admin"
        };
        favorite.FlatAppearance.BorderSize = 0;
        favorite.Click += async (_, _) => await ToggleFavoriteAsync(property.PropertyId, favorite);
        card.Controls.AddRange(new Control[] { photo, city, title, facts, price, perNight, details, favorite });
        return card;
    }

    private static void LoadPhoto(PictureBox picture, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            picture.Image = null;
            return;
        }
        try
        {
            string fullPath = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
            if (!File.Exists(fullPath)) return;
            using var source = Image.FromFile(fullPath);
            picture.Image = new Bitmap(source);
        }
        catch { picture.Image = null; }
    }

    private async Task ToggleFavoriteAsync(int propertyId, Button button)
    {
        if (_user == null || (_user.Role != "Tenant" && _user.Role != "Admin"))
        {
            MessageBox.Show("Войдите как арендатор, чтобы добавлять жильё в избранное.", "Нужна авторизация", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        button.Enabled = false;
        try
        {
            bool added = await _favorites.ToggleAsync(_user.UserId, propertyId);
            button.Text = added ? "♥" : "♡";
            button.ForeColor = added ? Color.Firebrick : Palette.Accent;
            if (_favoritesOnly && !added) await LoadCatalogAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось изменить избранное: " + ex.Message, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { button.Enabled = true; }
    }

    private void OpenDetails(int propertyId)
    {
        using var dialog = new PropertyDetailsForm(propertyId, _user);
        dialog.ShowDialog(FindForm());
    }
}
