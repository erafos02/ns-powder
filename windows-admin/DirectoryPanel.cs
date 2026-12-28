using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

// A directory only displays records already loaded through the authenticated client.
internal sealed class DirectoryPanel : TableLayoutPanel
{
    private const int PageSize = 8;
    private readonly DataGridView grid;
    private readonly TextBox search = new() { Width = 265 };
    private readonly ComboBox filter = new() { Width = 145, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label summary = new() { AutoSize = true, Tag = "muted", Padding = new Padding(4, 8, 4, 0) };
    private readonly Label pageLabel = new() { AutoSize = true, Tag = "muted", Padding = new Padding(4, 8, 4, 0) };
    private readonly Button previous = new() { Text = "‹ Previous", AutoSize = true };
    private readonly Button next = new() { Text = "Next ›", AutoSize = true };
    private readonly Func<JsonObject, string?>? filterValue;
    private int page;

    public DirectoryPanel(string title, DataGridView grid, FlowLayoutPanel actions, Func<JsonObject, string?>? filterValue = null)
    {
        this.grid = grid;
        this.filterValue = filterValue;
        Dock = DockStyle.Fill; Padding = new Padding(12); Tag = "card"; RowCount = 5; ColumnCount = 1;
        RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.Percent, 100)); RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Tag = "card" };
        heading.Controls.Add(new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold), Padding = new Padding(0, 6, 12, 0) });
        heading.Controls.Add(summary);
        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 8, 0, 8), Tag = "card" };
        search.PlaceholderText = "Search " + title.ToLowerInvariant() + "...";
        filters.Controls.Add(search);
        if (filterValue is not null) { filter.Items.Add("All"); filter.SelectedIndex = 0; filters.Controls.Add(filter); }
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Tag = "card" };
        footer.Controls.Add(pageLabel); footer.Controls.Add(previous); footer.Controls.Add(next);
        Controls.Add(heading, 0, 0); Controls.Add(actions, 0, 1); Controls.Add(filters, 0, 2); Controls.Add(grid, 0, 3); Controls.Add(footer, 0, 4);
        search.TextChanged += (_, _) => { page = 0; RefreshRows(); };
        filter.SelectedIndexChanged += FilterChanged;
        previous.Click += (_, _) => { page--; RefreshRows(); };
        next.Click += (_, _) => { page++; RefreshRows(); };
    }

    public void RefreshRows()
    {
        if (grid.IsDisposed) return;
        var needle = search.Text.Trim();
        string selected = filter.SelectedItem?.ToString() ?? "All";
        if (filterValue is not null)
        {
            var values = grid.Rows.Cast<DataGridViewRow>().Select(r => r.Tag as JsonObject)
                .Where(r => r is not null).Select(r => filterValue(r!)).Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v, StringComparer.OrdinalIgnoreCase).ToArray();
            filter.BeginUpdate();
            filter.SelectedIndexChanged -= FilterChanged;
            filter.Items.Clear(); filter.Items.Add("All"); filter.Items.AddRange(values!);
            filter.SelectedItem = filter.Items.Cast<object>().FirstOrDefault(v => string.Equals(v.ToString(), selected, StringComparison.OrdinalIgnoreCase)) ?? "All";
            filter.SelectedIndexChanged += FilterChanged;
            filter.EndUpdate();
            selected = filter.SelectedItem?.ToString() ?? "All";
        }
        var items = grid.Rows.Cast<DataGridViewRow>().Where(row => row.Tag is JsonObject).Select(row =>
            new DirectoryItem(row.Index, string.Join(" ", row.Cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString() ?? "")),
                filterValue?.Invoke((JsonObject)row.Tag!)));
        var result = DirectoryLogic.Select(items, needle, selected, page, PageSize);
        page = result.PageIndex;
        var shown = result.Indices.ToHashSet();
        grid.CurrentCell = null;
        foreach (DataGridViewRow row in grid.Rows) row.Visible = shown.Contains(row.Index);
        summary.Text = $"({grid.Rows.Count} items)";
        pageLabel.Text = result.MatchedCount == 0 ? "No matching items" : $"Showing {page * PageSize + 1}–{Math.Min((page + 1) * PageSize, result.MatchedCount)} of {result.MatchedCount}";
        previous.Enabled = page > 0; next.Enabled = page + 1 < result.PageCount;
    }
    private void FilterChanged(object? sender, EventArgs e) { page = 0; RefreshRows(); }
}
