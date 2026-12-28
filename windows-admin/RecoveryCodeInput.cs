using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal sealed class RecoveryCodeInput : FlowLayoutPanel
{
    private readonly TextBox[] boxes = new TextBox[RecoveryCodeLogic.MaximumSlots];
    private readonly RecoveryDigitCell[] cells = new RecoveryDigitCell[RecoveryCodeLogic.MaximumSlots];
    private bool updating;

    public RecoveryCodeInput()
    {
        Width = 350; Height = 60; WrapContents = false; AutoScroll = true; Padding = new Padding(6, 7, 2, 2);
        Tag = "input"; DoubleBuffered = true; AccessibleName = "Email verification code";
        Controls.Add(new RecoveryKeyIcon { Width = 24, Height = 38, Margin = new Padding(0, 2, 0, 2), Tag = "input" });
        for (int i = 0; i < boxes.Length; i++)
        {
            int index = i;
            var cell = new RecoveryDigitCell();
            var box = cell.Input;
            box.AccessibleName = $"Verification code digit {i + 1}";
            box.TextChanged += (_, _) => OnDigitChanged(index);
            box.Enter += (_, _) => box.SelectAll();
            box.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Back && box.TextLength == 0 && index > 0)
                {
                    boxes[index - 1].Focus(); boxes[index - 1].Clear(); e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Left && index > 0) { boxes[index - 1].Focus(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Right && index + 1 < boxes.Length && cells[index + 1].Visible) { boxes[index + 1].Focus(); e.SuppressKeyPress = true; }
            };
            boxes[i] = box; cells[i] = cell; Controls.Add(cell);
        }
        UpdateVisibleBoxes();
    }

    public string Code => string.Concat(boxes.Select(box => box.Text));
    public void FocusFirst() => boxes[0].Focus();

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(AuthVisuals.Surface);
        if (Width < 24 || Height < 24) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(Color.FromArgb(28, 28, 34));
        using var border = new Pen(AuthVisuals.Border);
        e.Graphics.FillPath(fill, shape); e.Graphics.DrawPath(border, shape);
    }

    private void OnDigitChanged(int index)
    {
        if (updating) return;
        string digits = RecoveryCodeLogic.DigitsForSlot(boxes[index].Text, index);
        updating = true;
        try
        {
            if (digits.Length == 0) boxes[index].Text = "";
            else
            {
                if (digits.Length > 1) for (int i = index; i < boxes.Length; i++) boxes[i].Clear();
                for (int i = 0; i < digits.Length; i++) boxes[index + i].Text = digits[i].ToString();
            }
        }
        finally { updating = false; }
        UpdateVisibleBoxes();
        if (digits.Length > 0)
        {
            int next = RecoveryCodeLogic.FocusAfterEntry(index, digits.Length);
            boxes[next].Focus();
            if (index + digits.Length < RecoveryCodeLogic.DefaultVisibleSlots) boxes[next].SelectAll();
            else { boxes[next].SelectionStart = boxes[next].TextLength; boxes[next].SelectionLength = 0; }
        }
        else if (!cells[index].Visible && index > 0)
        {
            boxes[index - 1].Focus(); boxes[index - 1].SelectionStart = boxes[index - 1].TextLength;
        }
    }

    private void UpdateVisibleBoxes()
    {
        int last = Array.FindLastIndex(boxes, box => box.TextLength > 0);
        int count = RecoveryCodeLogic.VisibleSlotCount(last);
        for (int i = 0; i < cells.Length; i++) cells[i].Visible = i < count;
    }
}

internal sealed class RecoveryDigitCell : Panel
{
    public TextBox Input { get; }
    public RecoveryDigitCell()
    {
        Width = 34; Height = 38; Margin = new Padding(2, 2, 2, 2); Tag = "input"; DoubleBuffered = true;
        Input = new TextBox { Width = 28, Left = 3, Top = 5, MaxLength = 10, TextAlign = HorizontalAlignment.Center, Font = new Font("Segoe UI", 17F), BorderStyle = BorderStyle.None, Tag = "flat-input" };
        Controls.Add(Input);
    }
    protected override void OnEnter(EventArgs e) { base.OnEnter(e); Invalidate(); }
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Color.FromArgb(28, 28, 34));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AuthVisuals.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 6);
        using var fill = new SolidBrush(Color.FromArgb(37, 37, 43));
        using var border = new Pen(ContainsFocus ? AuthVisuals.Yellow : AuthVisuals.Border, ContainsFocus ? 2 : 1);
        e.Graphics.FillPath(fill, shape); e.Graphics.DrawPath(border, shape);
    }
}

internal sealed class RecoveryKeyIcon : Control
{
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(AuthVisuals.Muted, 1.5F);
        e.Graphics.DrawEllipse(pen, 4, 15, 8, 8);
        e.Graphics.DrawLine(pen, 11, 16, 18, 9);
        e.Graphics.DrawLine(pen, 16, 11, 19, 13);
        e.Graphics.DrawLine(pen, 18, 9, 20, 11);
    }
}
