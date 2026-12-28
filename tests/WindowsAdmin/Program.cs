using System.Net;
using System.Text;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using NutrinSports.Admin;

static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }

var handler = new FakeHandler();
using (var client = new StoreClient("https://example.supabase.co", "public-key", handler))
{
    await client.Login("admin@example.com", "password");
    var rows = await client.GetAll("products", "select=*&order=id.asc");
    Check(rows.Count == 101, "Pagination must return both pages.");
    Check(handler.PageRequests == 2, "Expected two page requests.");
    Check(handler.AuthenticatedRequests == 3, "Expected bearer token on admin check and product requests.");
    Check(handler.RefreshRequests == 1, "Session refresh should happen once after expiry.");
    var image = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jpg");
    try
    {
        await File.WriteAllBytesAsync(image, [1, 2, 3]);
        var uploaded = await client.UploadSlide(image);
        Check(uploaded.EndsWith(".jpg") && handler.Uploads == 1, "Slide image should be uploaded once with a generated name.");
        var categoryImage = await client.UploadCategory(image);
        Check(categoryImage.EndsWith(".jpg") && handler.CategoryUploads == 1, "Category image should use the categories bucket.");
        try { await client.UploadSlide(image + ".svg"); throw new Exception("Unsupported image accepted."); }
        catch (ArgumentException) { }
    }
    finally { File.Delete(image); }
}
var denied = new FakeHandler { Admin = false };
using (var client = new StoreClient("https://example.supabase.co", "public-key", denied))
{
    try { await client.Login("user@example.com", "password"); throw new Exception("Non-admin login was accepted."); }
    catch (InvalidOperationException ex) when (ex.Message.Contains("not a store administrator")) { }
}
var factoryCalled = false;
try
{
    await AdminLogin.Authenticate("", "public-key", "admin@example.com", "password", (u, k) => { factoryCalled = true; return new StoreClient(u, k); });
    throw new Exception("Missing sign-in details were accepted.");
}
catch (ArgumentException) { Check(!factoryCalled, "Incomplete details should not start a session."); }
var loginHandler = new FakeHandler();
using (var signedIn = await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", (u, k) => new StoreClient(u, k, loginHandler)))
    Check(loginHandler.AuthenticatedRequests == 1, "Administrator check must complete before returning a session.");
var rejectedHandler = new FakeHandler { Admin = false };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "user@example.com", "password", (u, k) => new StoreClient(u, k, rejectedHandler));
    throw new Exception("Non-administrator entered the workspace.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("not a store administrator"))
{ Check(rejectedHandler.Disposed, "Rejected sessions must be disposed."); }
var badPassword = new FakeHandler { RejectLogin = true };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "wrong", (u, k) => new StoreClient(u, k, badPassword));
    throw new Exception("Invalid credentials entered the workspace.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("Request failed"))
{ Check(badPassword.Disposed, "Failed sign-ins must dispose their client."); }
if (args.Length > 0)
{
    using var assembly = File.OpenRead(args[0]);
    using var pe = new PEReader(assembly);
    var metadata = pe.GetMetadataReader();
    var handle = metadata.ManifestResources.Single(h => metadata.GetString(metadata.GetManifestResource(h).Name) == "NutrinSports.Admin.Logo.png");
    var resource = metadata.GetManifestResource(handle);
    var data = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress + checked((int)resource.Offset)).GetContent();
    int length = BitConverter.ToInt32(data.AsSpan(0, 4));
    Check(data.AsSpan(4, length).SequenceEqual(File.ReadAllBytes("assets/nutrinsports-logo.png")), "Embedded logo must match the storefront logo.");
}
try { using var client = new StoreClient("http://example.com", "public-key"); throw new Exception("HTTP URL was accepted."); }
catch (ArgumentException) { }
Console.WriteLine("Windows admin client checks passed.");

sealed class FakeHandler : HttpMessageHandler
{
    public bool Admin = true, RejectLogin, Disposed;
    protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    public int PageRequests, AuthenticatedRequests, RefreshRequests, Uploads, CategoryUploads;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!request.Headers.TryGetValues("apikey", out var keys) || keys.Single() != "public-key") throw new Exception("Missing public API key.");
        string path = request.RequestUri!.PathAndQuery;
        string content;
        if (path.Contains("grant_type=password") && RejectLogin) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        if (path.Contains("grant_type=password")) content = "{\"access_token\":\"initial\",\"refresh_token\":\"refresh\",\"expires_in\":1}";
        else if (path.Contains("grant_type=refresh_token")) { RefreshRequests++; content = "{\"access_token\":\"renewed\",\"refresh_token\":\"refresh2\",\"expires_in\":3600}"; }
        else
        {
            if (request.Headers.Authorization?.Scheme != "Bearer" || request.Headers.Authorization.Parameter != "renewed") throw new Exception("Missing user bearer token.");
            AuthenticatedRequests++;
            if (path.Contains("is_store_admin")) content = Admin ? "true" : "false";
            else if (path.StartsWith("/storage/v1/object/slides/"))
            {
                if (request.Method != HttpMethod.Post || request.Content?.Headers.ContentType?.MediaType != "image/jpeg") throw new Exception("Incorrect upload request.");
                Uploads++; content = "{}";
            }
            else if (path.StartsWith("/storage/v1/object/categories/"))
            {
                if (request.Method != HttpMethod.Post || request.Content?.Headers.ContentType?.MediaType != "image/jpeg") throw new Exception("Incorrect category upload request.");
                CategoryUploads++; content = "{}";
            }
            else if (path.Contains("products"))
            {
                PageRequests++;
                content = path.Contains("offset=0") ? "[" + string.Join(',', Enumerable.Repeat("{\"id\":1}", 100)) + "]" : "[{\"id\":2}]";
            }
            else throw new Exception("Unexpected request: " + path);
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content, Encoding.UTF8, "application/json") });
    }
}
