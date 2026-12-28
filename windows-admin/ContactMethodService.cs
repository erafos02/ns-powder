using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NutrinSports.Admin;

internal sealed record ContactMethodInput(string Kind, string Title, string Description, string Value, string Badge, string Note, string Action, string Url, string Order, bool Active);

internal static class ContactMethodService
{
    public static Task<List<JsonObject>> Load(StoreClient client) => client.GetAll("contact_methods", "select=*&order=sort_order.asc,id.asc");

    public static async Task Save(StoreClient client, Guid? id, ContactMethodInput input)
    {
        if (input.Kind is not ("whatsapp" or "instagram" or "email" or "other")) throw new ArgumentException("Choose a contact type.");
        var title = input.Title.Trim(); var description = input.Description.Trim(); var value = input.Value.Trim();
        var badge = input.Badge.Trim(); var note = input.Note.Trim(); var action = input.Action.Trim(); var url = input.Url.Trim();
        if (title.Length is < 1 or > 100 || description.Length is < 1 or > 300 || value.Length is < 1 or > 150 || action.Length is < 1 or > 60 || badge.Length > 60 || note.Length > 200)
            throw new ArgumentException("Enter a heading, description, contact detail and button label within the field limits.");
        if (!int.TryParse(input.Order, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)) throw new ArgumentException("Enter a whole number for display order.");
        if (url.Length > 2048 || Regex.IsMatch(url, @"\s|[\x00-\x1F\x7F]|%0[ad]", RegexOptions.IgnoreCase) || !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !((uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo)) ||
              (uri.Scheme == Uri.UriSchemeMailto && Regex.IsMatch(url, @"^mailto:[^?@]+@[^?@]+$", RegexOptions.IgnoreCase))))
            throw new ArgumentException("Enter an HTTPS link or a mailto: email address.");
        var payload = new { kind = input.Kind, title, description, contact_value = value, badge, note, action_label = action, link_url = url, sort_order = order, active = input.Active };
        var result = await client.Request(id.HasValue ? $"/rest/v1/contact_methods?id=eq.{id}" : "/rest/v1/contact_methods", id.HasValue ? HttpMethod.Patch : HttpMethod.Post, payload, true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Contact method was not saved. Refresh and try again.");
    }

    public static async Task Delete(StoreClient client, Guid id)
    {
        var result = await client.Request($"/rest/v1/contact_methods?id=eq.{id}", HttpMethod.Delete, returnRepresentation: true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Contact method was not deleted. Refresh and try again.");
    }
}
