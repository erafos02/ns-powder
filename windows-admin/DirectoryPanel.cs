using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

// A directory only displays records already loaded through the authenticated client.
internal sealed class DirectoryPanel : TableLayoutPanel
{
    private readonly int pageSize;
    private readonly DataGridView grid;
    private readonly TextBox search = new() { Width = 265 };
    private readonly ComboBox filter = new() { Width = 145, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label summary = new() { AutoSize = true, Tag = "muted", Padding = new Padding(4, 8, 4, 0) };
    private readonly Label pageLabel = new() { AutoSize = true, Tag = "muted", Padding = new Padding(4, 8, 4, 0) };
    private readonly Button previous = new() { Text = "‹ Previous", AutoSize = true };
    private readonly Button next = new() { Text = "Next ›", AutoSize = true };
    private readonly Func<JsonObject, string?>? filterValue;
    private readonly FlowLayoutPanel pageNumbers = new() { AutoSize = true, WrapContents = false, Tag = "card" };
    private readonly bool productLayout;
    private int page;
    public event Action? VisibleRowsChanged;

    public DirectoryPanel(string title, DataGridView grid, FlowLayoutPanel actions, Func<JsonObject, string?>? filterValue = null, int pageSize = 10, bool productLayout = false)
    {
        this.grid = grid;
        this.filterValue = filterValue;
        this.pageSize = pageSize;
        this.productLayout = productLayout;
        Dock = DockStyle.Fill; Padding = new Padding(12); Tag = "card"; ColumnCount = 1;
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Tag = "card" };
        heading.Controls.Add(new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold), Padding = new Padding(0, 6, 12, 0) });
        heading.Controls.Add(summary);
        search.PlaceholderText = productLayout ? "Search products..." : "Search " + title.ToLowerInvariant() + "...";
        if (filterValue is not null) { filter.Items.Add(productLayout ? "All Categories" : "All"); filter.SelectedIndex = 0; }
        if (productLayout)
        {
            heading.Controls.Clear();
            heading.FlowDirection = FlowDirection.TopDown; heading.WrapContents = false;
            heading.Controls.Add(new Label { Text = "NUTRINSPORTS   /   CATALOG", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "accent", Margin = new Padding(0, 1, 0, 4) });
            var titleLine = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Tag = "card", Margin = Padding.Empty };
            titleLine.Controls.Add(new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI", 16F, FontStyle.Bold), Margin = new Padding(0, 0, 10, 0) });
            summary.Padding = new Padding(0, 7, 0, 0); titleLine.Controls.Add(summary); heading.Controls.Add(titleLine);
            heading.Controls.Add(new Label { Text = "Manage your store inventory.", AutoSize = true, Tag = "muted", Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 3, 0, 4) });
            RowCount = 4;
            RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.Percent, 100)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, Tag = "card" };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize)); header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            actions.Dock = DockStyle.None; actions.Anchor = AnchorStyles.Right; actions.Tag = "card";
            actions.WrapContents = false; actions.AutoSize = true; actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            header.Controls.Add(heading, 0, 0); header.Controls.Add(actions, 0, 1);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Padding = new Padding(0, 8, 0, 8), Tag = "card" };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            search.Dock = DockStyle.Fill; filter.Dock = DockStyle.Fill;
            filters.Controls.Add(search, 0, 0); filters.Controls.Add(filter, 1, 0);
            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Tag = "card" };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var navigation = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Tag = "card" };
            previous.Text = "‹"; next.Text = "›";
            previous.AccessibleName = "Previous page"; next.AccessibleName = "Next page";
            navigation.Controls.Add(previous); navigation.Controls.Add(pageNumbers); navigation.Controls.Add(next);
            footer.Controls.Add(pageLabel, 0, 0); footer.Controls.Add(navigation, 1, 0);
            Controls.Add(header, 0, 0); Controls.Add(filters, 0, 1); Controls.Add(grid, 0, 2); Controls.Add(footer, 0, 3);
        }
        else
        {
            RowCount = 5;
            RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.Percent, 100)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 8, 0, 8), Tag = "card" };
            filters.Controls.Add(search); if (filterValue is not null) filters.Controls.Add(filter);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Tag = "card" };
            footer.Controls.Add(pageLabel); footer.Controls.Add(previous); footer.Controls.Add(next);
            Controls.Add(heading, 0, 0); Controls.Add(actions, 0, 1); Controls.Add(filters, 0, 2); Controls.Add(grid, 0, 3); Controls.Add(footer, 0, 4);
        }
        search.TextChanged += (_, _) => { page = 0; RefreshRows(); };
        filter.SelectedIndexChanged += FilterChanged;
        previous.Click += (_, _) => { page--; RefreshRows(); };
        next.Click += (_, _) => { page++; RefreshRows(); };
    }

    public void RefreshRows()
    {
        if (grid.IsDisposed) return;
        var needle = search.Text.Trim();
        string allLabel = productLayout ? "All Categories" : "All";
        string selected = filter.SelectedItem?.ToString() ?? allLabel;
        bool allSelected = filter.SelectedIndex <= 0;
        if (filterValue is not null)
        {
            var values = grid.Rows.Cast<DataGridViewRow>().Select(r => r.Tag as JsonObject)
                .Where(r => r is not null).Select(r => filterValue(r!)).Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v, StringComparer.OrdinalIgnoreCase).ToArray();
            filter.BeginUpdate();
            filter.SelectedIndexChanged -= FilterChanged;
            filter.Items.Clear(); filter.Items.Add(allLabel); filter.Items.AddRange(values!);
            if (productLayout && !allSelected)
            {
                int match = Array.FindIndex(values, value => string.Equals(value, selected, StringComparison.OrdinalIgnoreCase));
                filter.SelectedIndex = match < 0 ? 0 : match + 1;
            }
            else filter.SelectedItem = filter.Items.Cast<object>().FirstOrDefault(v => string.Equals(v.ToString(), selected, StringComparison.OrdinalIgnoreCase)) ?? allLabel;
            filter.SelectedIndexChanged += FilterChanged;
            filter.EndUpdate();
            selected = filter.SelectedItem?.ToString() ?? allLabel;
        }
        if (productLayout) selected = filter.SelectedIndex <= 0 ? "All" : "category:" + selected;
        var items = grid.Rows.Cast<DataGridViewRow>().Where(row => row.Tag is JsonObject).Select(row =>
            new DirectoryItem(row.Index, string.Join(" ", row.Cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString() ?? "")) + " " + ((JsonObject)row.Tag!)["product_number"]?.ToString(),
                productLayout ? "category:" + filterValue?.Invoke((JsonObject)row.Tag!) : filterValue?.Invoke((JsonObject)row.Tag!)));
        var result = DirectoryLogic.Select(items, needle, selected, page, pageSize);
        page = result.PageIndex;
        var shown = result.Indices.ToHashSet();
        grid.CurrentCell = null;
        foreach (DataGridViewRow row in grid.Rows) row.Visible = shown.Contains(row.Index);
        summary.Text = $"({grid.Rows.Count} items)";
        pageLabel.Text = result.MatchedCount == 0 ? "No matching items" : $"Showing {page * pageSize + 1}–{Math.Min((page + 1) * pageSize, result.MatchedCount)} of {result.MatchedCount}";
        previous.Enabled = page > 0; next.Enabled = page + 1 < result.PageCount;
        if (productLayout) RenderPageNumbers(result.PageCount);
        VisibleRowsChanged?.Invoke();
    }
    private void RenderPageNumbers(int count)
    {
        foreach (Control control in pageNumbers.Controls.Cast<Control>().ToArray()) control.Dispose();
        pageNumbers.Controls.Clear();
        var visible = new SortedSet<int> { 0, count - 1, page };
        if (page > 0) visible.Add(page - 1);
        if (page + 1 < count) visible.Add(page + 1);
        int previousPage = -1;
        foreach (var index in visible)
        {
            if (index - previousPage > 1)
            {
                var dots = new Label { Text = "…", AutoSize = true, Padding = new Padding(0, 8, 0, 0), Tag = "muted" };
                AdminTheme.Apply(dots); pageNumbers.Controls.Add(dots);
            }
            var button = new Button { Text = (index + 1).ToString(), AutoSize = true, AccessibleName = $"Page {index + 1}", Tag = index == page ? "primary" : null };
            button.Click += (_, _) => { page = index; RefreshRows(); };
            AdminTheme.Apply(button); pageNumbers.Controls.Add(button);
            previousPage = index;
        }
    }
    public bool SelectFilter(string value)
    {
        var option = filter.Items.Cast<object>().FirstOrDefault(item => string.Equals(item.ToString(), value, StringComparison.OrdinalIgnoreCase));
        if (option is null) return false;
        search.Clear(); filter.SelectedItem = option; return true;
    }
    public bool RevealRecord(Guid id)
    {
        search.Clear();
        if (filterValue is not null) filter.SelectedIndex = 0;
        var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(candidate => candidate.Tag is JsonObject item && item["id"]?.ToString() == id.ToString());
        if (row is null) return false;
        page = row.Index / pageSize;
        RefreshRows();
        grid.ClearSelection(); row.Selected = true;
        var cell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.OwningColumn?.Visible == true);
        if (cell is not null) grid.CurrentCell = cell;
        return true;
    }
    private void FilterChanged(object? sender, EventArgs e) { page = 0; RefreshRows(); }
}
