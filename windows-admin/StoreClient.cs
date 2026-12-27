using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NutrinSports.Admin;

internal sealed class StoreClient : IDisposable
{
    private readonly HttpClient http;
    private readonly SemaphoreSlim refreshLock = new(1, 1);
    private readonly string url, key;
    private string accessToken = "", refreshToken = "";
    private DateTimeOffset expiresAt;

    public StoreClient(string url, string key, HttpMessageHandler? handler = null)
    {
        http = handler is null ? new HttpClient() : new HttpClient(handler);
        http.Timeout = TimeSpan.FromSeconds(30);
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("Enter the HTTPS Supabase project URL.");
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Enter the public Supabase anon key.");
        this.url = uri.ToString().TrimEnd('/');
        this.key = key.Trim();
    }

    private async Task<JsonNode?> Send(string path, HttpMethod method, object? body = null, bool auth = true, bool returnRepresentation = false)
    {
        using var request = new HttpRequestMessage(method, url + path);
        request.Headers.Add("apikey", key);
        if (auth) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (returnRepresentation) request.Headers.Add("Prefer", "return=representation");
        if (body != null) request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var response = await http.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            string message = $"Request failed ({(int)response.StatusCode}).";
            try { message = JsonNode.Parse(content)?["msg"]?.ToString() ?? JsonNode.Parse(content)?["message"]?.ToString() ?? message; } catch (JsonException) { }
            throw new InvalidOperationException(message);
        }
        return string.IsNullOrWhiteSpace(content) ? null : JsonNode.Parse(content);
    }

    private void SetSession(JsonNode? session)
    {
        accessToken = session?["access_token"]?.ToString() ?? throw new InvalidOperationException("No access token returned.");
        refreshToken = session?["refresh_token"]?.ToString() ?? throw new InvalidOperationException("No refresh token returned.");
        expiresAt = DateTimeOffset.UtcNow.AddSeconds((int?)session?["expires_in"] ?? 3600);
    }

    public async Task Login(string email, string password)
    {
        SetSession(await Send("/auth/v1/token?grant_type=password", HttpMethod.Post, new { email, password }, false));
        if ((bool?)(await Request("/rest/v1/rpc/is_store_admin", HttpMethod.Post, new { })) != true)
            throw new InvalidOperationException("This account is not a store administrator. Check the setup instructions.");
    }

    public async Task<JsonNode?> Request(string path, HttpMethod method, object? body = null, bool returnRepresentation = false)
    {
        if (DateTimeOffset.UtcNow >= expiresAt.AddMinutes(-1))
        {
            await refreshLock.WaitAsync();
            try
            {
                if (DateTimeOffset.UtcNow >= expiresAt.AddMinutes(-1))
                    SetSession(await Send("/auth/v1/token?grant_type=refresh_token", HttpMethod.Post, new { refresh_token = refreshToken }, false));
            }
            finally { refreshLock.Release(); }
        }
        return await Send(path, method, body, true, returnRepresentation);
    }

    public async Task<List<JsonObject>> GetAll(string table, string query)
    {
        const int pageSize = 100;
        var rows = new List<JsonObject>();
        for (int offset = 0; ; offset += pageSize)
        {
            var page = await Request($"/rest/v1/{table}?{query}&limit={pageSize}&offset={offset}", HttpMethod.Get) as JsonArray
                ?? throw new InvalidOperationException("Unexpected server response.");
            rows.AddRange(page.OfType<JsonObject>().Select(row => (JsonObject)row.DeepClone()));
            if (page.Count < pageSize) return rows;
        }
    }

    public void Dispose() { http.Dispose(); refreshLock.Dispose(); }
}

