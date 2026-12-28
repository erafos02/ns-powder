using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal sealed class RecoveryBackdrop : Panel
{
    public RecoveryBackdrop() { DoubleBuffered = true; BackColor = AuthVisuals.Background; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(AuthVisuals.Background);
        if (Width <= 0 || Height <= 0) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawGlow(e.Graphics, new Rectangle(Width - 520, -230, 650, 550));
        DrawGlow(e.Graphics, new Rectangle(-280, Height - 310, 580, 500));
        using var grid = new Pen(Color.FromArgb(34, 140, 140, 145));
        for (int x = 0; x < Width; x += 56) e.Graphics.DrawLine(grid, x, 0, x, Height);
        for (int y = 0; y < Height; y += 56) e.Graphics.DrawLine(grid, 0, y, Width, y);
    }
    private static void DrawGlow(Graphics graphics, Rectangle bounds)
    {
        using var shape = new GraphicsPath(); shape.AddEllipse(bounds);
        using var glow = new PathGradientBrush(shape) { CenterColor = Color.FromArgb(42, 255, 202, 24), SurroundColors = [Color.FromArgb(0, 255, 202, 24)] };
        graphics.FillPath(glow, shape);
    }
}

internal sealed class RecoveryIcon : Control
{
    public RecoveryIcon() { Width = 86; Height = 80; Tag = "card"; DoubleBuffered = true; AccessibleName = "Recovery security"; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var halo = new GraphicsPath())
        {
            halo.AddEllipse(0, 0, 86, 80);
            using var glow = new PathGradientBrush(halo) { CenterColor = Color.FromArgb(65, 255, 203, 24), SurroundColors = [Color.FromArgb(0, 255, 203, 24)] };
            g.FillPath(glow, halo);
        }
        using var outline = new Pen(AuthVisuals.Yellow, 2F);
        using var frame = AuthVisuals.Rounded(new Rectangle(15, 10, 56, 56), 12);
        g.DrawPath(outline, frame);
        using var shield = new GraphicsPath();
        shield.AddLines([new Point(43, 21), new Point(56, 26), new Point(54, 43), new Point(43, 51), new Point(32, 43), new Point(30, 26), new Point(43, 21)]);
        g.DrawPath(outline, shield); g.DrawEllipse(outline, 40, 29, 6, 6); g.DrawLine(outline, 43, 35, 43, 41);
        using var lockShape = AuthVisuals.Rounded(new Rectangle(52, 43, 13, 12), 3);
        using var dark = new SolidBrush(AuthVisuals.Surface); g.FillPath(dark, lockShape); g.DrawPath(outline, lockShape);
        g.DrawArc(outline, 55, 37, 8, 11, 180, 180);
    }
}

internal sealed class RecoveryBadge : Control
{
    public RecoveryBadge() { Width = 195; Height = 24; Tag = "card"; AccessibleRole = AccessibleRole.StaticText; AccessibleName = "Security recovery gateway"; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 1, Width - 1, Height - 3), 10);
        using var fill = new SolidBrush(Color.FromArgb(45, 255, 204, 24));
        using var border = new Pen(Color.FromArgb(115, 255, 204, 24));
        using var text = new SolidBrush(AuthVisuals.Yellow);
        using var font = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        using var align = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        e.Graphics.FillPath(fill, shape); e.Graphics.DrawPath(border, shape);
        e.Graphics.DrawString("SECURITY RECOVERY GATEWAY", font, text, ClientRectangle, align);
    }
}

internal sealed class RecoveryPrimaryButton : Button
{
    public RecoveryPrimaryButton() { DoubleBuffered = true; Tag = "primary"; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(AuthVisuals.Surface); g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Width < 20 || Height < 20) return;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(Enabled ? AuthVisuals.Yellow : Color.FromArgb(90, 90, 95));
        g.FillPath(fill, shape);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.Black : Color.FromArgb(205, 205, 210), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5));
    }
}
