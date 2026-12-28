using System.Text;
using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

internal static class OrderSummary
{
    public static string Format(JsonObject order, IEnumerable<JsonObject> items)
    {
        var text = new StringBuilder();
        text.AppendLine($"Reference: {order["reference_id"]}").AppendLine($"Order ID: {order["id"]}").AppendLine();
        text.AppendLine("CUSTOMER & DELIVERY");
        var customer = order["customer"];
        Append("Name", customer?["fullName"]); Append("Phone", customer?["phone"]); Append("Delivery", customer?["deliveryMethod"]);
        Append("House", customer?["house"]); Append("Street", customer?["street"]); Append("Landmark", customer?["landmark"]);
        Append("City", customer?["city"]); Append("District", customer?["district"]); Append("State", customer?["state"]); Append("Pincode", customer?["pincode"]);
        text.AppendLine().AppendLine("ITEMS ORDERED");
        foreach (var item in items)
            text.AppendLine($"{item["product_name"]}  × {item["quantity"]}  •  ₹{item["unit_price"]} each");
        text.AppendLine().AppendLine($"TOTAL: ₹{order["total"]}");
        return text.ToString();
        void Append(string label, JsonNode? value) { if (!string.IsNullOrWhiteSpace(value?.ToString())) text.AppendLine($"{label}: {value}"); }
    }
}
