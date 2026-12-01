using RentHome.Models;
using RentHome.Auth;
using RentHome.UI.Bookings;
using RentHome.Repositories;
using RentHome.UI;
using RentHome.UI.Messages;
using RentHome.UI.Gallery;

namespace RentHome.UI.Catalog;

public sealed class PropertyDetailsForm : Form
{
    private readonly int _propertyId;
    private readonly CurrentUser? _user;
    private readonly PropertyRepository _repository = new();
    private readonly Panel _body = new();

    public PropertyDetailsForm(int propertyId, CurrentUser? user)
    {
        _propertyId = propertyId;
        _user = user;
        Text = "RentHome — объект недвижимости";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(720, 620);
        Size = new Size(820, 760);
        BackColor = Palette.Background;
        Font = new Font("Segoe UI", 9.5F);

        var header = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Palette.Sidebar };
        header.Controls.Add(new Label
        {
            Text = "Информация об объекте", ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            Location = new Point(24, 17), AutoSize = true
        });
        _body.Dock = DockStyle.Fill;
        _body.AutoScroll = true;
        _body.Padding = new Padding(24);
        _body.BackColor = Palette.Background;
        Controls.Add(_body);
        Controls.Add(header);
        ThemeManager.Apply(this);
        Load += async (_, _) => await LoadDetailsAsync();
    }

    private async Task LoadDetailsAsync()
    {
        _body.Controls.Clear();
        var loading = new Label { Text = "Загружаем информацию...", Dock = DockStyle.Top, Height = 80, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Palette.Muted };
        _body.Controls.Add(loading);
        try
        {
            PropertyListing? property = await _repository.GetByIdAsync(_propertyId);
            if (property == null)
            {
                loading.Text = "Объявление больше недоступно или не прошло модерацию.";
                return;
            }
            _body.Controls.Clear();
            var content = new Panel { Dock = DockStyle.Top, Height = 1235, BackColor = Palette.Surface, Padding = new Padding(22) };
            content.Paint += (_, e) =>
            {
                using var pen = new Pen(Palette.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, content.Width - 1, content.Height - 1);
            };
            var galleryPhotos = await new PropertyGalleryRepository().GetPhotosAsync(property.PropertyId);
            var photoPaths = galleryPhotos.Select(x => x.PhotoPath).ToList();
            if (photoPaths.Count == 0 && !string.IsNullOrWhiteSpace(property.MainPhotoPath)) photoPaths.Add(property.MainPhotoPath);
            var photo = new PictureBox
            {
                Location = new Point(22, 22), Size = new Size(690, 300),
                BackColor = Palette.SurfaceElevated, SizeMode = PictureBoxSizeMode.Zoom,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Cursor = Cursors.Hand
            };
            CatalogFormPhotoLoader.Load(photo, photoPaths.FirstOrDefault() ?? property.MainPhotoPath);
            photo.DoubleClick += (_, _) => PhotoViewerForm.ShowPhoto(this, photoPaths, 0);
            var galleryHint = MakeLabel(photoPaths.Count == 0 ? "Фотографии не добавлены" : $"▣  Открыть фотогалерею · {photoPaths.Count} фото · двойной щелчок по изображению", 22, 326, 690, 24, 9, true, Palette.Accent);
            galleryHint.Cursor = Cursors.Hand;
            galleryHint.Click += (_, _) => PhotoViewerForm.ShowPhoto(this, photoPaths, 0);
            var city = MakeLabel(property.City, 22, 358, 650, 24, 10, true, Palette.Accent);
            var title = MakeLabel(property.Title, 22, 388, 680, 58, 19, true, Palette.Text);
            var address = MakeLabel("Адрес: " + property.Address, 22, 453, 680, 28, 9.5F, false, Palette.Muted);
            var price = MakeLabel($"{property.PricePerNight:N2} ₽ за ночь", 22, 493, 680, 36, 16, true, Palette.Accent);
            var facts = MakeLabel($"Комнат: {property.Rooms}     Максимум гостей: {property.Guests}", 22, 538, 680, 26, 10, true, Palette.Text);
            var owner = MakeLabel("Владелец: " + property.OwnerName, 22, 573, 680, 26, 9.5F, false, Palette.Muted);
            var ratingData = await new ReviewRepository().GetPropertyRatingAsync(property.PropertyId);
            var rating = MakeLabel(ratingData.Count == 0 ? "Рейтинг: пока нет оценок" : $"Рейтинг: {ratingData.Average:0.00}/5  ·  Отзывов: {ratingData.Count}", 22, 603, 680, 28, 11, true, Palette.Accent);
            var descriptionTitle = MakeLabel("Описание", 22, 643, 680, 25, 12, true, Palette.Text);
            var description = MakeLabel(string.IsNullOrWhiteSpace(property.Description) ? "Владелец пока не добавил описание." : property.Description,
                22, 673, 680, 110, 9.5F, false, Palette.Text);
            var amenitiesTitle = MakeLabel("Удобства", 22, 798, 680, 25, 12, true, Palette.Text);
            var amenities = MakeLabel(property.Amenities.Count == 0 ? "Не указаны" : string.Join("  ·  ", property.Amenities),
                22, 828, 680, 65, 9.5F, false, Palette.Muted);
            var book = new Button
            {
                Text = _user?.Role == "Tenant" ? "Забронировать жильё" : "Войдите как арендатор для бронирования",
                Location = new Point(22, 1143), Size = new Size(300, 46),
                BackColor = Palette.Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold), Enabled = _user?.Role == "Tenant"
            };
            book.FlatAppearance.BorderSize = 0;
            book.Click += (_, _) =>
            {
                using var dialog = new BookingForm(property, _user!);
                ThemeManager.Apply(dialog);
                if (dialog.ShowDialog(this) == DialogResult.OK) Close();
            };
            var message = new Button
            {
                Text = "Написать владельцу", Location = new Point(340, 1143), Size = new Size(250, 46),
                BackColor = Palette.AccentLight, ForeColor = Palette.Accent, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold), Enabled = _user is { Role: "Tenant" } && _user.UserId != property.OwnerId
            };
            message.FlatAppearance.BorderSize = 0;
            message.Click += (_, _) =>
            {
                if (_user == null) return;
                using var chatWindow = new Form
                {
                    Text = "RentHome — сообщения", StartPosition = FormStartPosition.CenterParent,
                    MinimumSize = new Size(900, 620), Size = new Size(1100, 720),
                    BackColor = Palette.Background, Font = new Font("Segoe UI", 9.5F)
                };
                chatWindow.Controls.Add(new MessagingForm(_user, property.PropertyId, property.OwnerId, property.OwnerName, property.Title) { Dock = DockStyle.Fill });
                ThemeManager.Apply(chatWindow);
                chatWindow.ShowDialog(this);
            };
            var reviewsTitle = MakeLabel("Отзывы", 22, 908, 680, 25, 12, true, Palette.Text);
            var reviewPreview = await new ReviewRepository().GetPropertyReviewsAsync(property.PropertyId);
            string reviewText = reviewPreview.Count == 0 ? "Пока нет отзывов. Будьте первым, кто оценит это жильё после завершённой аренды." :
                string.Join("\n\n", reviewPreview.Select(r => $"★ {r.Rating}/5 · {r.TenantName} · {r.CreatedAt.ToLocalTime():dd.MM.yyyy}\n{(string.IsNullOrWhiteSpace(r.ReviewText) ? "Без комментария" : r.ReviewText)}" + (string.IsNullOrWhiteSpace(r.OwnerReply) ? "" : $"\nОтвет владельца: {r.OwnerReply}")));
            var reviews = MakeLabel(reviewText, 22, 938, 690, 185, 9.5F, false, Palette.Text);
            reviews.AutoEllipsis = true;
            content.Controls.AddRange(new Control[] { photo, galleryHint, city, title, address, price, facts, owner, rating, descriptionTitle, description, amenitiesTitle, amenities, reviewsTitle, reviews, book, message });
            _body.Controls.Add(content);
        }
        catch (Exception ex)
        {
            _body.Controls.Clear();
            _body.Controls.Add(new Label
            {
                Text = "Не удалось загрузить карточку объекта.\n" + ex.Message,
                Dock = DockStyle.Top, Height = 100, ForeColor = Color.Firebrick,
                TextAlign = ContentAlignment.MiddleCenter
            });
        }
    }

    private static Label MakeLabel(string text, int x, int y, int width, int height,
        float fontSize, bool bold, Color color) => new()
    {
        Text = text, Location = new Point(x, y), Size = new Size(width, height),
        Font = new Font("Segoe UI", fontSize, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color, AutoEllipsis = false
    };
}

internal static class CatalogFormPhotoLoader
{
    public static void Load(PictureBox picture, string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            string fullPath = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
            if (!File.Exists(fullPath)) return;
            using var source = Image.FromFile(fullPath);
            picture.Image = new Bitmap(source);
        }
        catch { picture.Image = null; }
    }
}
