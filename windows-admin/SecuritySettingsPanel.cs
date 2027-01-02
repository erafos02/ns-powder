namespace NutrinSports.Admin;

// Presentation for the existing account-security controls. Authentication and
// session operations remain owned by AdminForm and StoreClient.
internal sealed class SecuritySettingsPanel : UserControl
{
    public SecuritySettingsPanel(Label status, Button enable, CheckBox idle, Button revoke, Button changePassword)
    {
        Dock = DockStyle.Fill;
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 3, Padding = new Padding(26, 20, 26, 24) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 258));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 260));

        var header = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        header.Controls.Add(new Label { Text = "NUTRINSPORTS   /   SETTINGS", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "accent", Margin = new Padding(2, 3, 2, 5) });
        header.Controls.Add(new Label { Text = "Security settings", AutoSize = true, Font = new Font("Segoe UI", 22F, FontStyle.Bold), Margin = Padding.Empty });
        header.Controls.Add(new Label { Text = "Manage administrator authentication and sessions.", AutoSize = true, Font = new Font("Segoe UI", 10F), Tag = "muted", Margin = new Padding(2, 2, 2, 0) });
        layout.Controls.Add(header, 0, 0);

        var auth = CreateCard(); var authContent = Content();
        authContent.Controls.Add(Caption("AUTHENTICATION"));
        authContent.Controls.Add(Title("Two-factor authentication (2FA)"));
        status.AccessibleName = "Authenticator status"; status.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        status.Margin = new Padding(0, 4, 0, 2); status.Text = "Status unavailable"; authContent.Controls.Add(status);
        authContent.Controls.Add(Description("Use Google Authenticator to protect admin sign-in with an extra layer of security."));
        authContent.Controls.Add(Description("• Generates a six-digit code on your mobile device\n• Supports Google Authenticator and other TOTP apps"));
        enable.Margin = new Padding(0, 10, 0, 0); authContent.Controls.Add(enable);
        auth.Controls.Add(authContent); layout.Controls.Add(auth, 0, 1);

        var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var sessions = CreateCard(); sessions.Margin = new Padding(0, 0, 14, 0); var sessionsContent = Content();
        sessionsContent.Controls.Add(Caption("SESSION MANAGEMENT"));
        sessionsContent.Controls.Add(Title("Protect your session"));
        sessionsContent.Controls.Add(Description("Sign out your other sessions. Existing access tokens may remain valid until expiry."));
        idle.Margin = new Padding(0, 10, 0, 2); sessionsContent.Controls.Add(idle);
        sessionsContent.Controls.Add(Description("Unsaved website edits stay in this app until you sign back in."));
        revoke.Margin = new Padding(0, 9, 0, 0); sessionsContent.Controls.Add(revoke);
        sessions.Controls.Add(sessionsContent); details.Controls.Add(sessions, 0, 0);

        var password = CreateCard(); password.Margin = Padding.Empty; var passwordContent = Content();
        passwordContent.Controls.Add(Caption("ADMIN PASSWORD"));
        passwordContent.Controls.Add(Title("Update your password"));
        passwordContent.Controls.Add(Description("Use at least 12 characters including an uppercase letter, number and symbol."));
        changePassword.Margin = new Padding(0, 10, 0, 0); passwordContent.Controls.Add(changePassword);
        password.Controls.Add(passwordContent); details.Controls.Add(password, 1, 0);
        layout.Controls.Add(details, 0, 2);
        scroll.Controls.Add(layout); Controls.Add(scroll);
    }

    private static ProductCardPanel CreateCard() => new() { Margin = new Padding(0, 0, 0, 14) };
    private static FlowLayoutPanel Content()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(20, 16, 18, 12), FlowDirection = FlowDirection.TopDown, WrapContents = false, Tag = "card" };
        panel.SizeChanged += (_, _) =>
        {
            int width = Math.Max(120, panel.ClientSize.Width - panel.Padding.Horizontal - 8);
            foreach (Label label in panel.Controls.OfType<Label>().Where(label => label.Name == "security-description"))
                if (label.MaximumSize.Width != width) label.MaximumSize = new Size(width, 0);
        };
        return panel;
    }
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "muted", Margin = Padding.Empty };
    private static Label Title(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Margin = new Padding(0, 7, 0, 0) };
    private static Label Description(string text) => new() { Name = "security-description", Text = text, AutoSize = true, MaximumSize = new Size(720, 0), Font = new Font("Segoe UI", 9F), Tag = "muted", Margin = new Padding(0, 6, 0, 0) };
}
