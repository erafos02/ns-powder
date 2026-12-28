using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal static class AuthVisuals
{
    internal static readonly Color Background = Color.FromArgb(11, 12, 14);
    internal static readonly Color Surface = Color.FromArgb(22, 22, 27);
    internal static readonly Color Border = Color.FromArgb(55, 55, 62);
    internal static readonly Color Yellow = Color.FromArgb(255, 204, 24);
    internal static readonly Color Muted = Color.FromArgb(169, 169, 179);

    internal static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static Label Label(string text, int width, float size, Color color, bool bold = false, ContentAlignment align = ContentAlignment.MiddleLeft) => new()
    {
        Text = text, AutoSize = false, Width = width, ForeColor = color, BackColor = Color.Transparent,
        Tag = color == Yellow ? "accent" : color == Muted ? "muted" : null,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), TextAlign = align
    };
}

internal sealed class AuthBackdrop : Panel
{
    public AuthBackdrop() { DoubleBuffered = true; BackColor = AuthVisuals.Background; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        if (Width <= 0 || Height <= 0) return;
        using var background = new LinearGradientBrush(ClientRectangle, Color.FromArgb(12, 13, 15), Color.FromArgb(19, 17, 9), 30f);
        e.Graphics.FillRectangle(background, ClientRectangle);
        using var grid = new Pen(Color.FromArgb(30, 115, 115, 120));
        for (int x = 0; x < Width; x += 56) e.Graphics.DrawLine(grid, x, 0, x, Height);
        for (int y = 0; y < Height; y += 56) e.Graphics.DrawLine(grid, 0, y, Width, y);
    }
}

internal sealed class AuthCard : FlowLayoutPanel
{
    public AuthCard()
    {
        DoubleBuffered = true; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FlowDirection = FlowDirection.TopDown; WrapContents = false; Padding = new Padding(26);
        Tag = "card"; BackColor = AuthVisuals.Surface;
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(AuthVisuals.Background);
        if (Width < 24 || Height < 24) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 16);
        using var fill = new LinearGradientBrush(ClientRectangle, Color.FromArgb(25, 25, 30), Color.FromArgb(17, 17, 21), 45f);
        using var border = new Pen(AuthVisuals.Border);
        e.Graphics.FillPath(fill, shape); e.Graphics.DrawPath(border, shape);
    }
}

internal sealed class AuthHero(Image? photo, Image? logo) : Control
{
    public AuthHero() : this(null, null) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (photo is not null)
        {
            float scale = Math.Max((float)Width / photo.Width, (float)Height / photo.Height);
            float sw = Width / scale, sh = Height / scale;
            g.DrawImage(photo, ClientRectangle, new RectangleF((photo.Width - sw) / 2, (photo.Height - sh) / 2, sw, sh), GraphicsUnit.Pixel);
        }
        using (var overlay = new SolidBrush(Color.FromArgb(205, 8, 9, 11))) g.FillRectangle(overlay, ClientRectangle);
        using (var shade = new LinearGradientBrush(ClientRectangle, Color.FromArgb(0, 9, 10, 12), Color.FromArgb(180, 5, 6, 8), 90f)) g.FillRectangle(shade, ClientRectangle);
        using (var glowShape = new GraphicsPath())
        {
            glowShape.AddEllipse(Width / 2, -Height / 4, Width, Height);
            using var glow = new PathGradientBrush(glowShape) { CenterColor = Color.FromArgb(48, 255, 205, 32), SurroundColors = [Color.FromArgb(0, 255, 205, 32)] };
            g.FillPath(glow, glowShape);
        }
        using (var grid = new Pen(Color.FromArgb(35, 160, 160, 165)))
        {
            for (int x = 0; x < Width; x += 56) g.DrawLine(grid, x, 0, x, Height);
            for (int y = 0; y < Height; y += 56) g.DrawLine(grid, 0, y, Width, y);
        }
        int left = Math.Max(32, Width / 14), top = Math.Max(44, (Height - 520) / 2);
        if (logo is not null) g.DrawImage(logo, new Rectangle(left, top, 210, 96));
        float headlineSize = Math.Clamp(Width / 8.5f, 38f, 70f);
        using var headline = new Font("Impact", headlineSize, FontStyle.Regular, GraphicsUnit.Pixel);
        using var body = new Font("Segoe UI", 16, FontStyle.Regular, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.White);
        using var accent = new SolidBrush(AuthVisuals.Yellow);
        using var muted = new SolidBrush(Color.FromArgb(185, 185, 191));
        float yText = top + 118;
        g.DrawString("CONTROL", headline, white, left, yText);
        g.DrawString("THE", headline, white, left, yText + headlineSize * 1.04f);
        var theWidth = g.MeasureString("THE", headline).Width;
        g.DrawString("FUEL.", headline, accent, left + theWidth - 10, yText + headlineSize * 1.04f);
        float descriptionY = yText + headlineSize * 2.26f;
        g.DrawString("The central administration portal for inventory,\norders, and store management.", body, muted, left, descriptionY);
        using var badgeFont = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        using var badgeFill = new SolidBrush(Color.FromArgb(190, 34, 34, 38));
        using var badgeBorder = new Pen(Color.FromArgb(80, 80, 86));
        int badgeY = (int)(descriptionY + 67);
        using (var badge = AuthVisuals.Rounded(new Rectangle(left, badgeY, 166, 42), 8)) { g.FillPath(badgeFill, badge); g.DrawPath(badgeBorder, badge); }
        using (var badge = AuthVisuals.Rounded(new Rectangle(left + 176, badgeY, 160, 42), 8)) { g.FillPath(badgeFill, badge); g.DrawPath(badgeBorder, badge); }
        g.DrawString("●  STORE MANAGEMENT", badgeFont, white, left + 10, badgeY + 14);
        g.DrawString("◆  ADMIN ACCESS", badgeFont, accent, left + 188, badgeY + 14);
    }
}

internal sealed class AuthShield : Control
{
    public AuthShield() { DoubleBuffered = true; Width = 150; Height = 150; BackColor = AuthVisuals.Surface; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 150f, Height / 150f);
        using var glowPath = new GraphicsPath(); glowPath.AddEllipse(8, 8, 134, 134);
        using var glow = new PathGradientBrush(glowPath) { CenterColor = Color.FromArgb(85, 255, 199, 20), SurroundColors = [Color.FromArgb(0, 255, 199, 20)] };
        g.FillPath(glow, glowPath);
        using var shield = new GraphicsPath();
        shield.AddLines([new Point(75, 24), new Point(122, 42), new Point(117, 91), new Point(102, 111), new Point(75, 127), new Point(48, 111), new Point(33, 91), new Point(28, 42), new Point(75, 24)]);
        using var fill = new SolidBrush(Color.FromArgb(60, 255, 196, 0)); using var line = new Pen(AuthVisuals.Yellow, 5);
        g.FillPath(fill, shield); g.DrawPath(line, shield);
        using var font = new Font("Segoe UI", 45, FontStyle.Bold, GraphicsUnit.Pixel);
        using var text = new SolidBrush(AuthVisuals.Yellow);
        using var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("!", font, text, new RectangleF(45, 40, 60, 69), centered);
    }
}
