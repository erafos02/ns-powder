namespace NutrinSports.Admin;

internal sealed class RecoveryCodeInput : FlowLayoutPanel
{
    private readonly TextBox[] boxes = new TextBox[10];
    private bool updating;

    public RecoveryCodeInput()
    {
        Width = 350; Height = 58; WrapContents = false; AutoScroll = true; Padding = new Padding(12, 4, 0, 0);
        AccessibleName = "Email verification code";
        for (int i = 0; i < boxes.Length; i++)
        {
            int index = i;
            var box = new TextBox { Width = 40, MaxLength = 10, TextAlign = HorizontalAlignment.Center, Font = new Font("Segoe UI", 18F), Margin = new Padding(3, 2, 3, 2), AccessibleName = $"Verification code digit {i + 1}" };
            box.TextChanged += (_, _) => OnDigitChanged(index);
            box.Enter += (_, _) => box.SelectAll();
            box.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Back && box.TextLength == 0 && index > 0)
                {
                    boxes[index - 1].Focus(); boxes[index - 1].Clear(); e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Left && index > 0) { boxes[index - 1].Focus(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Right && index + 1 < boxes.Length && boxes[index + 1].Visible) { boxes[index + 1].Focus(); e.SuppressKeyPress = true; }
            };
            boxes[i] = box; Controls.Add(box);
        }
        UpdateVisibleBoxes();
    }

    public string Code => string.Concat(boxes.Select(box => box.Text));
    public void FocusFirst() => boxes[0].Focus();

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
            int next = Math.Min(boxes.Length - 1, index + digits.Length);
            boxes[next].Focus(); boxes[next].SelectAll();
        }
    }

    private void UpdateVisibleBoxes()
    {
        int last = Array.FindLastIndex(boxes, box => box.TextLength > 0);
        int count = Math.Min(boxes.Length, Math.Max(6, last + 2));
        for (int i = 0; i < boxes.Length; i++) boxes[i].Visible = i < count;
    }
}
