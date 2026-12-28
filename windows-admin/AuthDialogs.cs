namespace NutrinSports.Admin;

internal sealed class RecoveryDialog : Form
{
    private readonly Func<string, Task> verifyCode;
    private readonly Func<Task> resendCode;
    private readonly RecoveryCodeInput code = new();
    private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(350, 0), Tag = "muted" };
    private readonly Button verify = new RecoveryPrimaryButton { Text = "VERIFY CODE  →", Width = 350, Height = 42 };
    private readonly LinkLabel resend = new() { Text = "Didn't receive the code? Resend email", Width = 350, Height = 27, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted", LinkColor = AuthVisuals.Yellow, ActiveLinkColor = AuthVisuals.Yellow, VisitedLinkColor = AuthVisuals.Yellow, LinkBehavior = LinkBehavior.HoverUnderline, LinkArea = new LinkArea(25, 12) };
    private readonly Button back = new() { Text = "←  Back to admin sign-in", Width = 350, Height = 34, Tag = "link", DialogResult = DialogResult.Cancel };
    private bool busy;

    public RecoveryDialog(string email, Func<string, Task> verifyCode, Func<Task> resendCode)
    {
        this.verifyCode = verifyCode; this.resendCode = resendCode;
        Text = "Recover Authenticator — NutrinSports Administration";
        StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
        Size = new Size(Math.Min(1060, Screen.PrimaryScreen?.WorkingArea.Width ?? 1060), Math.Min(640, Screen.PrimaryScreen?.WorkingArea.Height ?? 640));
        MinimumSize = new Size(500, 450); Font = new Font("Segoe UI", 10F);
        var background = new RecoveryBackdrop { Dock = DockStyle.Fill, AutoScroll = true };
        var card = new AuthCard();
        var iconArea = new Panel { Width = 350, Height = 80, Tag = "card" };
        iconArea.Controls.Add(new RecoveryIcon { Left = 132 }); card.Controls.Add(iconArea);
        var badgeArea = new Panel { Width = 350, Height = 27, Tag = "card" };
        badgeArea.Controls.Add(new RecoveryBadge { Left = 77 }); card.Controls.Add(badgeArea);
        var heading = AuthVisuals.Label("RECOVER AUTHENTICATOR", 350, 22F, Color.White, false, ContentAlignment.MiddleCenter); heading.Font = new Font("Impact", 22F); heading.Height = 43; card.Controls.Add(heading);
        var info = AuthVisuals.Label("Enter the one-time code sent to your administrator email address.", 350, 11F, AuthVisuals.Muted, false, ContentAlignment.MiddleCenter); info.Height = 50; card.Controls.Add(info);
        var destination = AuthVisuals.Label($"We sent a verification code to {RecoveryCodeLogic.MaskEmail(email)}", 350, 9F, AuthVisuals.Muted, false, ContentAlignment.MiddleCenter); destination.Height = 30; card.Controls.Add(destination);
        code.Margin = new Padding(3, 8, 3, 4); card.Controls.Add(code);
        var hint = AuthVisuals.Label("Enter the verification code", 350, 9F, AuthVisuals.Muted, false, ContentAlignment.MiddleCenter); hint.Height = 20; card.Controls.Add(hint);
        verify.Margin = new Padding(3, 6, 3, 4); card.Controls.Add(verify);
        card.Controls.Add(resend); card.Controls.Add(back); card.Controls.Add(status);
        var divider = new Panel { Width = 350, Height = 1, BackColor = AuthVisuals.Border, Tag = "recovery-divider", Margin = new Padding(3, 7, 3, 7) }; card.Controls.Add(divider);
        var footer = AuthVisuals.Label("🔒  Secure authentication · NutrinSports Support", 350, 9F, AuthVisuals.Muted, false, ContentAlignment.MiddleCenter); footer.Height = 25; card.Controls.Add(footer);
        background.Controls.Add(card); Controls.Add(background);
        void PlaceCard() => card.Location = new Point(Math.Max(16, (background.ClientSize.Width - card.Width) / 2), Math.Max(16, (background.ClientSize.Height - card.Height) / 2));
        background.Resize += (_, _) => PlaceCard(); card.SizeChanged += (_, _) => PlaceCard();
        verify.Click += async (_, _) => await Verify();
        resend.LinkClicked += async (_, _) => await Resend();
        FormClosing += (_, e) => { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        AcceptButton = verify; CancelButton = back; AdminTheme.Apply(this); back.ForeColor = AuthVisuals.Yellow; divider.BackColor = AuthVisuals.Border; PlaceCard();
        Shown += (_, _) => code.FocusFirst();
    }

    private void SetBusy(bool value)
    {
        busy = value; verify.Enabled = resend.Enabled = back.Enabled = code.Enabled = !value;
    }

    private async Task Verify()
    {
        string entered = code.Code;
        if (!RecoveryCodeLogic.IsValid(entered))
        {
            status.Text = "Enter the verification code from your email."; return;
        }
        SetBusy(true); status.Text = "Verifying…";
        try
        {
            await verifyCode(entered);
            if (IsDisposed) return;
            busy = false; DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { if (!IsDisposed) status.Text = ex.Message; }
        finally { if (!IsDisposed) SetBusy(false); }
    }

    private async Task Resend()
    {
        SetBusy(true); status.Text = "Sending code…";
        try { await resendCode(); if (!IsDisposed) status.Text = "A new code was requested. Check your email."; }
        catch (Exception ex) { if (!IsDisposed) status.Text = ex.Message; }
        finally { if (!IsDisposed) SetBusy(false); }
    }
}

internal static class AuthDialogs
{
    public static DialogResult ShowSecurityWarning(IWin32Window owner)
    {
        using var dialog = new Form { Text = "Secure Your Account", StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ClientSize = new Size(550, 540), Font = new Font("Segoe UI", 10F) };
        var content = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(22), Tag = "card" };
        var title = AuthVisuals.Label("🔒  Secure Your Account", 500, 13F, Color.White, true); title.Height = 34; content.Controls.Add(title);
        var sub = AuthVisuals.Label("       NutrinSports Security", 500, 9F, AuthVisuals.Muted); sub.Height = 24; content.Controls.Add(sub);
        var iconArea = new Panel { Width = 500, Height = 160, Tag = "card" };
        iconArea.Controls.Add(new AuthShield { Left = 175, Top = 5 }); content.Controls.Add(iconArea);
        var heading = AuthVisuals.Label("TWO-FACTOR AUTHENTICATION", 500, 21F, Color.White, false, ContentAlignment.MiddleCenter); heading.Font = new Font("Impact", 21F); heading.Height = 45; content.Controls.Add(heading);
        var alert = AuthVisuals.Label("Google Authenticator is not enabled.", 500, 13F, AuthVisuals.Yellow, true, ContentAlignment.MiddleCenter); alert.Height = 34; content.Controls.Add(alert);
        var message = AuthVisuals.Label("Add two-factor authentication to protect your administrator account. Open Settings to link Google Authenticator or a compatible app.", 500, 11F, Color.White, false, ContentAlignment.MiddleCenter); message.Height = 76; content.Controls.Add(message);
        var actions = new FlowLayoutPanel { Width = 500, Height = 57, WrapContents = false, Tag = "card" };
        var later = new Button { Text = "MAYBE LATER", Width = 238, Height = 44, DialogResult = DialogResult.Cancel };
        var settings = new Button { Text = "OPEN SETTINGS  →", Width = 238, Height = 44, Tag = "primary", DialogResult = DialogResult.OK };
        actions.Controls.Add(later); actions.Controls.Add(settings); content.Controls.Add(actions);
        var footer = AuthVisuals.Label("Set up 2FA when you are ready  •  NutrinSports Security", 500, 9F, AuthVisuals.Muted, false, ContentAlignment.MiddleCenter); footer.Height = 36; content.Controls.Add(footer);
        dialog.Controls.Add(content); dialog.AcceptButton = settings; dialog.CancelButton = later;
        AdminTheme.Apply(dialog);
        return dialog.ShowDialog(owner);
    }
}
