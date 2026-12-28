using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal sealed class ProductCardPanel : Panel
{
    public ProductCardPanel()
    {
        Dock = DockStyle.Fill; Padding = new Padding(1); Tag = "card"; DoubleBuffered = true;
        Resize += (_, _) => UpdateOutline();
    }
    private GraphicsPath Outline()
    {
        var path = new GraphicsPath();
        int diameter = Math.Min(18, Math.Min(Width - 1, Height - 1));
        if (diameter <= 0) return path;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure(); return path;
    }
    private void UpdateOutline()
    {
        using var outline = Outline();
        if (outline.PointCount == 0) return;
        var old = Region; Region = new Region(outline); old?.Dispose(); Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var outline = Outline();
        if (outline.PointCount == 0) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(60, 60, 68));
        e.Graphics.DrawPath(pen, outline);
    }
}
