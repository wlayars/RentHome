using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Gallery;

public sealed class PropertyGalleryManagerForm : Form
{
    private readonly int _propertyId;
    private readonly CurrentUser _user;
    private readonly PropertyGalleryRepository _repo = new();
    private readonly FlowLayoutPanel _items = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(14) };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 32, TextAlign = ContentAlignment.MiddleLeft };

    public PropertyGalleryManagerForm(int propertyId, CurrentUser user)
    {
        _propertyId = propertyId; _user = user;
        Text = "RentHome — галерея фотографий"; StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 520); Size = new Size(980, 680);
        BackColor = Palette.Background; Font = new Font("Segoe UI", 9.5F);
        var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Palette.Sidebar, Padding = new Padding(20, 12, 20, 8) };
        header.Controls.Add(new Label { Text = "Фотографии объекта", ForeColor = Color.White, Font = new Font("Segoe UI", 17, FontStyle.Bold), AutoSize = true, Location = new Point(20, 18) });
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(14, 8, 8, 4), WrapContents = false };
        bar.Controls.Add(MakeButton("＋ Добавить фото", AddPhotosAsync, true));
        bar.Controls.Add(MakeButton("Обновить", LoadPhotosAsync));
        Controls.Add(_items); Controls.Add(_status); Controls.Add(bar); Controls.Add(header);
        ThemeManager.Apply(this);
        Load += async (_, _) => await LoadPhotosAsync();
    }

    private Button MakeButton(string text, Func<Task> action, bool primary = false)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = primary ? Palette.Accent : Palette.Surface, ForeColor = primary ? Color.White : Palette.Text, Cursor = Cursors.Hand, Padding = new Padding(12, 0, 12, 0) };
        b.FlatAppearance.BorderColor = Palette.Border; b.Click += async (_, _) => await action(); return b;
    }

    private async Task LoadPhotosAsync()
    {
        try
        {
            _items.Controls.Clear(); var photos = await _repo.GetPhotosAsync(_propertyId);
            foreach (var photo in photos)
            {
                var card = new Panel { Width = 205, Height = 245, BackColor = Palette.Surface, Margin = new Padding(8), Padding = new Padding(8) };
                var image = new PictureBox { Dock = DockStyle.Top, Height = 150, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Palette.SurfaceElevated, Cursor = Cursors.Hand };
                GalleryImage.Load(image, photo.PhotoPath); image.DoubleClick += (_, _) => PhotoViewerForm.ShowPhoto(this, photos.Select(x => x.PhotoPath).ToList(), photos.ToList().FindIndex(x => x.PhotoId == photo.PhotoId));
                var caption = new Label { Dock = DockStyle.Top, Height = 26, Text = photo.SortOrder == 0 ? "Фото объекта" : "Дополнительное фото", ForeColor = Palette.Text, TextAlign = ContentAlignment.MiddleCenter };
                var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
                if (photo.SortOrder != 0) actions.Controls.Add(MakeSmall("Сделать главным", async () => { await _repo.SetMainPhotoAsync(_propertyId, _user.UserId, photo.PhotoPath); await LoadPhotosAsync(); }));
                actions.Controls.Add(MakeSmall("Удалить", async () =>
                {
                    if (MessageBox.Show("Удалить эту фотографию?", "RentHome", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    await _repo.DeletePhotoAsync(photo.PhotoId, _propertyId, _user.UserId);
                    await LoadPhotosAsync();
                }));
                card.Controls.Add(actions); card.Controls.Add(caption); card.Controls.Add(image); _items.Controls.Add(card);
            }
            _status.Text = $"Фотографий: {photos.Count}. Двойной щелчок по фото — просмотр.";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Галерея", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private Button MakeSmall(string text, Func<Task> action)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Palette.SurfaceElevated, ForeColor = Palette.Text, Font = new Font("Segoe UI", 8) };
        b.FlatAppearance.BorderColor = Palette.Border; b.Click += async (_, _) => { try { await action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Галерея"); } }; return b;
    }

    private async Task AddPhotosAsync()
    {
        using var dialog = new OpenFileDialog { Title = "Добавить фотографии жилья", Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.webp", Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var existing = await _repo.GetPhotosAsync(_propertyId);
            if (existing.Count + dialog.FileNames.Length > 20)
            {
                MessageBox.Show($"Для одного объявления можно хранить не более 20 фото. Сейчас: {existing.Count}.", "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentHome", "PropertyImages");
            Directory.CreateDirectory(folder);
            foreach (string source in dialog.FileNames)
            {
                string ext = Path.GetExtension(source).ToLowerInvariant();
                if (!new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp" }.Contains(ext)) continue;
                string target = Path.Combine(folder, Guid.NewGuid().ToString("N") + ext);
                File.Copy(source, target, false);
                await _repo.AddPhotoAsync(_propertyId, _user.UserId, target);
            }
            var all = await _repo.GetPhotosAsync(_propertyId);
            if (all.Count > 0 && all.All(x => x.SortOrder != 0)) await _repo.SetMainPhotoAsync(_propertyId, _user.UserId, all[0].PhotoPath);
            await LoadPhotosAsync();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось добавить фотографии: " + ex.Message, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
