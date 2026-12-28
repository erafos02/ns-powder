using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

internal sealed record AdminSearchResult(string Directory, Guid Id, string Label, string? Page = null)
{
    public override string ToString() => Directory + "  •  " + Label;
}

internal static class AdminSearch
{
    public static List<AdminSearchResult> Find(string query, IReadOnlyDictionary<string, List<JsonObject>> data)
    {
        query = query.Trim();
        if (query.Length < 2) throw new ArgumentException("Enter at least two characters to search.");
        var results = new List<AdminSearchResult>();
        foreach (var (directory, rows) in data)
        foreach (var row in rows)
        {
            if (!Guid.TryParse(row["id"]?.ToString(), out var id)) continue;
            var label = directory switch
            {
                "Products" or "Categories" => row["name"]?.ToString(),
                "Slides" or "Page content" or "Contact methods" => row["title"]?.ToString(),
                "Orders" => $"{row["reference_id"]}  {row["customer"]?["fullName"]}",
                _ => null
            };
            var searchable = directory == "Products" ? label + " " + row["product_number"]?.ToString() : label;
            if (searchable?.Contains(query, StringComparison.OrdinalIgnoreCase) == true && label is not null)
                results.Add(new AdminSearchResult(directory, id, label, row["page"]?.ToString()));
            if (results.Count == 100) return results;
        }
        return results;
    }
}
