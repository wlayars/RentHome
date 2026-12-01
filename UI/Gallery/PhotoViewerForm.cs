using RentHome.UI;

namespace RentHome.UI.Gallery;

public sealed class PhotoViewerForm : Form
{
    private readonly IReadOnlyList<string> _paths;
    private int _index;
    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(8, 12, 16) };
    private readonly Label _counter = new() { Dock = DockStyle.Bottom, Height = 34, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, BackColor = Color.FromArgb(18, 24, 30) };

    private PhotoViewerForm(IReadOnlyList<string> paths, int index)
    {
        _paths = paths; _index = Math.Clamp(index, 0, Math.Max(0, paths.Count - 1));
        Text = "RentHome — просмотр фотографий"; StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1050, 760); MinimumSize = new Size(640, 460); BackColor = Color.FromArgb(8, 12, 16);
        var bar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(18, 24, 30) };
        var prev = MakeButton("‹", () => MovePhoto(-1)); prev.Dock = DockStyle.Left;
        var next = MakeButton("›", () => MovePhoto(1)); next.Dock = DockStyle.Right;
        var full = MakeButton("На весь экран", ToggleFullscreen); full.Dock = DockStyle.Right; full.Width = 140;
        bar.Controls.Add(next); bar.Controls.Add(full); bar.Controls.Add(prev);
        Controls.Add(_picture); Controls.Add(_counter); Controls.Add(bar);
        _picture.DoubleClick += (_, _) => ToggleFullscreen();
        KeyPreview = true; KeyDown += (_, e) => { if (e.KeyCode == Keys.Right) MovePhoto(1); else if (e.KeyCode == Keys.Left) MovePhoto(-1); else if (e.KeyCode == Keys.Escape && FormBorderStyle == FormBorderStyle.None) ToggleFullscreen(); };
        ShowCurrent();
    }

    public static void ShowPhoto(IWin32Window owner, IReadOnlyList<string> paths, int index)
    { if (paths.Count == 0) return; using var form = new PhotoViewerForm(paths, index); form.ShowDialog(owner); }

    private Button MakeButton(string text, Action action)
    { var b = new Button { Text = text, ForeColor = Color.White, BackColor = Color.FromArgb(29, 43, 51), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 12, FontStyle.Bold), Width = 54 }; b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => action(); return b; }
    private void MovePhoto(int delta) { if (_paths.Count == 0) return; _index = (_index + delta + _paths.Count) % _paths.Count; ShowCurrent(); }
    private void ShowCurrent()
    {
        var old = _picture.Image; _picture.Image = null; old?.Dispose();
        GalleryImage.Load(_picture, _paths[_index]); _counter.Text = $"{_index + 1} / {_paths.Count}   ·   ← → для переключения   ·   двойной щелчок — полный экран";
    }
    private void ToggleFullscreen()
    {
        if (FormBorderStyle == FormBorderStyle.None) { FormBorderStyle = FormBorderStyle.Sizable; WindowState = FormWindowState.Normal; }
        else { FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Maximized; }
    }
}

internal static class GalleryImage
{
    public static void Load(PictureBox picture, string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            string full = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
            if (!File.Exists(full)) return;
            using var source = Image.FromFile(full); picture.Image = new Bitmap(source);
        }
        catch { picture.Image = null; }
    }
}
