using System.Globalization;
using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

internal sealed record ProductInput(string Name, string? Number, string Detail, decimal Price, decimal? OriginalPrice,
    int? StockQuantity, string? ImageUrl, string? CategoryId, bool Active)
{
    public static ProductInput Create(string name, string number, string detail, string price, string originalPrice,
        string stock, string? imageUrl, string? categoryId, bool active)
    {
        name = name.Trim(); number = number.Trim();
        if (name.Length is < 1 or > 150) throw new ArgumentException("Product name must contain 1–150 characters.");
        if (number.Length > 80 || number.Any(char.IsControl)) throw new ArgumentException("Product number must contain at most 80 characters without control characters.");
        if (!decimal.TryParse(price, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount < 0)
            throw new ArgumentException("Enter a valid price, for example 999.50.");
        decimal? original = null;
        if (!string.IsNullOrWhiteSpace(originalPrice))
        {
            if (!decimal.TryParse(originalPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) || parsed < amount)
                throw new ArgumentException("Original price must be at least the price.");
            original = parsed;
        }
        int? quantity = null;
        if (!string.IsNullOrWhiteSpace(stock))
        {
            if (!int.TryParse(stock, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < 0)
                throw new ArgumentException("Stock must be a non-negative whole number, or empty if not recorded.");
            quantity = parsed;
        }
        return new ProductInput(name, number.Length == 0 ? null : number, detail, amount, original, quantity, imageUrl, categoryId, active);
    }
}

internal static class ProductService
{
    public static async Task<List<JsonObject>> Load(StoreClient client)
    {
        var products = await client.GetAll("products", "select=*&order=name.asc,id.asc");
        var numbers = await client.GetAll("product_admin_numbers", "select=product_id,product_number&order=product_id.asc");
        var byId = numbers.Where(row => row["product_id"] is not null).ToDictionary(row => row["product_id"]!.ToString(), row => row["product_number"]?.ToString());
        foreach (var product in products)
            if (product["id"] is not null && byId.TryGetValue(product["id"]!.ToString(), out var number)) product["product_number"] = number;
        return products;
    }

    public static async Task<Guid> Save(StoreClient client, Guid? id, ProductInput input)
    {
        var payload = new { p_id = id, p_name = input.Name, p_detail = input.Detail, p_price = input.Price,
            p_original_price = input.OriginalPrice, p_image_url = input.ImageUrl, p_category_id = input.CategoryId,
            p_active = input.Active, p_stock_quantity = input.StockQuantity, p_product_number = input.Number };
        var result = await client.Request("/rest/v1/rpc/save_admin_product", HttpMethod.Post, payload);
        if (!Guid.TryParse(result?.ToString(), out var saved)) throw new InvalidOperationException("Product was not saved. Refresh and try again.");
        return saved;
    }
}
