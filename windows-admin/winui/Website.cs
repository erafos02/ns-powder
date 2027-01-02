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
        var layout = new Grid { Margin = new Thickness(24, 20, 24, 20), RowSpacing = 14 };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        var headings = Column(4);
        headings.Children.Add(new TextBlock { Text = "NUTRINSPORTS   /   WEBSITE FILES", Foreground = Brush("#FFCC18"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        headings.Children.Add(new TextBlock { Text = "Website files", FontSize = 30, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        headings.Children.Add(new TextBlock { Text = "Edit the website files on this computer.", Foreground = Brush("#ADADB7") });
        layout.Children.Add(headings);

        var folderPanel = Column(8);
        folderPanel.Children.Add(new TextBlock { Text = "WEBSITE FOLDER", Foreground = Brush("#ADADB7"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var folderRow = new Grid { ColumnSpacing = 12 };
        folderRow.ColumnDefinitions.Add(new ColumnDefinition()); folderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var folderLabel = Label(siteFolder ?? "Choose the website folder."); folderLabel.VerticalAlignment = VerticalAlignment.Center; folderRow.Children.Add(folderLabel);
        var choose = Action("Choose folder"); Grid.SetColumn(choose, 1); folderRow.Children.Add(choose); folderPanel.Children.Add(folderRow);
        folderPanel.Children.Add(new TextBlock { Text = "Save changes locally, then deploy through your hosting provider.", Foreground = Brush("#ADADB7"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        var folderCard = Card(folderPanel); Grid.SetRow(folderCard, 1); layout.Children.Add(folderCard);

        var body = new Grid { ColumnSpacing = 16 };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(245) }); body.ColumnDefinitions.Add(new ColumnDefinition());
        var listPanel = new Grid { RowSpacing = 10 };
        listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); listPanel.RowDefinitions.Add(new RowDefinition());
        var listHeading = Column(5);
        listHeading.Children.Add(new TextBlock { Text = "FILES & ASSETS", Foreground = Brush("#FFCC18"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        listHeading.Children.Add(Heading("Website files")); listPanel.Children.Add(listHeading);
        var fileList = new ListView { HorizontalContentAlignment = HorizontalAlignment.Stretch }; Grid.SetRow(fileList, 1); listPanel.Children.Add(fileList);
        body.Children.Add(Card(listPanel));

        var editPanel = new Grid { RowSpacing = 10 };
        editPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); editPanel.RowDefinitions.Add(new RowDefinition()); editPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var editHeader = new Grid { ColumnSpacing = 10 };
        editHeader.ColumnDefinitions.Add(new ColumnDefinition()); editHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); editHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var selectedLabel = Heading(siteFile ?? "No file selected"); selectedLabel.VerticalAlignment = VerticalAlignment.Center; editHeader.Children.Add(selectedLabel);
        var files = new ComboBox { Width = 200 }; Grid.SetColumn(files, 1); editHeader.Children.Add(files);
        var save = Primary("Save file"); Grid.SetColumn(save, 2); editHeader.Children.Add(save); editPanel.Children.Add(editHeader);
        var editor = new TextBox { Text = siteText ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas"), VerticalAlignment = VerticalAlignment.Stretch };
        ScrollViewer.SetVerticalScrollBarVisibility(editor, ScrollBarVisibility.Auto); ScrollViewer.SetHorizontalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        Grid.SetRow(editor, 1); editPanel.Children.Add(editor);
        var saveStatus = new TextBlock { Foreground = Brush("#ADADB7"), FontSize = 12 };
        Grid.SetRow(saveStatus, 2); editPanel.Children.Add(saveStatus);
        var editorCard = Card(editPanel); Grid.SetColumn(editorCard, 1); body.Children.Add(editorCard);
        Grid.SetRow(body, 2); layout.Children.Add(body);
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(layout);

        bool changing = true;
        void UpdateStatus() { selectedLabel.Text = siteFile ?? "No file selected"; saveStatus.Text = siteFile is null ? "Choose a website folder and file." : siteDirty ? "Unsaved changes" : "File saved locally"; }
        void Populate() { files.Items.Clear(); fileList.Items.Clear(); if (siteFolder is not null) foreach (var name in SiteFiles.Where(f => File.Exists(Path.Combine(siteFolder, f)))) { files.Items.Add(name); fileList.Items.Add(name); } files.SelectedItem = siteFile; fileList.SelectedItem = siteFile; UpdateStatus(); }
        Populate(); changing = false;
        editor.KeyDown += (_, args) => { if (args.Key == Windows.System.VirtualKey.Tab) { int at = editor.SelectionStart; editor.Text = editor.Text.Remove(at, editor.SelectionLength).Insert(at, "\t"); editor.SelectionStart = at + 1; args.Handled = true; } };
        editor.TextChanged += (_, _) => { if (!changing) { siteText = editor.Text; siteDirty = true; UpdateStatus(); } };
        fileList.SelectionChanged += (_, _) => { if (!changing && fileList.SelectedItem is string selected) files.SelectedItem = selected; };
        files.SelectionChanged += async (_, _) =>
        {
            if (changing || files.SelectedItem is not string selected || siteFolder is null || selected == siteFile) return;
            if (siteDirty && !await ConfirmDiscardSite()) { changing = true; files.SelectedItem = siteFile; fileList.SelectedItem = siteFile; changing = false; return; }
            try { var text = await File.ReadAllTextAsync(Path.Combine(siteFolder, selected)); changing = true; editor.Text = text; fileList.SelectedItem = selected; changing = false; siteText = text; siteFile = selected; siteDirty = false; UpdateStatus(); }
            catch (Exception ex) { changing = true; files.SelectedItem = siteFile; fileList.SelectedItem = siteFile; changing = false; await Message("Could not open file", ex.Message); }
        };
        choose.Click += async (_, _) => await Run(async () => { if (siteDirty && !await ConfirmDiscardSite()) return; var picker = new FolderPicker(); picker.FileTypeFilter.Add("*"); WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this)); var folder = await picker.PickSingleFolderAsync(); if (folder is null) return; if (!File.Exists(Path.Combine(folder.Path, "index.html")) || !File.Exists(Path.Combine(folder.Path, "catalog.js"))) throw new ArgumentException("Choose the folder containing index.html and catalog.js."); siteFolder = folder.Path; siteFile = null; siteText = ""; siteDirty = false; folderLabel.Text = siteFolder; changing = true; editor.Text = ""; Populate(); changing = false; });
        save.Click += async (_, _) => await Run(async () => { if (siteFolder is null || siteFile is null) throw new InvalidOperationException("Choose a website folder and file first."); await File.WriteAllTextAsync(Path.Combine(siteFolder, siteFile), editor.Text, new UTF8Encoding(false)); siteText = editor.Text; siteDirty = false; UpdateStatus(); workspaceNotice.Text = "File saved locally."; });
        return Task.CompletedTask;
    }

    private async Task<bool> ConfirmDiscardSite() => await new ContentDialog { XamlRoot = root.XamlRoot, Title = "Unsaved changes", Content = "Discard unsaved website file changes?", PrimaryButtonText = "Discard", CloseButtonText = "Cancel" }.ShowAsync() == ContentDialogResult.Primary;
}
