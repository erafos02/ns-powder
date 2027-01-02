using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Globalization;
using System.Text.Json.Nodes;
using Windows.ApplicationModel.DataTransfer;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private async Task OpenDirectory(string table, string page = "about")
    {
        var current = client ?? throw new InvalidOperationException("Sign in first.");
        var rows = table == "page_content" ? await PageContentService.Load(current, page) : table == "contact_methods" ? await ContactMethodService.Load(current) : await current.GetAll(table, "select=*&order=sort_order.asc,id.asc");
        var left = Column(); left.Children.Add(Heading(table switch { "categories" => "Category Directory", "slides" => "Homepage Slides", "page_content" => "Content Sections Directory", _ => "Contact Methods" }));
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var filter = Input("Search..."); filter.Width = 210; controls.Children.Add(filter);
        var refresh = Action("Refresh"); var add = Primary("+ New"); controls.Children.Add(refresh); controls.Children.Add(add); left.Children.Add(controls);
        if (table == "page_content") { var pages = new ComboBox(); pages.Items.Add("about"); pages.Items.Add("contact"); pages.SelectedItem = page; pages.SelectionChanged += async (_, _) => { if (pages.SelectedItem is string target && target != page) await Run(() => OpenDirectory(table, target)); }; left.Children.Add(pages); }
        var list = new ListView { AllowDrop = true, CanDragItems = true, SelectionMode = ListViewSelectionMode.Single, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        left.Children.Add(list);
        var right = Column(8); right.Children.Add(Heading("Edit Details"));
        var fields = new Dictionary<string, TextBox>();
        void Field(string id, string title, bool multiline = false) { var input = Input(); input.AcceptsReturn = multiline; if (multiline) input.Height = 80; fields[id] = input; AddField(right, title, input); }
        ComboBox? kind = null;
        if (table is "page_content" or "contact_methods") { kind = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }; foreach (var option in table == "page_content" ? new[] { "intro", "section", "faq" } : new[] { "whatsapp", "instagram", "email", "other" }) kind.Items.Add(option); kind.SelectedIndex = 0; AddField(right, "Type", kind); }
        Field(table == "categories" ? "name" : "title", table == "categories" ? "Category Name" : "Title / Heading");
        if (table == "page_content") Field("body", "Text content", true);
        if (table == "contact_methods") { Field("description", "Description"); Field("contact_value", "Contact detail"); Field("badge", "Badge (optional)"); Field("note", "Note (optional)"); Field("action_label", "Button label"); Field("link_url", "HTTPS link or mailto address"); }
        if (table == "slides") Field("link_url", "Link URL (optional)");
        Field("sort_order", "Display order (lowest first)");
        var preview = new Image { Width = 200, Height = 100, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };
        var imageLabel = Label("No image selected", 12); var chooseImage = Action("Choose image"); var removeImage = Action("Remove image");
        if (table is "categories" or "slides") { right.Children.Add(preview); right.Children.Add(imageLabel); right.Children.Add(chooseImage); right.Children.Add(removeImage); }
        var visible = new CheckBox { Content = "Visible in store" }; if (table != "page_content") right.Children.Add(visible);
        var save = Primary("Save changes"); var delete = Action("Delete"); right.Children.Add(save); right.Children.Add(delete);
        if (table == "slides")
        {
            var settings = await current.GetAll("slideshow_settings", "select=autoplay_enabled,interval_seconds&id=eq.true");
            if (settings.Count == 1) { var autoplay = new CheckBox { Content = "Automatically advance slides", IsChecked = (bool?)settings[0]["autoplay_enabled"] == true }; var seconds = Input(); seconds.Text = settings[0]["interval_seconds"]?.ToString() ?? "6"; var update = Action("Update playback settings"); right.Children.Add(autoplay); AddField(right, "Seconds per slide (2–120)", seconds); right.Children.Add(update); update.Click += async (_, _) => await Run(async () => { if (!int.TryParse(seconds.Text, out int n) || n is < 2 or > 120) throw new ArgumentException("Choose 2–120 seconds."); var result = await current.Request("/rest/v1/slideshow_settings?id=eq.true", HttpMethod.Patch, new { autoplay_enabled = autoplay.IsChecked == true, interval_seconds = n }, true) as JsonArray; if (result?.Count != 1) throw new InvalidOperationException("Could not save slideshow settings."); }); }
        }
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(TwoColumns(Card(left), Card(new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto })));
        JsonObject? selected = null; string? imagePath = null; string? filePath = null;
        void Clear() { selected = null; foreach (var pair in fields) pair.Value.Text = pair.Key == "sort_order" ? "0" : ""; if (kind is not null) kind.SelectedIndex = 0; visible.IsChecked = false; imagePath = filePath = null; preview.Source = null; imageLabel.Text = "No image selected"; }
        void Populate() { list.Items.Clear(); Clear(); foreach (var row in rows.Where(r => (r[table == "categories" ? "name" : "title"]?.ToString() ?? "").Contains(filter.Text, StringComparison.OrdinalIgnoreCase))) list.Items.Add(new ListViewItem { Tag = row, Content = $"⋮⋮     {row[table == "categories" ? "name" : "title"]}     {row["sort_order"]}     {row["kind"]}  {((bool?)row["active"] == true ? "Visible" : "")}" }); }
        filter.TextChanged += (_, _) => Populate(); refresh.Click += async (_, _) => await Run(() => OpenDirectory(table, page)); add.Click += (_, _) => { list.SelectedItem = null; Clear(); };
        list.SelectionChanged += async (_, _) => { if (list.SelectedItem is not ListViewItem item || item.Tag is not JsonObject row) return; selected = row; foreach (var field in fields) field.Value.Text = row[field.Key]?.ToString() ?? ""; if (kind is not null) kind.SelectedItem = row["kind"]?.ToString(); visible.IsChecked = (bool?)row["active"] == true; filePath = null; imagePath = row["image_path"]?.ToString(); imageLabel.Text = imagePath ?? "No image selected"; preview.Source = null; if (imagePath is not null) { try { var bitmap = await LoadPreview(new Uri(current.PublicImageUrl(table, imagePath))); if (selected == row && filePath is null) preview.Source = bitmap; } catch { if (selected == row) imageLabel.Text = "Existing image (preview unavailable)"; } } };
        chooseImage.Click += async (_, _) => await Run(async () => { var path = await PickImage(); if (path is null) return; var image = await ProductImage.ReadAsync(path); filePath = path; imageLabel.Text = Path.GetFileName(path); preview.Source = await BitmapFromPng(image.PreviewPng); });
        removeImage.Click += (_, _) => { filePath = imagePath = null; preview.Source = null; imageLabel.Text = "No image selected"; };
        list.DragItemsStarting += (_, args) => { if (args.Items.FirstOrDefault() is ListViewItem item && item.Tag is JsonObject row) args.Data.SetText(row["id"]!.ToString()); };
        list.DragOver += (_, args) => { args.AcceptedOperation = DataPackageOperation.Move; };
        list.Drop += async (_, args) => { if (!args.DataView.Contains(StandardDataFormats.Text)) return; var source = await args.DataView.GetTextAsync(); var pos = args.GetPosition(list); var target = list.Items.Cast<ListViewItem>().FirstOrDefault(item => { var p = item.TransformToVisual(list).TransformPoint(new Windows.Foundation.Point(0, 0)); return pos.Y >= p.Y && pos.Y < p.Y + item.ActualHeight; }); if (target?.Tag is not JsonObject row || !Guid.TryParse(source, out var sourceId) || !Guid.TryParse(row["id"]?.ToString(), out var targetId) || sourceId == targetId) return; bool after = pos.Y >= target.TransformToVisual(list).TransformPoint(new Windows.Foundation.Point(0, target.ActualHeight / 2)).Y; await Run(async () => { await current.Request("/rest/v1/rpc/move_directory_item", HttpMethod.Post, new { p_directory = table, p_item = sourceId, p_before = targetId, p_page = table == "page_content" ? page : null, p_after = after }); await OpenDirectory(table, page); }); };
        save.Click += async (_, _) => await Run(async () => {
            Guid? id = selected is null ? null : Guid.Parse(selected["id"]!.ToString()); string V(string field) => fields[field].Text;
            if (table == "page_content") await PageContentService.Save(current, id, page, kind?.SelectedItem?.ToString() ?? "", V("title"), V("body"), V("sort_order"));
            else if (table == "contact_methods") await ContactMethodService.Save(current, id, new ContactMethodInput(kind?.SelectedItem?.ToString() ?? "", V("title"), V("description"), V("contact_value"), V("badge"), V("note"), V("action_label"), V("link_url"), V("sort_order"), visible.IsChecked == true));
            else { var title = V(table == "categories" ? "name" : "title").Trim(); if (title.Length is < 1 or > 150) throw new ArgumentException("Enter a name between 1 and 150 characters."); if (!int.TryParse(V("sort_order"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)) throw new ArgumentException("Enter a whole number for display order."); string? link = table == "slides" ? V("link_url").Trim() : null; if (link is { Length: > 0 } && (link.Length > 2048 || !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))) throw new ArgumentException("Enter an HTTP or HTTPS link."); if (table == "slides" && filePath is null && imagePath is null) throw new ArgumentException("Choose an image first."); if (filePath is not null) { imagePath = table == "slides" ? await current.UploadSlide(filePath) : await current.UploadCategory(filePath); filePath = null; }
                object payload = table == "categories" ? new { name = title, image_path = imagePath, sort_order = order, active = visible.IsChecked == true } : new { title, image_path = imagePath, link_url = string.IsNullOrEmpty(link) ? null : link, sort_order = order, active = visible.IsChecked == true };
                var result = await current.Request(id.HasValue ? $"/rest/v1/{table}?id=eq.{id}" : $"/rest/v1/{table}", id.HasValue ? HttpMethod.Patch : HttpMethod.Post, payload, true) as JsonArray; if (result?.Count != 1) throw new InvalidOperationException("Could not save. Refresh and try again."); }
            await OpenDirectory(table, page);
        });
        delete.Click += async (_, _) => await Run(async () => { if (selected is null) throw new InvalidOperationException("Select an item first."); var id = Guid.Parse(selected["id"]!.ToString()); if (!await Confirm(table == "categories" ? "Delete this category? Its products will become uncategorized." : "Delete this item?")) return; if (table == "page_content") await PageContentService.Delete(current, id, page); else if (table == "contact_methods") await ContactMethodService.Delete(current, id); else { var result = await current.Request($"/rest/v1/{table}?id=eq.{id}", HttpMethod.Delete, returnRepresentation: true) as JsonArray; if (result?.Count != 1) throw new InvalidOperationException("Could not delete item."); } await OpenDirectory(table, page); });
        Clear(); Populate();
    }
}
