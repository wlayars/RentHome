using System.Drawing;

namespace RentHome.UI;

/// <summary>Применяет тёмную тему к стандартным WinForms-контролам, включая динамически добавленные.</summary>
public static class ThemeManager
{
    private static readonly HashSet<Control> Hooked = new();

    public static void Apply(Control? root)
    {
        if (root is null || root.IsDisposed) return;
        ApplyOne(root);
        Hook(root);
        foreach (Control child in root.Controls)
            Apply(child);
    }

    private static void Hook(Control control)
    {
        if (Hooked.Add(control))
            control.ControlAdded += (_, e) => Apply(e.Control);
    }

    private static void ApplyOne(Control control)
    {
        Color oldBack = control.BackColor;
        Color oldFore = control.ForeColor;

        if (control is Form)
        {
            control.BackColor = Palette.Background;
            control.ForeColor = Palette.Text;
        }
        else if (control is Button button)
        {
            bool accent = IsAccent(oldBack);
            bool softAccent = IsAccentLight(oldBack);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Palette.Border;
            button.FlatAppearance.BorderSize = accent ? 0 : 1;
            button.BackColor = accent ? Palette.Accent : softAccent ? Palette.AccentLight : Palette.SurfaceElevated;
            button.ForeColor = accent ? Color.FromArgb(8, 25, 25) : softAccent ? Palette.Accent : Palette.Text;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.MouseOverBackColor = accent
                ? Color.FromArgb(67, 213, 194)
                : softAccent ? Color.FromArgb(33, 82, 80) : Color.FromArgb(43, 54, 66);
        }
        else if (control is TextBoxBase textBox)
        {
            textBox.BackColor = Palette.SurfaceElevated;
            textBox.ForeColor = Palette.Text;
            textBox.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (control is ComboBox combo)
        {
            combo.BackColor = Palette.SurfaceElevated;
            combo.ForeColor = Palette.Text;
            combo.FlatStyle = FlatStyle.Flat;
        }
        else if (control is ListBox list)
        {
            list.BackColor = Palette.SurfaceElevated;
            list.ForeColor = Palette.Text;
            list.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (control is DataGridView grid)
        {
            grid.BackgroundColor = Palette.Background;
            grid.GridColor = Palette.Border;
            grid.BorderStyle = BorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Palette.SurfaceElevated;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Palette.Text;
            grid.DefaultCellStyle.BackColor = Palette.Surface;
            grid.DefaultCellStyle.ForeColor = Palette.Text;
            grid.DefaultCellStyle.SelectionBackColor = Palette.AccentLight;
            grid.DefaultCellStyle.SelectionForeColor = Palette.Text;
            grid.RowHeadersDefaultCellStyle.BackColor = Palette.SurfaceElevated;
            grid.RowHeadersDefaultCellStyle.ForeColor = Palette.Muted;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Palette.SurfaceElevated;
        }
        else if (control is CheckBox || control is RadioButton)
        {
            control.ForeColor = Palette.Text;
            control.BackColor = Palette.Background;
        }
        else if (control is Label)
        {
            control.ForeColor = MapForeground(oldFore);
            if (IsLight(oldBack)) control.BackColor = Color.Transparent;
        }
        else if (control is Panel || control is TableLayoutPanel || control is FlowLayoutPanel || control is GroupBox || control is TabPage)
        {
            control.BackColor = MapBackground(oldBack);
            control.ForeColor = MapForeground(oldFore);
        }
        else if (control is PictureBox)
        {
            // Фото и миниатюры не перекрашиваем.
        }
        else
        {
            control.ForeColor = MapForeground(oldFore);
            if (IsLight(oldBack)) control.BackColor = Palette.Surface;
        }
    }

    private static Color MapBackground(Color color)
    {
        if (color == Color.Transparent) return Color.Transparent;
        if (IsAccent(color)) return Palette.Accent;
        if (IsAccentLight(color)) return Palette.AccentLight;
        if (IsLight(color)) return color.GetBrightness() > 0.94f ? Palette.Background : Palette.Surface;
        return color;
    }

    private static Color MapForeground(Color color)
    {
        if (IsAccent(color) || color == Palette.Gold || color.R > 150 && color.G < 100 && color.B < 100)
            return color == Palette.Accent ? Palette.Accent : color;
        if (IsLight(color)) return Palette.Text;
        if (color.R < 155 && color.G < 155 && color.B < 155) return Palette.Muted;
        return color;
    }

    private static bool IsLight(Color c) => c.GetBrightness() > 0.72f;
    private static bool IsAccent(Color c) => c.ToArgb() == Palette.Accent.ToArgb();
    private static bool IsAccentLight(Color c) => c.ToArgb() == Palette.AccentLight.ToArgb();
}
