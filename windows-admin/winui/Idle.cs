using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private readonly DispatcherTimer alertsTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly DispatcherTimer idleTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly string idlePreferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NutrinSports", "idle-logout.txt");
    private bool idleLogout = true;
    private long lastActivity = Environment.TickCount64;
    private IdleDraft? idleDraft;

    private void InitializeIdle()
    {
        try { idleLogout = !File.Exists(idlePreferencePath) || !string.Equals(File.ReadAllText(idlePreferencePath).Trim(), "false", StringComparison.OrdinalIgnoreCase); } catch { idleLogout = true; }
        root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => lastActivity = Environment.TickCount64), true);
        root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => lastActivity = Environment.TickCount64), true);
        idleTimer.Tick += async (_, _) => { if (client is not null && !busy && IdleSessionPolicy.IsExpired(idleLogout, lastActivity, Environment.TickCount64)) await IdleSignOut(); };
        idleTimer.Start();
        alertsTimer.Tick += async (_, _) => await RefreshOrderAlert();
        alertsTimer.Start();
    }

    private async Task IdleSignOut()
    {
        if (client is null || busy) return;
        busy = true;
        if (siteDirty && siteFolder is not null && siteText is not null) idleDraft = new IdleDraft(url.Password.Trim(), email.Text.Trim(), siteFolder, siteFile, siteText);
        siteFolder = siteFile = siteText = null; siteDirty = false;
        var previous = client; client = null;
        url.Password = key.Password = password.Password = ""; email.Text = ""; encrypt.IsChecked = false;
        ShowSignIn(); string message = "Signed out after 30 minutes of inactivity.";
        try { await previous.SignOutCurrent(); }
        catch { message = "Signed out locally. The server session could not be revoked; its token may remain valid until expiry."; }
        finally { previous.Dispose(); busy = false; Protect(); notice.Text = message; }
    }

    private void AddIdleSetting(Panel panel)
    {
        var toggle = new CheckBox { Content = "Auto-logout idle sessions (30 minutes)", IsChecked = idleLogout };
        panel.Children.Add(toggle);
        toggle.Click += async (_, _) => { try { Directory.CreateDirectory(Path.GetDirectoryName(idlePreferencePath)!); File.WriteAllText(idlePreferencePath, toggle.IsChecked == true ? "true" : "false"); idleLogout = toggle.IsChecked == true; lastActivity = Environment.TickCount64; } catch { toggle.IsChecked = idleLogout; await Message("Settings", "Could not save the idle logout preference on this device."); } };
    }
}
