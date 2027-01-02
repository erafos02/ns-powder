using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private async Task<bool> RecoveryDialog(StoreClient recovery, SignInDetails details)
    {
        var content = Column(12);
        content.Children.Add(Heading("RECOVER AUTHENTICATOR"));
        content.Children.Add(Label("Enter the one-time code sent to your administrator email address."));
        var boxes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        var inputs = new List<TextBox>(); bool updating = false;
        void AddBox()
        {
            var input = new TextBox { Width = 42, MaxLength = 10, HorizontalContentAlignment = HorizontalAlignment.Center, InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } } };
            inputs.Add(input); boxes.Children.Add(input);
            input.TextChanged += (_, _) => {
                if (updating) return;
                updating = true;
                try { var index = inputs.IndexOf(input); var digits = new string(input.Text.Where(char.IsAsciiDigit).ToArray()); input.Text = digits.Length == 0 ? "" : digits[..1]; for (int i = 1; i < digits.Length && index + i < 10; i++) { while (inputs.Count <= index + i) AddBox(); inputs[index + i].Text = digits.Substring(i, 1); } var next = Math.Min(index + Math.Max(digits.Length, 1), 9); if (digits.Length > 0) { if (next >= inputs.Count && inputs.Count < 10) AddBox(); if (next < inputs.Count) inputs[next].Focus(FocusState.Programmatic); } }
                finally { updating = false; }
            };
        }
        for (int i = 0; i < 8; i++) AddBox();
        content.Children.Add(boxes); content.Children.Add(Label("Enter the 6–10 digit verification code.")); var status = Label(""); content.Children.Add(status);
        var dialog = new ContentDialog { XamlRoot = root.XamlRoot, Title = "Security recovery gateway", Content = content, PrimaryButtonText = "Verify code", SecondaryButtonText = "Resend email", CloseButtonText = "Back to admin sign-in" };
        bool verified = false;
        dialog.PrimaryButtonClick += async (_, args) => { args.Cancel = true; var deferral = args.GetDeferral(); try { var code = string.Concat(inputs.Select(i => i.Text)); if (code.Length is < 6 or > 10 || !code.All(char.IsAsciiDigit)) { status.Text = "Enter a 6–10 digit code."; return; } status.Text = "Verifying…"; await recovery.RecoverMfa("verify", details.Email.Trim(), details.Password, code); verified = true; args.Cancel = false; } catch (Exception ex) { status.Text = ex.Message; } finally { deferral.Complete(); } };
        dialog.SecondaryButtonClick += async (_, args) => { args.Cancel = true; var deferral = args.GetDeferral(); try { status.Text = "Sending…"; await recovery.RecoverMfa("send", details.Email.Trim(), details.Password); status.Text = "A new code was requested."; } catch (Exception ex) { status.Text = ex.Message; } finally { deferral.Complete(); } };
        await dialog.ShowAsync(); return verified;
    }
}
