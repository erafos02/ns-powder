using System.Globalization;
using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

internal static class PageContentService
{
    private static void ValidatePage(string page)
    {
        if (page is not ("about" or "contact")) throw new ArgumentException("Choose a page.");
    }

    public static Task<List<JsonObject>> Load(StoreClient client, string page)
    {
        ValidatePage(page);
        return client.GetAll("page_content", $"select=*&page=eq.{page}&order=sort_order.asc,id.asc");
    }

    public static async Task Save(StoreClient client, Guid? id, string page, string kind, string title, string body, string orderText)
    {
        ValidatePage(page);
        if (kind is not ("intro" or "section" or "faq")) throw new ArgumentException("Choose a text type.");
        title = title.Trim(); body = body.Trim();
        if (title.Length is < 1 or > 150) throw new ArgumentException("Heading must contain 1–150 characters.");
        if (body.Length is < 1 or > 4000) throw new ArgumentException("Text must contain 1–4000 characters.");
        if (!int.TryParse(orderText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)) throw new ArgumentException("Enter a whole number for display order.");
        var payload = new { page, kind, title, body, sort_order = order };
        var path = id.HasValue ? $"/rest/v1/page_content?id=eq.{id}&page=eq.{page}" : "/rest/v1/page_content";
        var result = await client.Request(path, id.HasValue ? HttpMethod.Patch : HttpMethod.Post, payload, true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Text was not saved. Refresh and try again.");
    }

    public static async Task Delete(StoreClient client, Guid id, string page)
    {
        ValidatePage(page);
        var result = await client.Request($"/rest/v1/page_content?id=eq.{id}&page=eq.{page}", HttpMethod.Delete, returnRepresentation: true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Text was not deleted. Refresh and try again.");
    }
}
