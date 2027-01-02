using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Text.Json.Nodes;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;

namespace NutrinSports.Admin;

internal sealed partial class AdminWindow
{
    private readonly Grid workspaceBody = new();
    private Grid? workspaceLayout;
    private TextBlock workspaceNotice = Label("Ready", 12);
    private Button orderAlert = Action("New orders: —");
    private bool loadingOrderAlert;
    private List<JsonObject> categoryRows = [];
    private readonly Dictionary<string, string> categoryNames = new();

    private void ShowWorkspace(string user)
    {
        workspaceNotice = Label("Ready", 12);
        SetLoginEnabled(true);
        loginPanel?.Children.Clear();
        loginPanel = null;
        root.Children.Clear();
        workspaceLayout?.Children.Remove(workspaceBody);
        var layout = new Grid(); workspaceLayout = layout;
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        var header = new Grid { Padding = new Thickness(20, 12, 20, 12), Background = Brush("#19191E") };
        header.ColumnDefinitions.Add(new ColumnDefinition()); header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24 };
        brand.Children.Add(new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/nutrinsports-logo.png")), Width = 105, Height = 55 });
        brand.Children.Add(new TextBlock { Text = "ADMIN CONSOLE", FontSize = 19, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        brand.Children.Add(workspaceNotice); header.Children.Add(brand);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        orderAlert = Action("New orders: —"); orderAlert.Click += async (_, _) => await Run(OpenOrders); actions.Children.Add(orderAlert);
        actions.Children.Add(Label(user));
        var restore = Action("F11 Full screen"); restore.Click += (_, _) => ToggleFullScreen(); actions.Children.Add(restore);
        var exit = Action("Close"); exit.Click += (_, _) => Close(); actions.Children.Add(exit);
        var logout = Action("Sign out"); logout.Click += async (_, _) => { if (busy || (siteDirty && !await ConfirmDiscardSite())) return; string message = "Signed out."; try { if (client is not null) await client.SignOutCurrent(); } catch { message = "Signed out locally. The server session could not be revoked; its token may remain valid until expiry."; } client?.Dispose(); client = null; siteFolder = siteFile = siteText = null; siteDirty = false; signedInEmail = ""; ResetSignInFields(); ShowSignIn(); notice.Text = message; }; actions.Children.Add(logout);
        Grid.SetColumn(actions, 1); header.Children.Add(actions); layout.Children.Add(header);
        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Padding = new Thickness(20, 5, 20, 5), Background = Brush("#151519") };
        void Tab(string name, Func<Task> open) { var button = Action(name); button.Click += async (_, _) => await Run(open); nav.Children.Add(button); }
        Tab("Overview", OpenOverview);
        Tab("Products", OpenProducts);
        Tab("Categories", () => OpenDirectory("categories"));
        Tab("Slides", () => OpenDirectory("slides"));
        Tab("Orders", OpenOrders);
        Tab("Page content", () => OpenDirectory("page_content"));
        Tab("Contact methods", () => OpenDirectory("contact_methods"));
        Tab("Website files", OpenWebsite);
        Tab("Settings", OpenSecurity);
        Grid.SetRow(nav, 1); layout.Children.Add(nav); Grid.SetRow(workspaceBody, 2); layout.Children.Add(workspaceBody); root.Children.Add(layout);

    }

    private async Task OpenOverview()
    {
        if (client is not { } current) return;
        var panel = Column(18);
        panel.Margin = new Thickness(24);
        var header = new Grid { ColumnSpacing = 16 };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var headings = Column(4);
        headings.Children.Add(new TextBlock { Text = "NUTRINSPORTS   /   DASHBOARD", Foreground = Brush("#FFCC18"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        headings.Children.Add(new TextBlock { Text = "Store overview", FontSize = 30, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        headings.Children.Add(new TextBlock { Text = "Your catalog and orders, at a glance.", Foreground = Brush("#ADADB7") });
        header.Children.Add(headings);
        var refresh = Primary("↻  Refresh overview"); refresh.HorizontalAlignment = HorizontalAlignment.Right;
        refresh.Click += async (_, _) => await Run(OpenOverview); Grid.SetColumn(refresh, 1); header.Children.Add(refresh); panel.Children.Add(header);

        var metrics = new Grid { ColumnSpacing = 14 };
        for (int i = 0; i < 4; i++) metrics.ColumnDefinitions.Add(new ColumnDefinition());
        var metricValues = new List<TextBlock>();
        var names = new[] { "PRODUCTS", "ACTIVE PRODUCTS", "CATEGORIES", "TOTAL ORDERS" };
        var hints = new[] { "Items in your catalog", "Visible in the store", "Organized collections", "Orders received" };
        for (int i = 0; i < names.Length; i++)
        {
            var content = Column(9);
            content.Children.Add(new TextBlock { Text = names[i], FontSize = 12, Foreground = Brush("#ADADB7"), TextWrapping = TextWrapping.Wrap });
            var value = new TextBlock { Text = "—", FontSize = 34, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; metricValues.Add(value); content.Children.Add(value);
            content.Children.Add(new TextBlock { Text = hints[i], Foreground = Brush("#ADADB7"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
            var card = Card(content); Grid.SetColumn(card, i); metrics.Children.Add(card);
        }
        panel.Children.Add(metrics);
        var details = new Grid { ColumnSpacing = 14 };
        details.ColumnDefinitions.Add(new ColumnDefinition()); details.ColumnDefinitions.Add(new ColumnDefinition());
        var orderPanel = Column(10);
        orderPanel.Children.Add(new TextBlock { Text = "ORDER ATTENTION", Foreground = Brush("#ADADB7"), FontSize = 12 });
        orderPanel.Children.Add(Heading("Orders to review"));
        var orderValue = new TextBlock { Text = "— new orders", Foreground = Brush("#FFCC18") }; orderPanel.Children.Add(orderValue);
        orderPanel.Children.Add(new TextBlock { Text = "Review and update incoming orders.", Foreground = Brush("#ADADB7"), TextWrapping = TextWrapping.Wrap });
        var orderButton = Action("View orders  →"); orderButton.Click += async (_, _) => await Run(OpenOrders); orderPanel.Children.Add(orderButton);
        details.Children.Add(Card(orderPanel));
        var catalogPanel = Column(10);
        catalogPanel.Children.Add(new TextBlock { Text = "CATALOG", Foreground = Brush("#ADADB7"), FontSize = 12 });
        catalogPanel.Children.Add(Heading("Product visibility"));
        var activeValue = new TextBlock { Text = "— active products", Foreground = Brush("#FFCC18") }; catalogPanel.Children.Add(activeValue);
        catalogPanel.Children.Add(new TextBlock { Text = "Manage the items and categories in your store.", Foreground = Brush("#ADADB7"), TextWrapping = TextWrapping.Wrap });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var productsButton = Action("Products  →"); productsButton.Click += async (_, _) => await Run(OpenProducts); actions.Children.Add(productsButton);
        var categoriesButton = Action("Categories  →"); categoriesButton.Click += async (_, _) => await Run(() => OpenDirectory("categories")); actions.Children.Add(categoriesButton);
        catalogPanel.Children.Add(actions);
        var catalog = Card(catalogPanel); Grid.SetColumn(catalog, 1); details.Children.Add(catalog); panel.Children.Add(details);
        var status = new TextBlock { Text = "Loading store data…", Foreground = Brush("#ADADB7"), TextWrapping = TextWrapping.Wrap }; panel.Children.Add(status);
        workspaceBody.Children.Clear();
        workspaceBody.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        refresh.IsEnabled = false;
        try
        {
            var counts = await current.LoadOverview();
            if (!ReferenceEquals(client, current)) return;
            metricValues[0].Text = counts.Products.ToString("N0"); metricValues[1].Text = counts.ActiveProducts.ToString("N0");
            metricValues[2].Text = counts.Categories.ToString("N0"); metricValues[3].Text = counts.Orders.ToString("N0");
            orderValue.Text = $"{counts.NewOrders:N0} new orders";
            activeValue.Text = $"{counts.ActiveProducts:N0} of {counts.Products:N0} products active";
            status.Text = "Store data loaded";
        }
        catch { if (ReferenceEquals(client, current)) status.Text = "Could not load overview. Select Refresh overview to try again."; }
        finally { refresh.IsEnabled = true; }
    }

    private async Task RefreshOrderAlert()
    {
        if (client is null || loadingOrderAlert || busy) return;
        loadingOrderAlert = true; var current = client;
        try { var orders = await current.GetAll("orders", "select=id&status=eq.new&order=id.asc"); if (ReferenceEquals(client, current)) orderAlert.Content = $"New orders: {orders.Count}"; }
        catch { if (ReferenceEquals(client, current)) orderAlert.Content = "New orders: —"; }
        finally { loadingOrderAlert = false; }
    }

    private async Task Run(Func<Task> work)
    {
        if (busy) return;
        busy = true; workspaceNotice.Text = "Working…";
        try { await work(); workspaceNotice.Text = "Ready"; }
        catch (Exception ex) { workspaceNotice.Text = "Could not complete action"; await Message("Administration", ex.Message); }
        finally { busy = false; }
    }

    private Grid TwoColumns(FrameworkElement left, FrameworkElement right)
    {
        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 20 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.Children.Add(left); Grid.SetColumn(right, 1); grid.Children.Add(right); return grid;
    }
    private static Border Card(UIElement child) => new() { Background = Brush("#19191E"), BorderBrush = Brush("#393940"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(18), Child = child };
    private static TextBlock Heading(string value) => new() { Text = value, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
    private static TextBox Input(string placeholder = "") => new() { PlaceholderText = placeholder, HorizontalAlignment = HorizontalAlignment.Stretch };
    private static async Task<BitmapImage> BitmapFromPng(byte[] png)
    {
        using var stream = new InMemoryRandomAccessStream();
        using var writer = new DataWriter(stream.GetOutputStreamAt(0));
        writer.WriteBytes(png); await writer.StoreAsync(); await writer.FlushAsync();
        var bitmap = new BitmapImage(); await bitmap.SetSourceAsync(stream); return bitmap;
    }
    private static async Task<BitmapImage> LoadPreview(Uri uri)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead); response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image is too large.");
        using var input = await response.Content.ReadAsStreamAsync(); using var output = new MemoryStream();
        var buffer = new byte[81920]; int read;
        while ((read = await input.ReadAsync(buffer)) > 0) { if (output.Length + read > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image is too large."); output.Write(buffer, 0, read); }
        var png = await Task.Run(() => ImagePreviewDecoder.ToPng(output.ToArray())); return await BitmapFromPng(png);
    }
    private async Task<string?> PickImage()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".jpg"); picker.FileTypeFilter.Add(".jpeg"); picker.FileTypeFilter.Add(".png"); picker.FileTypeFilter.Add(".webp");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        return (await picker.PickSingleFileAsync())?.Path;
    }
    private async Task<bool> Confirm(string text, string action = "Delete") => await new ContentDialog { XamlRoot = root.XamlRoot, Title = "Confirm", Content = text, PrimaryButtonText = action, CloseButtonText = "Cancel" }.ShowAsync() == ContentDialogResult.Primary;

    private static Grid ProductColumns()
    {
        var columns = new Grid { ColumnSpacing = 10, Padding = new Thickness(6, 6, 6, 6) };
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        return columns;
    }

    private static Grid ProductListContent(JsonObject? product)
    {
        var row = ProductColumns(); bool header = product is null;
        string[] labels = header ? ["PRODUCT NAME", "PRICE (INR)", "STATUS", "STOCK"] :
            [product!["name"]?.ToString() ?? "", "₹" + (product["price"]?.ToString() ?? ""),
             (bool?)product["active"] == true ? "Active" : "Inactive", product["stock_quantity"] is null ? "—" : product["stock_quantity"] + " units"];
        for (int i = 0; i < labels.Length; i++)
        {
            var label = new TextBlock { Text = labels[i], TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center, FontSize = header ? 11 : 13,
                Foreground = header ? Brush("#ADADB7") : i == 2 ? Brush(labels[i] == "Active" ? "#5CCF8B" : "#ADADB7") : Brush("#F3F3F5") };
            Grid.SetColumn(label, i); row.Children.Add(label);
        }
        return row;
    }

    private async Task OpenProducts()
    {
        var current = client ?? throw new InvalidOperationException("Sign in first.");
        categoryRows = await current.GetAll("categories", "select=*&order=sort_order.asc,name.asc,id.asc");
        categoryNames.Clear(); foreach (var c in categoryRows) categoryNames[c["id"]!.ToString()] = c["name"]?.ToString() ?? "";
        var rows = await ProductService.Load(current);
        var listPanel = Column(12);
        listPanel.Children.Add(new TextBlock { Text = "NUTRINSPORTS   /   CATALOG", Foreground = Brush("#FFCC18"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        listPanel.Children.Add(Heading($"Product Catalog   ({rows.Count} items)"));
        listPanel.Children.Add(new TextBlock { Text = "Manage your store inventory.", Foreground = Brush("#ADADB7"), FontSize = 12 });
        var actionsBar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var refresh = Action("↻  Refresh"); actionsBar.Children.Add(refresh); var create = Primary("+ New Product"); actionsBar.Children.Add(create); listPanel.Children.Add(actionsBar);
        var filters = new Grid { ColumnSpacing = 8 };
        filters.ColumnDefinitions.Add(new ColumnDefinition()); filters.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        var search = Input("Search products..."); filters.Children.Add(search);
        var categoryFilter = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }; categoryFilter.Items.Add("All categories"); foreach (var c in categoryRows) categoryFilter.Items.Add(c["name"]?.ToString() ?? ""); categoryFilter.SelectedIndex = 0;
        Grid.SetColumn(categoryFilter, 1); filters.Children.Add(categoryFilter); listPanel.Children.Add(filters);
        var list = new ListView { HorizontalContentAlignment = HorizontalAlignment.Stretch, SelectionMode = ListViewSelectionMode.Single };
        listPanel.Children.Add(ProductListContent(null));
        listPanel.Children.Add(list);
        var pagination = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; var previous = Action("‹ Previous"); var pageLabel = Label(""); var next = Action("Next ›"); pagination.Children.Add(previous); pagination.Children.Add(pageLabel); pagination.Children.Add(next); listPanel.Children.Add(pagination); int pageIndex = 0;
        var editor = Column(8);
        editor.Children.Add(new TextBlock { Text = "CATALOG   /   PRODUCT DETAILS", Foreground = Brush("#FFCC18"), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        editor.Children.Add(Heading("Product details"));
        editor.Children.Add(new TextBlock { Text = "Create or update an item in your store.", Foreground = Brush("#ADADB7"), TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        editor.Children.Add(new TextBlock { Text = "PRODUCT INFORMATION", Foreground = Brush("#ADADB7"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) });
        var name = Input(); var number = Input("Product number (optional)"); var description = Input(); description.AcceptsReturn = true; description.Height = 70;
        var price = Input(); var original = Input(); var stock = Input("Not recorded");
        AddField(editor, "Product Name", name); AddField(editor, "Product Number", number); AddField(editor, "Description", description); AddField(editor, "Price (INR)", price); AddField(editor, "Original Price (Optional)", original); AddField(editor, "Stock quantity (Optional)", stock);
        var preview = new Image { Width = 100, Height = 100, HorizontalAlignment = HorizontalAlignment.Left, Stretch = Stretch.Uniform };
        var imageInfo = Label("Recommended: 1200 × 1200 px, JPG, PNG or WebP, up to 10 MB", 12); var upload = Action("Choose image"); var remove = Action("Remove image");
        editor.Children.Add(new TextBlock { Text = "PRODUCT IMAGE", Foreground = Brush("#ADADB7"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) });
        editor.Children.Add(preview); editor.Children.Add(imageInfo); var imageActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; imageActions.Children.Add(upload); imageActions.Children.Add(remove); editor.Children.Add(imageActions);
        editor.Children.Add(new TextBlock { Text = "STORE VISIBILITY", Foreground = Brush("#ADADB7"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) });
        var category = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }; category.Items.Add("No category"); foreach (var c in categoryRows) category.Items.Add(c["name"]?.ToString() ?? ""); category.SelectedIndex = 0; AddField(editor, "Category", category);
        var active = new CheckBox { Content = "Visible in store" }; editor.Children.Add(active); var save = Primary("Save Product"); var delete = Action("Delete Product"); editor.Children.Add(save); editor.Children.Add(delete);
        editor.Children.Add(Label("Products used in orders cannot be deleted; hide them instead. Recorded stock does not change checkout.", 12));
        var editorScroll = new ScrollViewer { Content = editor, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        workspaceBody.Children.Clear(); workspaceBody.Children.Add(TwoColumns(Card(listPanel), Card(editorScroll)));
        JsonObject? selected = null; string? imageUrl = null; ProductImage? selectedImage = null; string? uploadedUrl = null;
        void Clear() { selected = null; name.Text = number.Text = description.Text = price.Text = original.Text = stock.Text = ""; category.SelectedIndex = 0; active.IsChecked = false; imageUrl = null; selectedImage = null; uploadedUrl = null; preview.Source = null; }
        void RefreshList() { var categoryId = categoryFilter.SelectedIndex > 0 ? categoryRows[categoryFilter.SelectedIndex - 1]["id"]?.ToString() : null; var matches = rows.Where(r => (r["name"]?.ToString() ?? "").Contains(search.Text, StringComparison.OrdinalIgnoreCase) && (categoryId is null || r["category_id"]?.ToString() == categoryId)).ToList(); pageIndex = Math.Clamp(pageIndex, 0, Math.Max(0, (matches.Count - 1) / 6)); list.Items.Clear(); Clear(); foreach (var row in matches.Skip(pageIndex * 6).Take(6)) { var item = new ListViewItem { Tag = row, Content = ProductListContent(row), HorizontalContentAlignment = HorizontalAlignment.Stretch }; list.Items.Add(item); } pageLabel.Text = matches.Count == 0 ? "No products" : $"Showing {pageIndex * 6 + 1}–{Math.Min(pageIndex * 6 + 6, matches.Count)} of {matches.Count}"; previous.IsEnabled = pageIndex > 0; next.IsEnabled = (pageIndex + 1) * 6 < matches.Count; }
        previous.Click += (_, _) => { pageIndex--; RefreshList(); }; next.Click += (_, _) => { pageIndex++; RefreshList(); };
        categoryFilter.SelectionChanged += (_, _) => { pageIndex = 0; RefreshList(); }; search.TextChanged += (_, _) => { pageIndex = 0; RefreshList(); }; refresh.Click += async (_, _) => await Run(OpenProducts); create.Click += (_, _) => { list.SelectedItem = null; Clear(); };
        list.SelectionChanged += async (_, _) => { if (list.SelectedItem is not ListViewItem item || item.Tag is not JsonObject p) return; selected = p; name.Text = p["name"]?.ToString() ?? ""; number.Text = p["product_number"]?.ToString() ?? ""; description.Text = p["detail"]?.ToString() ?? ""; price.Text = p["price"]?.ToString() ?? ""; original.Text = p["original_price"]?.ToString() ?? ""; stock.Text = p["stock_quantity"]?.ToString() ?? ""; active.IsChecked = (bool?)p["active"] == true; category.SelectedIndex = Math.Max(0, categoryRows.FindIndex(c => c["id"]?.ToString() == p["category_id"]?.ToString()) + 1); imageUrl = p["image_url"]?.ToString(); selectedImage = null; uploadedUrl = null; preview.Source = null; if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var u) && u.Scheme is "https" or "http") { try { var bitmap = await LoadPreview(u); if (selected == p && selectedImage is null) preview.Source = bitmap; } catch { if (selected == p) imageInfo.Text = "Existing image (preview unavailable)"; } } };
        upload.Click += async (_, _) => await Run(async () => { var path = await PickImage(); if (path is null) return; selectedImage = await ProductImage.ReadAsync(path); uploadedUrl = null; preview.Source = await BitmapFromPng(selectedImage.PreviewPng); imageInfo.Text = $"{Path.GetFileName(path)} • {selectedImage.Width} × {selectedImage.Height} px (recommended 1200 × 1200)"; });
        remove.Click += (_, _) => { imageUrl = null; selectedImage = null; uploadedUrl = null; preview.Source = null; };
        save.Click += async (_, _) => await Run(async () => { var categoryId = category.SelectedIndex > 0 ? categoryRows[category.SelectedIndex - 1]["id"]?.ToString() : null; var input = ProductInput.Create(name.Text, number.Text, description.Text, price.Text, original.Text, stock.Text, imageUrl, categoryId, active.IsChecked == true); if (selectedImage is not null) { uploadedUrl ??= await current.UploadProductImage(selectedImage); input = input with { ImageUrl = uploadedUrl }; } await ProductService.Save(current, selected is null ? null : Guid.Parse(selected["id"]!.ToString()), input); await OpenProducts(); });
        delete.Click += async (_, _) => await Run(async () => { if (selected is null) throw new InvalidOperationException("Select a product first."); if (!await Confirm("Delete this product?")) return; var result = await current.Request($"/rest/v1/products?id=eq.{Guid.Parse(selected["id"]!.ToString())}", HttpMethod.Delete, returnRepresentation: true) as JsonArray; if (result?.Count != 1) throw new InvalidOperationException("Product was not deleted."); await OpenProducts(); });
        RefreshList();
    }
}
