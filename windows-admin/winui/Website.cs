using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text;
using Windows.Storage.Pickers;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private static readonly string[] SiteFiles = ["index.html", "about.html", "products.html", "contact.html", "checkout.html", "account.html", "styles.css", "script.js", "slideshow.js", "page-content.js", "contact-methods.js", "catalog.js", "checkout.js", "account.js", "supabase-config.js"];
    private string? siteFolder, siteFile, siteText;
    private bool siteDirty;

    private Task OpenWebsite()
    {
        var panel = Column(); panel.Children.Add(Heading("Website Files"));
        var folderLabel = Label(siteFolder ?? "Choose the website folder."); panel.Children.Add(folderLabel);
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; var choose = Action("Choose folder"); var files = new ComboBox { Width = 240 }; var save = Primary("Save file"); toolbar.Children.Add(choose); toolbar.Children.Add(files); toolbar.Children.Add(save); panel.Children.Add(toolbar);
        panel.Children.Add(Label("Changes are saved locally. Deploy the website to publish them.", 12));
        var editor = new TextBox { Text = siteText ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Height = 500, FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas") }; panel.Children.Add(editor);
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(Card(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }));
        bool changing = true;
        void Populate() { files.Items.Clear(); if (siteFolder is not null) foreach (var file in SiteFiles.Where(f => File.Exists(Path.Combine(siteFolder, f)))) files.Items.Add(file); files.SelectedItem = siteFile; }
        Populate(); changing = false;
        editor.KeyDown += (_, args) => { if (args.Key == Windows.System.VirtualKey.Tab) { int at = editor.SelectionStart; editor.Text = editor.Text.Remove(at, editor.SelectionLength).Insert(at, "\t"); editor.SelectionStart = at + 1; args.Handled = true; } };
        editor.TextChanged += (_, _) => { if (!changing) { siteText = editor.Text; siteDirty = true; } };
        files.SelectionChanged += async (_, _) => { if (changing || files.SelectedItem is not string selected || siteFolder is null || selected == siteFile) return; if (siteDirty && !await ConfirmDiscardSite()) { changing = true; files.SelectedItem = siteFile; changing = false; return; } try { var text = await File.ReadAllTextAsync(Path.Combine(siteFolder, selected)); changing = true; editor.Text = text; changing = false; siteText = text; siteFile = selected; siteDirty = false; } catch (Exception ex) { changing = true; files.SelectedItem = siteFile; changing = false; await Message("Could not open file", ex.Message); } };
        choose.Click += async (_, _) => await Run(async () => { if (siteDirty && !await ConfirmDiscardSite()) return; var picker = new FolderPicker(); picker.FileTypeFilter.Add("*"); WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this)); var folder = await picker.PickSingleFolderAsync(); if (folder is null) return; if (!File.Exists(Path.Combine(folder.Path, "index.html")) || !File.Exists(Path.Combine(folder.Path, "catalog.js"))) throw new ArgumentException("Choose the folder containing index.html and catalog.js."); siteFolder = folder.Path; siteFile = null; siteText = ""; siteDirty = false; folderLabel.Text = siteFolder; changing = true; editor.Text = ""; Populate(); changing = false; });
        save.Click += async (_, _) => await Run(async () => { if (siteFolder is null || siteFile is null) throw new InvalidOperationException("Choose a website folder and file first."); await File.WriteAllTextAsync(Path.Combine(siteFolder, siteFile), editor.Text, new UTF8Encoding(false)); siteText = editor.Text; siteDirty = false; workspaceNotice.Text = "File saved locally."; });
        return Task.CompletedTask;
    }

    private async Task<bool> ConfirmDiscardSite() => await new ContentDialog { XamlRoot = root.XamlRoot, Title = "Unsaved changes", Content = "Discard unsaved website file changes?", PrimaryButtonText = "Discard", CloseButtonText = "Cancel" }.ShowAsync() == ContentDialogResult.Primary;
}
