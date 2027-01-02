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
    public bool HasVerifiedAuthenticator { get; private set; }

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

    public async Task Login(string email, string password, Func<Task<string?>>? requestMfaCode = null)
    {
        SetSession(await Send("/auth/v1/token?grant_type=password", HttpMethod.Post, new { email, password }, false));
        var factors = await GetFactors();
        var verified = factors.Where(f => f["status"]?.ToString() == "verified").ToList();
        HasVerifiedAuthenticator = verified.Any(f => f["factor_type"]?.ToString() == "totp");
        if (verified.Count > 0)
        {
            var totp = verified.FirstOrDefault(f => f["factor_type"]?.ToString() == "totp")
                ?? throw new InvalidOperationException("This account uses an unsupported second factor.");
            var code = requestMfaCode is null ? null : await requestMfaCode();
            if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Authenticator verification is required.");
            await VerifyFactor(totp["id"]?.ToString() ?? throw new InvalidOperationException("Invalid authenticator factor."), code);
        }
        try
        {
            if ((bool?)(await Request("/rest/v1/rpc/admin_mfa_policy_ready", HttpMethod.Post, new { })) != true)
                throw new InvalidOperationException();
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException("Could not verify the admin 2FA policy. Apply the admin 2FA migration and check your connection.", ex);
        }
        if ((bool?)(await Request("/rest/v1/rpc/is_store_admin", HttpMethod.Post, new { })) != true)
            throw new InvalidOperationException("This account is not a store administrator. Check the setup instructions.");
    }

    public Task<JsonNode?> ChangePassword(string password)
    {
        if (!PasswordPolicy.IsValid(password)) throw new ArgumentException("Password must be at least 12 characters and include an uppercase letter, number and symbol.");
        return Request("/auth/v1/user", HttpMethod.Put, new { password });
    }

    public Task<JsonNode?> RevokeOtherSessions() => Request("/auth/v1/logout?scope=others", HttpMethod.Post);
    public Task<JsonNode?> SignOutCurrent() => Request("/auth/v1/logout?scope=local", HttpMethod.Post);

    public async Task<List<JsonObject>> GetFactors()
    {
        var user = await Request("/auth/v1/user", HttpMethod.Get) as JsonObject
            ?? throw new InvalidOperationException("Could not check authenticator status.");
        if (user["factors"] is null) return [];
        if (user["factors"] is not JsonArray factors) throw new InvalidOperationException("Could not check authenticator status.");
        return factors.Select(f => f as JsonObject ?? throw new InvalidOperationException("Invalid authenticator factor.")).ToList();
    }

    public async Task<(string Id, string Secret, string? Uri)> EnrollTotp()
    {
        var factor = await Request("/auth/v1/factors", HttpMethod.Post,
            new { factor_type = "totp", friendly_name = "NutrinSports Admin", issuer = "NutrinSports" });
        return (factor?["id"]?.ToString() ?? throw new InvalidOperationException("Could not set up authenticator."),
            factor?["totp"]?["secret"]?.ToString() ?? throw new InvalidOperationException("Could not set up authenticator."),
            factor?["totp"]?["uri"]?.ToString());
    }

    public async Task VerifyFactor(string factorId, string code)
    {
        if (!Guid.TryParse(factorId, out var id) || code.Length != 6 || !code.All(char.IsAsciiDigit))
            throw new ArgumentException("Enter the six-digit authenticator code.");
        var challenge = await Request($"/auth/v1/factors/{id}/challenge", HttpMethod.Post, new { });
        var challengeId = challenge?["id"]?.ToString() ?? throw new InvalidOperationException("Could not start authenticator verification.");
        SetSession(await Request($"/auth/v1/factors/{id}/verify", HttpMethod.Post, new { challenge_id = challengeId, code }));
        HasVerifiedAuthenticator = true;
    }

    public Task<JsonNode?> DeleteFactor(string factorId)
    {
        if (!Guid.TryParse(factorId, out var id)) throw new ArgumentException("Invalid authenticator factor.");
        return Request($"/auth/v1/factors/{id}", HttpMethod.Delete);
    }

    public Task<JsonNode?> RecoverMfa(string action, string email, string password, string? code = null) =>
        Send("/functions/v1/admin-mfa-recovery", HttpMethod.Post, new { action, email, password, code }, false);

    private async Task EnsureSession()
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
    }

    public async Task<JsonNode?> Request(string path, HttpMethod method, object? body = null, bool returnRepresentation = false)
    {
        await EnsureSession();
        return await Send(path, method, body, true, returnRepresentation);
    }

    public string PublicImageUrl(string bucket, string objectName)
    {
        if (bucket is not ("slides" or "categories") || string.IsNullOrWhiteSpace(objectName)) throw new ArgumentException("Invalid image.");
        return url + "/storage/v1/object/public/" + bucket + "/" + Uri.EscapeDataString(objectName);
    }

    public async Task<string> UploadProductImage(ProductImage image)
    {
        await EnsureSession();
        string objectName = Guid.NewGuid().ToString() + image.Extension;
        using var request = new HttpRequestMessage(HttpMethod.Post, url + "/storage/v1/object/product-images/" + objectName);
        request.Headers.Add("apikey", key);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new ByteArrayContent(image.Bytes);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(image.MediaType);
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Image upload failed ({(int)response.StatusCode}). Check storage setup and permissions.");
        return url + "/storage/v1/object/public/product-images/" + Uri.EscapeDataString(objectName);
    }

    public Task<string> UploadSlide(string filePath) => UploadImage(filePath, "slides");
    public Task<string> UploadCategory(string filePath) => UploadImage(filePath, "categories");

    private async Task<string> UploadImage(string filePath, string bucket)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        var mediaType = extension switch { ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", _ => throw new ArgumentException("Choose a JPG, PNG or WebP image.") };
        if (extension == ".jpeg") extension = ".jpg";
        var info = new FileInfo(filePath);
        if (!info.Exists || info.Length == 0 || info.Length > 10485760) throw new ArgumentException("Image must be between 1 byte and 10 MB.");
        await EnsureSession();
        string objectName = Guid.NewGuid().ToString() + extension;
        using var request = new HttpRequestMessage(HttpMethod.Post, url + "/storage/v1/object/" + bucket + "/" + objectName);
        request.Headers.Add("apikey", key);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var stream = File.OpenRead(filePath);
        request.Content = new StreamContent(stream);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Image upload failed ({(int)response.StatusCode}). Check storage setup and permissions.");
        return objectName;
    }

    public async Task<(int Products, int ActiveProducts, int Categories, int Orders, int NewOrders)> LoadOverview()
    {
        var products = await GetAll("products", "select=id,active&order=id.asc");
        var categories = await GetAll("categories", "select=id&order=id.asc");
        var orders = await GetAll("orders", "select=id,status&order=id.asc");
        return (products.Count, products.Count(row => (bool?)row["active"] == true),
            categories.Count, orders.Count, orders.Count(row => row["status"]?.ToString() == "new"));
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

