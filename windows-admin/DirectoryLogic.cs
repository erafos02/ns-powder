namespace NutrinSports.Admin;

internal sealed record DirectoryItem(int Index, string SearchText, string? FilterValue);
internal sealed record DirectoryPage(int[] Indices, int MatchedCount, int PageIndex, int PageCount);

internal static class DirectoryLogic
{
    public static DirectoryPage Select(IEnumerable<DirectoryItem> items, string search, string filter, int page, int pageSize)
    {
        if (pageSize < 1) throw new ArgumentOutOfRangeException(nameof(pageSize));
        search = search.Trim();
        var matching = items.Where(item =>
            (search.Length == 0 || item.SearchText.Contains(search, StringComparison.OrdinalIgnoreCase)) &&
            (filter == "All" || string.Equals(item.FilterValue, filter, StringComparison.OrdinalIgnoreCase)))
            .Select(item => item.Index).ToArray();
        int pages = Math.Max(1, (matching.Length + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 0, pages - 1);
        return new DirectoryPage(matching.Skip(page * pageSize).Take(pageSize).ToArray(), matching.Length, page, pages);
    }
}
