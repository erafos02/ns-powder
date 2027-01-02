using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Text.Json.Nodes;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private async Task OpenOrders()
    {
        var current = client ?? throw new InvalidOperationException("Sign in first.");
        var rows = await current.GetAll("orders", "select=*&order=created_at.desc,id.asc");
        var left = Column(); left.Children.Add(Heading("Order Management"));
        var search = Input("Search by reference or order ID"); left.Children.Add(search); var statusFilter = new ComboBox(); foreach (var choice in new[] { "all", "new", "processing", "shipped", "completed", "cancelled" }) statusFilter.Items.Add(choice); statusFilter.SelectedIndex = 0; left.Children.Add(statusFilter); var refresh = Action("Refresh orders"); left.Children.Add(refresh);
        var list = new ListView { HorizontalContentAlignment = HorizontalAlignment.Stretch }; left.Children.Add(list); var pagination = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; var previous = Action("‹ Previous"); var pageLabel = Label(""); var next = Action("Next ›"); pagination.Children.Add(previous); pagination.Children.Add(pageLabel); pagination.Children.Add(next); left.Children.Add(pagination); int pageIndex = 0;
        var details = Column(); details.Children.Add(Heading("ORDER DETAILS")); var status = new ComboBox(); foreach (var s in new[] { "new", "processing", "shipped", "completed", "cancelled" }) status.Items.Add(s); details.Children.Add(status); var update = Primary("UPDATE STATUS"); details.Children.Add(update); var body = Label(""); details.Children.Add(body);
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(TwoColumns(Card(left), Card(new ScrollViewer { Content = details, VerticalScrollBarVisibility = ScrollBarVisibility.Auto })));
        JsonObject? selected = null;
        void Populate() { var filter = statusFilter.SelectedItem?.ToString() ?? "all"; var matches = rows.Where(r => (filter == "all" || r["status"]?.ToString() == filter) && (string.IsNullOrWhiteSpace(search.Text) || (r["reference_id"]?.ToString() ?? "").Contains(search.Text, StringComparison.OrdinalIgnoreCase) || (r["id"]?.ToString() ?? "").Contains(search.Text, StringComparison.OrdinalIgnoreCase))).ToList(); pageIndex = Math.Clamp(pageIndex, 0, Math.Max(0, (matches.Count - 1) / 6)); list.Items.Clear(); selected = null; status.SelectedIndex = -1; body.Text = ""; foreach (var row in matches.Skip(pageIndex * 6).Take(6)) list.Items.Add(new ListViewItem { Tag = row, Content = $"{row["created_at"]}     #{row["reference_id"]}     {row["customer"]?["fullName"]}     ₹{row["total"]}     {row["status"]}" }); pageLabel.Text = matches.Count == 0 ? "No orders" : $"Showing {pageIndex * 6 + 1}–{Math.Min(pageIndex * 6 + 6, matches.Count)} of {matches.Count}"; previous.IsEnabled = pageIndex > 0; next.IsEnabled = (pageIndex + 1) * 6 < matches.Count; }
        previous.Click += (_, _) => { pageIndex--; Populate(); }; next.Click += (_, _) => { pageIndex++; Populate(); }; search.TextChanged += (_, _) => { pageIndex = 0; Populate(); }; statusFilter.SelectionChanged += (_, _) => { pageIndex = 0; Populate(); }; refresh.Click += async (_, _) => await Run(OpenOrders);
        list.SelectionChanged += async (_, _) => { if (list.SelectedItem is not ListViewItem item || item.Tag is not JsonObject order) return; selected = order; status.SelectedItem = order["status"]?.ToString(); var id = Guid.Parse(order["id"]!.ToString()); await Run(async () => { var items = await current.GetAll("order_items", $"select=*&order_id=eq.{id}&order=product_name.asc,product_id.asc"); if (selected == order) body.Text = OrderSummary.Format(order, items); }); };
        update.Click += async (_, _) => await Run(async () => { if (selected is null || status.SelectedItem is null) throw new InvalidOperationException("Select an order and status first."); var id = Guid.Parse(selected["id"]!.ToString()); var result = await current.Request($"/rest/v1/orders?id=eq.{id}", HttpMethod.Patch, new { status = status.SelectedItem.ToString() }, true) as JsonArray; if (result?.Count != 1) throw new InvalidOperationException("Status was not updated."); await OpenOrders(); }); Populate();
    }

    private Task OpenSecurity()
    {
        var current = client ?? throw new InvalidOperationException("Sign in first.");
        var panel = Column(12); panel.Children.Add(Heading("Security Settings")); panel.Children.Add(Label("Manage administrator authentication."));
        panel.Children.Add(Heading("TWO-FACTOR AUTHENTICATION (2FA)")); panel.Children.Add(Label(current.HasVerifiedAuthenticator ? "Enabled" : "Not enabled"));
        panel.Children.Add(Label("Use Google Authenticator or another TOTP app to protect admin sign-in."));
        var enable = Primary("ENABLE GOOGLE AUTHENTICATOR →"); enable.IsEnabled = !current.HasVerifiedAuthenticator; panel.Children.Add(enable);
        enable.Click += async (_, _) => await Run(EnableAuthenticator);
        panel.Children.Add(Heading("Session Management")); AddIdleSetting(panel); panel.Children.Add(Label("Existing access tokens may remain valid until expiry."));
        var revoke = Action("Revoke all other sessions"); panel.Children.Add(revoke); revoke.Click += async (_, _) => await Run(async () => { if (!await Confirm("Sign out all other sessions for this account?", "Revoke sessions")) return; await current.RevokeOtherSessions(); await Message("Sessions", "Other sessions were signed out. Existing access tokens may remain valid until expiry."); });
        panel.Children.Add(Heading("Admin Password")); panel.Children.Add(Label("At least 12 characters, including an uppercase letter, number and symbol.")); var change = Action("Update password"); panel.Children.Add(change); change.Click += async (_, _) => await Run(ChangePassword);
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(Card(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24) })); return Task.CompletedTask;
    }

    private async Task ChangePassword()
    {
        var next = new PasswordBox { PlaceholderText = "New password" }; var confirm = new PasswordBox { PlaceholderText = "Confirm password" }; var panel = Column(); panel.Children.Add(next); panel.Children.Add(confirm);
        var dialog = new ContentDialog { XamlRoot = root.XamlRoot, Title = "Update password", Content = panel, PrimaryButtonText = "Update", CloseButtonText = "Cancel" };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        if (next.Password != confirm.Password || !PasswordPolicy.IsValid(next.Password)) throw new ArgumentException("Passwords must match and contain at least 12 characters, an uppercase letter, number and symbol.");
        await client!.ChangePassword(next.Password);
        try { credentials.Save(credentials.Protect(new SignInDetails(url.Password, key.Password, signedInEmail, next.Password))); }
        catch { try { credentials.Delete(); } catch { } await Message("Password updated", "Saved sign-in could not be refreshed. Sign in with the new password next time."); return; }
        await Message("Password updated", "Password and encrypted sign-in updated.");
    }

    private async Task EnableAuthenticator()
    {
        var current = client ?? throw new InvalidOperationException("Sign in first.");
        if ((await current.GetFactors()).Any(f => f["status"]?.ToString() == "verified")) throw new InvalidOperationException("This account already has a verified second factor.");
        var factor = await current.EnrollTotp();
        while (true)
        {
            var content = Column(); content.Children.Add(Label("Scan this QR code or enter the setup key in your authenticator app."));
            var qr = AuthenticatorSetup.CreateQrCode(factor.Secret, factor.Uri);
            if (qr is not null) { using var stream = new InMemoryRandomAccessStream(); using var writer = new DataWriter(stream.GetOutputStreamAt(0)); writer.WriteBytes(qr); await writer.StoreAsync(); await writer.FlushAsync(); var bitmap = new BitmapImage(); await bitmap.SetSourceAsync(stream); content.Children.Add(new Image { Source = bitmap, Width = 180, Height = 180 }); }
            content.Children.Add(new TextBlock { Text = factor.Secret, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap });
            var export = Action("Save setup key"); content.Children.Add(export); export.Click += async (_, _) => { try { var picker = new FileSavePicker { SuggestedFileName = "nutrinsports-authenticator-key" }; picker.FileTypeChoices.Add("Text file", new List<string> { ".txt" }); WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this)); var file = await picker.PickSaveFileAsync(); if (file is not null) await FileIO.WriteTextAsync(file, AuthenticatorSetup.ExportKey(factor.Secret)); } catch (Exception ex) { workspaceNotice.Text = ex.Message; } };
            content.Children.Add(Label("The saved key is unencrypted. Keep it private.")); var code = Input("Six-digit authenticator code"); content.Children.Add(code);
            var dialog = new ContentDialog { XamlRoot = root.XamlRoot, Title = "Set up Google Authenticator", Content = new ScrollViewer { Content = content, MaxHeight = 480 }, PrimaryButtonText = "Verify", CloseButtonText = "Cancel" };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) { await current.DeleteFactor(factor.Id); return; }
            try { await current.VerifyFactor(factor.Id, code.Text.Trim()); await Message("2FA enabled", "Google Authenticator is enabled for your account."); await OpenSecurity(); return; }
            catch (Exception ex) { await Message("Verification failed", ex.Message); }
        }
    }
}
