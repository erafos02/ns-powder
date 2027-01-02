using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal sealed class OverviewPanel : UserControl
{
    private readonly Label[] values = new Label[4];
    private readonly Label orderValue = new(), visibilityValue = new();
    private readonly Label status = new() { AutoSize = true, Tag = "muted", Text = "Loading store data…", Margin = new Padding(4, 16, 0, 0) };
    private readonly Button refresh = new() { Text = "↻  Refresh overview", Tag = "primary", AutoSize = true, Anchor = AnchorStyles.Right, AccessibleName = "Refresh overview" };
    public event EventHandler? RefreshRequested;
    public event EventHandler? ProductsRequested;
    public event EventHandler? CategoriesRequested;
    public event EventHandler? OrdersRequested;

    public OverviewPanel()
    {
        Dock = DockStyle.Fill;
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 4, Padding = new Padding(26, 20, 26, 24) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 174));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 236));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        title.Controls.Add(new Label { Text = "NUTRINSPORTS   /   DASHBOARD", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true, Tag = "accent", Margin = new Padding(2, 3, 2, 5) });
        title.Controls.Add(new Label { Text = "Store overview", Font = new Font("Segoe UI", 22, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 0) });
        title.Controls.Add(new Label { Text = "Your catalog and orders, at a glance.", Font = new Font("Segoe UI", 10), AutoSize = true, Tag = "muted", Margin = new Padding(2, 2, 2, 0) });
        header.Controls.Add(title, 0, 0); header.Controls.Add(refresh, 1, 0);
        refresh.Click += (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty);
        layout.Controls.Add(header, 0, 0);

        var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        string[] titles = ["PRODUCTS", "ACTIVE PRODUCTS", "CATEGORIES", "TOTAL ORDERS"];
        string[] hints = ["Items in your catalog", "Visible in the store", "Organized collections", "Orders received"];
        for (int i = 0; i < titles.Length; i++)
        {
            var card = new OverviewCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 14, 14) };
            var content = CardContent();
            content.Controls.Add(Caption(titles[i]));
            values[i] = Number(); content.Controls.Add(values[i]);
            content.Controls.Add(Description(hints[i]));
            card.Controls.Add(content); metrics.Controls.Add(card, i, 0);
        }
        layout.Controls.Add(metrics, 0, 1);

        var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var orders = new OverviewCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 14, 0) };
        var orderContent = CardContent();
        orderContent.Controls.Add(Caption("ORDER ATTENTION"));
        orderContent.Controls.Add(new Label { Text = "Orders to review", AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold), Margin = new Padding(0, 6, 0, 0) });
        orderValue.AutoSize = true; orderValue.Font = new Font("Segoe UI", 11, FontStyle.Bold); orderValue.Tag = "accent"; orderValue.Text = "— new orders"; orderValue.Margin = new Padding(0, 7, 0, 0); orderContent.Controls.Add(orderValue);
        orderContent.Controls.Add(Description("Review and update incoming orders."));
        orderContent.Controls.Add(LinkButton("View orders  →", (_, _) => OrdersRequested?.Invoke(this, EventArgs.Empty)));
        orders.Controls.Add(orderContent); details.Controls.Add(orders, 0, 0);

        var catalog = new OverviewCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 14, 0) };
        var catalogContent = CardContent();
        catalogContent.Controls.Add(Caption("CATALOG"));
        catalogContent.Controls.Add(new Label { Text = "Product visibility", AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold), Margin = new Padding(0, 6, 0, 0) });
        visibilityValue.AutoSize = true; visibilityValue.Text = "— active products"; visibilityValue.Tag = "accent"; visibilityValue.Font = new Font("Segoe UI", 11, FontStyle.Bold); visibilityValue.Margin = new Padding(0, 7, 0, 0); catalogContent.Controls.Add(visibilityValue);
        catalogContent.Controls.Add(Description("Manage the items and categories in your store."));
        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 7, 0, 0) };
        actions.Controls.Add(LinkButton("Products  →", (_, _) => ProductsRequested?.Invoke(this, EventArgs.Empty)));
        actions.Controls.Add(LinkButton("Categories  →", (_, _) => CategoriesRequested?.Invoke(this, EventArgs.Empty)));
        catalogContent.Controls.Add(actions); catalog.Controls.Add(catalogContent); details.Controls.Add(catalog, 1, 0);
        layout.Controls.Add(details, 0, 2); layout.Controls.Add(status, 0, 3);
        scroll.Controls.Add(layout); Controls.Add(scroll);
    }

    private static FlowLayoutPanel CardContent() => new() { Dock = DockStyle.Fill, Padding = new Padding(18, 15, 14, 8), FlowDirection = FlowDirection.TopDown, WrapContents = false, Tag = "card" };
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Tag = "muted", Margin = Padding.Empty };
    private static Label Number() => new() { Text = "—", AutoSize = true, Font = new Font("Segoe UI", 26, FontStyle.Bold), Margin = new Padding(0, 8, 0, 4) };
    private static Label Description(string text) => new() { Text = text, AutoSize = true, Tag = "muted", Font = new Font("Segoe UI", 9), Margin = new Padding(0, 5, 0, 0) };
    private static Button LinkButton(string text, EventHandler click) { var button = new Button { Text = text, Tag = "field-action", AutoSize = true, Margin = new Padding(0, 7, 12, 0), Cursor = Cursors.Hand }; button.Click += click; return button; }

    public void SetLoading() { SetEmpty(); status.Text = "Loading store data…"; refresh.Enabled = false; }
    public void SetError() { SetEmpty(); status.Text = "Could not load overview. Select Refresh overview to try again."; refresh.Enabled = true; }
    public void Reset() { SetEmpty(); status.Text = "Loading store data…"; refresh.Enabled = true; }
    private void SetEmpty() { foreach (var value in values) value.Text = "—"; orderValue.Text = "— new orders"; visibilityValue.Text = "— active products"; }
    public void SetCounts((int Products, int ActiveProducts, int Categories, int Orders, int NewOrders) counts)
    {
        values[0].Text = counts.Products.ToString("N0"); values[1].Text = counts.ActiveProducts.ToString("N0");
        values[2].Text = counts.Categories.ToString("N0"); values[3].Text = counts.Orders.ToString("N0");
        orderValue.Text = $"{counts.NewOrders:N0} new orders";
        visibilityValue.Text = $"{counts.ActiveProducts:N0} of {counts.Products:N0} products active";
        status.Text = "Store data loaded"; refresh.Enabled = true;
    }
}

internal sealed class OverviewCard : Panel
{
    public OverviewCard() { Tag = "card"; Padding = new Padding(1); DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(62, 62, 70));
        e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
    }
}
