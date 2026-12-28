namespace NutrinSports.Admin;

internal static class AdminTheme
{
    private static readonly Color Background = Color.FromArgb(16, 16, 19);
    private static readonly Color Surface = Color.FromArgb(26, 26, 31);
    private static readonly Color Input = Color.FromArgb(37, 37, 43);
    private static readonly Color Border = Color.FromArgb(60, 60, 68);
    private static readonly Color Foreground = Color.FromArgb(243, 243, 245);
    private static readonly Color Muted = Color.FromArgb(173, 173, 183);
    private static readonly Color Yellow = Color.FromArgb(255, 207, 25);

    public static void Apply(Control control)
    {
        control.BackColor = Equals(control.Tag, "card") ? Surface : Equals(control.Tag, "input") ? Input : Background;
        control.ForeColor = Equals(control.Tag, "muted") ? Muted : Equals(control.Tag, "accent") ? Yellow : Foreground;
        switch (control)
        {
            case TabControl tabs:
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabs.SizeMode = TabSizeMode.Fixed;
                tabs.ItemSize = new Size(130, 42);
                tabs.DrawItem += DrawTab;
                break;
            case TabPage page:
                page.UseVisualStyleBackColor = false;
                page.BackColor = Background;
                break;
            case DataGridView grid:
                grid.BackgroundColor = Surface;
                grid.BorderStyle = BorderStyle.None;
                grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                grid.GridColor = Border;
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                grid.ColumnHeadersHeight = 38;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Input;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Yellow;
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Input;
                grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Yellow;
                grid.DefaultCellStyle.BackColor = Surface;
                grid.DefaultCellStyle.ForeColor = Foreground;
                grid.DefaultCellStyle.SelectionBackColor = Yellow;
                grid.DefaultCellStyle.SelectionForeColor = Background;
                grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(31, 31, 36);
                grid.RowTemplate.Height = 34;
                break;
            case Label label:
                label.BackColor = Color.Transparent;
                break;
            case Button button:
                bool link = Equals(button.Tag, "link");
                bool fieldAction = Equals(button.Tag, "field-action");
                bool primary = Equals(button.Tag, "primary") || button.Text.StartsWith("Save", StringComparison.OrdinalIgnoreCase) || button.Text.StartsWith("Update", StringComparison.OrdinalIgnoreCase);
                button.UseVisualStyleBackColor = false;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = primary ? Yellow : Border;
                if (link || fieldAction) button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(255, 221, 82) : Color.FromArgb(53, 53, 60);
                button.BackColor = primary ? Yellow : link ? Surface : Input;
                button.ForeColor = primary ? Background : link || fieldAction ? Muted : Foreground;
                button.Padding = fieldAction ? Padding.Empty : new Padding(8, 4, 8, 4);
                break;
            case TextBoxBase text:
                text.BackColor = Input;
                text.ForeColor = Foreground;
                text.BorderStyle = Equals(text.Tag, "flat-input") ? BorderStyle.None : BorderStyle.FixedSingle;
                break;
            case ComboBox combo:
                combo.BackColor = Input;
                combo.ForeColor = Foreground;
                combo.FlatStyle = FlatStyle.Flat;
                break;
            case TreeView tree:
                tree.BackColor = Surface;
                tree.ForeColor = Foreground;
                tree.BorderStyle = BorderStyle.None;
                break;
            case NumericUpDown number:
                number.BackColor = Input;
                number.ForeColor = Foreground;
                number.BorderStyle = BorderStyle.FixedSingle;
                break;
            case CheckBox check:
                check.UseVisualStyleBackColor = false;
                break;
            case PictureBox picture:
                picture.BackColor = Color.FromArgb(18, 18, 18);
                break;
        }
        foreach (Control child in control.Controls) Apply(child);
    }

    private static void DrawTab(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs || e.Index < 0) return;
        bool selected = e.Index == tabs.SelectedIndex;
        using var background = new SolidBrush(selected ? Surface : Background);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (selected)
        {
            using var accent = new SolidBrush(Yellow);
            e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
        }
        TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds,
            selected ? Yellow : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
