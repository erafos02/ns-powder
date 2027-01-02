using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow : Window
{
    private readonly Grid root = new();
    private readonly PasswordBox url = new() { PlaceholderText = "https://your-project.supabase.co", PasswordRevealMode = PasswordRevealMode.Hidden };
    private readonly PasswordBox key = new() { PlaceholderText = "Public anon key (eyJ...)", PasswordRevealMode = PasswordRevealMode.Hidden };
    private readonly TextBox email = new() { PlaceholderText = "admin@nutrinsports.com" };
    private readonly PasswordBox password = new() { PlaceholderText = "Password" };
    private readonly CheckBox encrypt = new() { Content = "Encrypt and save sign-in on this Windows account" };
    private readonly TextBlock notice = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button signIn = Primary("SIGN IN TO DASHBOARD →");
    private readonly CredentialStore credentials = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NutrinSports", "sign-in.dat"), new WindowsCredentialProtector());
    private byte[]? protectedDetails;
    private bool usingSavedSignIn;
    private string signedInEmail = "";
    private readonly ProgressRing signInProgress = new() { Width = 18, Height = 18, Foreground = Brush("#101013") };
    private StoreClient? client;
    private bool busy;
    private bool fullScreen;
    private bool handlersAttached;
    private StackPanel? loginPanel;

    public AdminWindow()
    {
        Title = "NutrinSports Administration Console • Admin Portal";
        root.Background = Brush("#0E0E11");
        root.RequestedTheme = ElementTheme.Dark;
        Content = root;
        var shortcut = new KeyboardAccelerator { Key = VirtualKey.F11 };
        shortcut.Invoked += (_, args) => { ToggleFullScreen(); args.Handled = true; };
        root.KeyboardAccelerators.Add(shortcut);
        InitializeIdle();
        Closed += (_, _) => { idleTimer.Stop(); alertsTimer.Stop(); client?.Dispose(); };
        ShowSignIn();
        ToggleFullScreen();
    }

    private void ToggleFullScreen()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var window = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(hwnd));
        window.SetPresenter(fullScreen ? AppWindowPresenterKind.Overlapped : AppWindowPresenterKind.FullScreen);
        fullScreen = !fullScreen;
    }

    private static SolidColorBrush Brush(string hex) => new(Windows.UI.Color.FromArgb(255, Convert.ToByte(hex.Substring(1, 2), 16), Convert.ToByte(hex.Substring(3, 2), 16), Convert.ToByte(hex.Substring(5, 2), 16)));
    private static Button Primary(string text) => new() { Content = text, Background = Brush("#FFCC18"), Foreground = Brush("#101013"), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Padding = new Thickness(16, 10, 16, 10) };
    private static TextBlock Label(string text, double size = 14) => new() { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
    private static StackPanel Column(double spacing = 10) => new() { Spacing = spacing };
    private static void AddField(Panel panel, string label, UIElement element) { panel.Children.Add(Label(label, 13)); panel.Children.Add(element); }
    private static Button Action(string text) => new() { Content = text, HorizontalAlignment = HorizontalAlignment.Left };

    private void ShowSignIn()
    {
        root.Children.Clear();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var hero = new Grid();
        hero.Children.Add(new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/admin-signin-hero.png")), Stretch = Stretch.UniformToFill, Opacity = .55 });
        var heroText = Column(20); heroText.Margin = new Thickness(44); heroText.VerticalAlignment = VerticalAlignment.Center;
        heroText.Children.Add(new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/nutrinsports-logo.png")), Width = 200, HorizontalAlignment = HorizontalAlignment.Left });
        heroText.Children.Add(new TextBlock { Text = "CONTROL\nTHE FUEL.", FontSize = 64, FontWeight = Microsoft.UI.Text.FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
        heroText.Children.Add(Label("The central administration portal for inventory, orders, and store management.", 18));
        hero.Children.Add(heroText); grid.Children.Add(hero);
        var panel = Column(9); loginPanel = panel; panel.Width = 400; panel.Margin = new Thickness(28); panel.VerticalAlignment = VerticalAlignment.Center;
        panel.Children.Add(new TextBlock { Text = "SECURE ADMINISTRATION GATEWAY", Foreground = Brush("#FFCC18") });
        panel.Children.Add(new TextBlock { Text = "ADMIN SIGN IN", FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        panel.Children.Add(Label("Enter your credentials to access the NutrinSports management dashboard.", 13));
        AddField(panel, "Supabase URL", url); AddField(panel, "Anon Key", key); AddField(panel, "Email Address", email); AddField(panel, "Password", password);
        panel.Children.Add(encrypt); panel.Children.Add(signIn);
        var recover = Action("Lost authenticator? Recover by email"); var forget = Action("Forget saved sign-in");
        panel.Children.Add(recover); panel.Children.Add(forget); panel.Children.Add(notice);
        var box = new Border { Background = Brush("#19191E"), BorderBrush = Brush("#383840"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Child = panel, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var scroll = new ScrollViewer { Content = box, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetColumn(scroll, 1); grid.Children.Add(scroll); root.Children.Add(grid);
        if (!handlersAttached)
        {
            url.PasswordChanged += (_, _) => Protect(); key.PasswordChanged += (_, _) => Protect(); email.TextChanged += (_, _) => Protect(); password.PasswordChanged += (_, _) => Protect();
            encrypt.Checked += (_, _) => Protect(); encrypt.Unchecked += (_, _) => Protect();
            url.GotFocus += (_, _) => Restore();
            signIn.Click += async (_, _) => await SignIn();
            handlersAttached = true;
        }
        forget.Click += (_, _) => Forget();
        recover.Click += async (_, _) => await Recover();
        Protect();
        SetLoginEnabled(!busy);
    }

    private void SetLoginEnabled(bool enabled)
    {
        if (loginPanel is null) return;
        foreach (var element in loginPanel.Children) if (element is Control control) control.IsEnabled = enabled;
        email.IsReadOnly = usingSavedSignIn;
        if (usingSavedSignIn) url.IsEnabled = key.IsEnabled = password.IsEnabled = false;
        password.PasswordRevealMode = enabled && SignInFieldPolicy.CanReveal("Password", credentials.HasSavedSignIn || usingSavedSignIn)
            ? PasswordRevealMode.Peek : PasswordRevealMode.Hidden;
        signIn.IsEnabled = enabled && encrypt.IsChecked == true && protectedDetails is not null;
    }

    private void Protect()
    {
        if (usingSavedSignIn) { signIn.IsEnabled = !busy && encrypt.IsChecked == true && protectedDetails is not null; return; }
        try { protectedDetails = credentials.Protect(new SignInDetails(url.Password, key.Password, email.Text, password.Password)); notice.Text = ""; }
        catch { protectedDetails = null; notice.Text = "Windows could not encrypt the sign-in details."; }
        signIn.IsEnabled = encrypt.IsChecked == true && protectedDetails is not null && !busy;
    }

    private void Restore()
    {
        if (busy || !credentials.HasSavedSignIn || url.Password.Length != 0 || key.Password.Length != 0 || email.Text.Length != 0 || password.Password.Length != 0) return;
        try
        {
            var snapshot = credentials.LoadProtected();
            var details = credentials.Unprotect(snapshot);
            usingSavedSignIn = true;
            protectedDetails = snapshot;
            password.PasswordRevealMode = PasswordRevealMode.Hidden;
            url.Password = details.Url; key.Password = details.Key;
            email.Text = SignInFieldPolicy.MaskEmail(details.Email); password.Password = "••••••••";
            SetLoginEnabled(true);
        }
        catch { notice.Text = "Could not open saved sign-in. Use Forget saved sign-in to start again."; }
    }

    private void ResetSignInFields()
    {
        usingSavedSignIn = false;
        password.PasswordRevealMode = PasswordRevealMode.Hidden;
        url.Password = key.Password = password.Password = ""; email.Text = ""; encrypt.IsChecked = false;
        Protect();
        SetLoginEnabled(!busy);
    }

    private void Forget()
    {
        try { credentials.Delete(); ResetSignInFields(); notice.Text = "Saved sign-in removed."; }
        catch { notice.Text = "Could not remove saved sign-in."; }
    }

    private void ShowSignInProgress(bool loading)
    {
        signInProgress.IsActive = loading;
        if (loading)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            content.Children.Add(signInProgress);
            content.Children.Add(Label("Signing in…"));
            signIn.Content = content;
        }
        else
        {
            if (signIn.Content is StackPanel content) content.Children.Clear();
            signIn.Content = "SIGN IN TO DASHBOARD →";
        }
    }

    private async Task<string?> AskCode(string title, string message)
    {
        var field = new TextBox { PlaceholderText = "Verification code", InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } } };
        var content = Column(); content.Children.Add(Label(message)); content.Children.Add(field);
        var dialog = new ContentDialog { XamlRoot = root.XamlRoot, Title = title, Content = content, PrimaryButtonText = "Verify", CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Primary };
        return await dialog.ShowAsync() == ContentDialogResult.Primary ? field.Text.Trim() : null;
    }

    private async Task SignIn()
    {
        if (busy || encrypt.IsChecked != true || protectedDetails is null) return;
        busy = true; SetLoginEnabled(false); ShowSignInProgress(true);
        try
        {
            var snapshot = protectedDetails; var details = credentials.Unprotect(snapshot);
            if (idleDraft is not null && !idleDraft.MatchesIdentity(details.Url, details.Email)) throw new InvalidOperationException("Sign in to the previous account to recover its unsaved website edits.");
            var next = await AdminLogin.Authenticate(details.Url, details.Key, details.Email, details.Password, true, requestMfaCode: () => AskCode("Authenticator verification", "Enter the six-digit code from Google Authenticator."));
            try { credentials.Save(snapshot); } catch { next.Dispose(); throw new InvalidOperationException("Could not save the encrypted sign-in on this Windows account."); }
            client?.Dispose(); client = next; password.Password = "";
            if (idleDraft is not null) { siteFolder = idleDraft.Folder; siteFile = idleDraft.File; siteText = idleDraft.Content; siteDirty = true; idleDraft = null; }
            lastActivity = Environment.TickCount64;
            signedInEmail = details.Email;
            ShowWorkspace(SignInFieldPolicy.MaskEmail(details.Email));
            await OpenOverview();
            if (!client.HasVerifiedAuthenticator) await Message("Secure your account", "Google Authenticator is not enabled. Open Settings to add two-factor authentication.");
        }
        catch (Exception ex) { notice.Text = ex.Message; }
        finally { ShowSignInProgress(false); busy = false; SetLoginEnabled(true); }
        await RefreshOrderAlert();
    }

    private async Task Recover()
    {
        if (busy || encrypt.IsChecked != true || protectedDetails is null) { notice.Text = "Enter your details and select encrypted local sign-in first."; return; }
        busy = true; signIn.IsEnabled = false; SetLoginEnabled(false);
        try
        {
            var d = credentials.Unprotect(protectedDetails);
            using var recovery = new StoreClient(d.Url, d.Key);
            await recovery.RecoverMfa("send", d.Email.Trim(), d.Password);
            if (await RecoveryDialog(recovery, d)) notice.Text = "Authenticator removed. Sign in and enable it again in Settings.";
        }
        catch (Exception ex) { notice.Text = ex.Message; }
        finally { busy = false; SetLoginEnabled(true); signIn.IsEnabled = encrypt.IsChecked == true && protectedDetails is not null; }
    }

    private async Task Message(string title, string text) => await new ContentDialog { XamlRoot = root.XamlRoot, Title = title, Content = text, CloseButtonText = "OK" }.ShowAsync();
}
