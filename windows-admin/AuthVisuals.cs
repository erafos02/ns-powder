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

internal sealed class AuthHero(Image? reference, Image? logo) : Control
{
    public AuthHero() : this(null, null) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0 || reference is null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AuthVisuals.Background);
        using (var grid = new Pen(Color.FromArgb(35, 160, 160, 165)))
        {
            for (int x = 0; x < Width; x += 56) g.DrawLine(grid, x, 0, x, Height);
            for (int y = 0; y < Height; y += 56) g.DrawLine(grid, 0, y, Width, y);
        }
        float scale = Math.Min((float)Width / reference.Width, Math.Max(0.1f, (Height - 40f) / reference.Height));
        float artworkHeight = Math.Min(450, reference.Height);
        g.DrawImage(reference, new RectangleF(0, 0, reference.Width * scale, artworkHeight * scale),
            new RectangleF(0, 0, reference.Width, artworkHeight), GraphicsUnit.Pixel);
        // Keep the application's existing logo rather than substituting an asset from the reference.
        if (logo is not null)
        {
            var logoArea = new RectangleF(43 * scale, 143 * scale, 207 * scale, 98 * scale);
            using var backing = new SolidBrush(Color.FromArgb(14, 14, 16));
            g.FillRectangle(backing, logoArea);
            g.DrawImage(logo, logoArea);
        }
        using var body = new Font("Segoe UI", Math.Max(12, 16 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        using var muted = new SolidBrush(AuthVisuals.Muted);
        g.DrawString("The central administration portal for inventory,\norders, and store management.", body, muted, 44 * scale, 461 * scale);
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

internal sealed class AuthInputRow : FlowLayoutPanel
{
    public AuthInputRow()
    {
        Width = 360; Height = 35; WrapContents = false; Padding = new Padding(3, 3, 3, 2);
        Margin = new Padding(3, 0, 3, 6); Tag = "input"; DoubleBuffered = true;
    }
    protected override void OnEnter(EventArgs e) { base.OnEnter(e); Invalidate(); }
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var border = new Pen(ContainsFocus ? AuthVisuals.Yellow : AuthVisuals.Border);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
    }
}

internal sealed class AuthInputIcon(string kind) : Control
{
    public AuthInputIcon() : this("") { }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(AuthVisuals.Muted, 1.4f);
        var g = e.Graphics;
        if (kind == "database")
        {
            g.DrawEllipse(pen, 7, 6, 12, 5); g.DrawLine(pen, 7, 9, 7, 18); g.DrawLine(pen, 19, 9, 19, 18);
            g.DrawArc(pen, 7, 14, 12, 7, 0, 180); g.DrawArc(pen, 7, 10, 12, 7, 0, 180);
        }
        else if (kind == "mail")
        {
            g.DrawRectangle(pen, 6, 8, 15, 11); g.DrawLine(pen, 6, 8, 13, 14); g.DrawLine(pen, 21, 8, 13, 14);
        }
        else if (kind == "key")
        {
            g.DrawEllipse(pen, 12, 5, 7, 7); g.DrawLine(pen, 13, 11, 7, 18); g.DrawLine(pen, 8, 16, 10, 18);
        }
        else if (kind == "lock")
        {
            g.DrawArc(pen, 9, 4, 9, 12, 180, 180); g.DrawRectangle(pen, 7, 11, 13, 9);
        }
    }
}

internal sealed class AuthGatewayTag : Control
{
    public AuthGatewayTag()
    {
        Width = 202; Height = 24; Tag = "card"; AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = "Secure administration gateway";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 1, Width - 1, Height - 3), 10);
        using var fill = new SolidBrush(Color.FromArgb(55, 255, 204, 24));
        using var border = new Pen(Color.FromArgb(115, 255, 204, 24));
        using var text = new SolidBrush(AuthVisuals.Yellow);
        using var font = new Font("Segoe UI", 9, FontStyle.Bold, GraphicsUnit.Pixel);
        using var align = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        e.Graphics.FillPath(fill, shape); e.Graphics.DrawPath(border, shape);
        e.Graphics.DrawString("SECURE ADMINISTRATION GATEWAY", font, text, ClientRectangle, align);
    }
}
