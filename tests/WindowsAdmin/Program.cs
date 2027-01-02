using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using NutrinSports.Admin;
using SkiaSharp;

static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
const string TestSetupSecret = "JBSWY3DPEHPK3PXP";
const string TestSetupUri = "otpauth://totp/NutrinSports%3Aadmin?secret=JBSWY3DPEHPK3PXP&issuer=NutrinSports";

// Opening and editing website files must preserve their original line endings.
foreach (var original in new[] { "", "one", "one\ntwo\n", "one\r\ntwo\r\n", "one\rtwo\r", "first\nsecond\r\nthird\rfour" })
{
    var document = new WebsiteTextDocument(original);
    Check(document.GetText(document.DisplayText) == original, "Opening a website file must preserve every line ending.");
}
var mixedDocument = new WebsiteTextDocument("first\nsecond\r\nthird\rfour");
mixedDocument.Update(mixedDocument.DisplayText.Replace("second", "SECOND"));
Check(mixedDocument.GetText(mixedDocument.DisplayText) == "first\nSECOND\r\nthird\rfour", "Editing a line must retain its neighboring line endings.");
mixedDocument.Update(mixedDocument.DisplayText.Replace("third", "third\r\ninserted"));
Check(mixedDocument.GetText(mixedDocument.DisplayText) == "first\nSECOND\r\nthird\ninserted\rfour", "Inserted lines must use the file's original newline style.");
mixedDocument.Update(mixedDocument.DisplayText.Replace("SECOND\r\n", ""));
Check(mixedDocument.GetText(mixedDocument.DisplayText) == "first\nthird\ninserted\rfour", "Deleting a line must preserve the other lines' endings.");

var draft = new IdleDraft("https://project.supabase.co", "admin@example.test", "folder", "index.html", "unsaved");
Check(draft.MatchesIdentity("https://project.supabase.co/", "ADMIN@example.test") && !draft.MatchesIdentity("https://other.supabase.co", "admin@example.test") && !draft.MatchesIdentity("https://project.supabase.co", "other@example.test"), "Idle drafts must only be restored to the same project and account.");
var pathDraft = new IdleDraft("https://example.test/ProjectA", "admin@example.test", "folder", null, "unsaved");
Check(!pathDraft.MatchesIdentity("https://example.test/projecta", "admin@example.test"), "Case-sensitive project paths must not share drafts.");
Check(!IdleSessionPolicy.IsExpired(false, 0, IdleSessionPolicy.TimeoutMilliseconds) && !IdleSessionPolicy.IsExpired(true, 0, IdleSessionPolicy.TimeoutMilliseconds - 1) && IdleSessionPolicy.IsExpired(true, 0, IdleSessionPolicy.TimeoutMilliseconds), "Idle logout must respect the toggle and the 30-minute threshold.");
Check(PasswordPolicy.IsValid("Example#1234") && !PasswordPolicy.IsValid("short#12") && !PasswordPolicy.IsValid("longwithoutnumber#"), "Password changes require at least 12 characters, an uppercase letter, number and symbol.");

using (var sourceImage = new SKBitmap(32, 16))
{
    sourceImage.Erase(SKColors.Gold);
    using var image = SKImage.FromBitmap(sourceImage);
    foreach (var format in new[] { SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Png, SKEncodedImageFormat.Webp })
    {
        using var encoded = image.Encode(format, 90);
        var preview = ImagePreviewDecoder.ToPng(encoded.ToArray(), 8);
        using var decoded = SKBitmap.Decode(preview);
        Check(decoded.Width == 8 && decoded.Height == 4, $"{format} preview must retain the image proportions.");
    }
}
try { ImagePreviewDecoder.ToPng(new byte[] { 1, 2, 3 }); throw new Exception("Invalid image accepted."); }
catch (ArgumentException) { }

var searchData = new Dictionary<string, List<JsonObject>>
{
    ["Products"] = new() { JsonNode.Parse("""{"id":"11111111-1111-4111-8111-111111111111","name":"Whey Protein","product_number":"NS-250"}""")!.AsObject() },
    ["Orders"] = new() { JsonNode.Parse("""{"id":"22222222-2222-4222-8222-222222222222","reference_id":"12345678901","customer":{"fullName":"Example Customer"}}""")!.AsObject() }
};
Check(AdminSearch.Find("whey", searchData).Single().Directory == "Products" && AdminSearch.Find("NS-250", searchData).Single().Directory == "Products" && AdminSearch.Find("78901", searchData).Single().Directory == "Orders", "Global search must match product names, product numbers and order references.");
try { AdminSearch.Find("x", searchData); throw new Exception("Short search accepted."); } catch (ArgumentException) { }

var directoryItems = Enumerable.Range(0, 18).Select(i => new DirectoryItem(i, $"Product {i}", i % 2 == 0 ? "Visible" : "Hidden")).ToArray();
var visiblePage = DirectoryLogic.Select(directoryItems, "product", "visible", 1, 8);
Check(visiblePage.MatchedCount == 9 && visiblePage.PageCount == 2 && visiblePage.Indices.SequenceEqual(new[] { 16 }), "Search, status filter and pagination must operate together.");
Check(DirectoryLogic.Select(directoryItems, "missing", "All", 9, 8).MatchedCount == 0 && DirectoryLogic.Select(directoryItems, "missing", "All", 9, 8).PageIndex == 0, "Empty results must reset to the first page.");
var summary = OrderSummary.Format(JsonNode.Parse("""{"id":"order-id","reference_id":"12345678901","total":100,"customer":{"fullName":"Test customer","phone":"1234567890"}}""")!.AsObject(), new[] { JsonNode.Parse("""{"product_name":"Example","quantity":2,"unit_price":50}""")!.AsObject() });
Check(summary.Contains("12345678901") && summary.Contains("Test customer") && summary.Contains("Example  × 2") && summary.Contains("TOTAL: ₹100"), "Order summary must include the actual reference, customer, items and total.");

Check(SignInFieldPolicy.MaskInitially("Supabase URL") && SignInFieldPolicy.MaskInitially("Anon Key") && SignInFieldPolicy.MaskInitially("Password"), "URL, anon key and password must start masked.");
Check(!SignInFieldPolicy.CanReveal("Supabase URL") && !SignInFieldPolicy.CanReveal("Anon Key") && SignInFieldPolicy.CanReveal("Password"), "Only the password may have a reveal control.");

Check(RecoveryCodeLogic.IsValid("123456") && RecoveryCodeLogic.IsValid("12345678") && RecoveryCodeLogic.IsValid("1234567890"), "Recovery must accept codes of six through ten digits.");
Check(!RecoveryCodeLogic.IsValid("12345") && !RecoveryCodeLogic.IsValid("12345678901") && !RecoveryCodeLogic.IsValid("12345a"), "Invalid recovery codes must be rejected.");
Check(RecoveryCodeLogic.DigitsForSlot("12 34-56", 0) == "123456" && RecoveryCodeLogic.DigitsForSlot("123456", 8) == "12", "Pasted codes must fit the remaining slots.");
Check(RecoveryCodeLogic.VisibleSlotCount(-1) == 8 && RecoveryCodeLogic.VisibleSlotCount(7) == 8 && RecoveryCodeLogic.VisibleSlotCount(8) == 9 && RecoveryCodeLogic.VisibleSlotCount(9) == 10, "Show eight slots by default and expand only for longer codes.");
Check(RecoveryCodeLogic.FocusAfterEntry(6, 1) == 7 && RecoveryCodeLogic.FocusAfterEntry(7, 1) == 7 && RecoveryCodeLogic.FocusAfterEntry(7, 2) == 8 && RecoveryCodeLogic.FocusAfterEntry(8, 2) == 9 && RecoveryCodeLogic.FocusAfterEntry(0, 8) == 7, "Entry and paste must preserve eight-slot and longer-code navigation.");
Check(RecoveryCodeLogic.MaskEmail("admin@example.com") == "a***@example.com", "The recovery destination must mask the email local part.");
var recoveryHandler = new FakeHandler();
using (var recovery = new StoreClient("https://example.supabase.co", "public-key", recoveryHandler))
{
    await recovery.RecoverMfa("send", "admin@example.com", "password");
    await recovery.RecoverMfa("send", "admin@example.com", "password");
    await recovery.RecoverMfa("verify", "admin@example.com", "password", "1234567890");
    Check(recoveryHandler.RecoveryRequests.Count == 3, "Send, resend and verify must reach the recovery function.");
    Check(recoveryHandler.RecoveryRequests[1]?["action"]?.ToString() == "send" && recoveryHandler.RecoveryRequests[2]?["code"]?.ToString() == "1234567890", "Recovery actions and the full code must be preserved.");
}

var securityHandler = new FakeHandler();
using (var security = new StoreClient("https://example.supabase.co", "public-key", securityHandler))
{
    await security.Login("admin@example.com", "password");
    await security.ChangePassword("Example#1234");
    await security.RevokeOtherSessions();
    await security.SignOutCurrent();
    Check(securityHandler.PasswordUpdates == 1 && securityHandler.OtherSessionRevocations == 1 && securityHandler.LocalSessionRevocations == 1, "Security settings must use the current user's password and other-session endpoints.");
}

var imageDir = Path.Combine(Path.GetTempPath(), "nutrinsports-product-" + Guid.NewGuid());
Directory.CreateDirectory(imageDir);
try
{
    using var bitmap = new SKBitmap(32, 16);
    bitmap.Erase(SKColors.Gold);
    using var image = SKImage.FromBitmap(bitmap);
    ProductImage? png = null;
    foreach (var (format, extension) in new[] { (SKEncodedImageFormat.Jpeg, ".jpg"), (SKEncodedImageFormat.Png, ".png"), (SKEncodedImageFormat.Webp, ".webp") })
    {
        using var encoded = image.Encode(format, 90);
        var path = Path.Combine(imageDir, "product" + extension);
        var bytes = encoded.ToArray(); await File.WriteAllBytesAsync(path, bytes);
        var prepared = await ProductImage.ReadAsync(path);
        Check(prepared.Width == 32 && prepared.Height == 16 && prepared.Bytes.SequenceEqual(bytes), $"{format} upload must retain the image bytes and dimensions.");
        if (format == SKEncodedImageFormat.Png) png = prepared;
    }
    var mismatch = Path.Combine(imageDir, "mismatch.jpg");
    await File.WriteAllBytesAsync(mismatch, png!.Bytes);
    try { await ProductImage.ReadAsync(mismatch); throw new Exception("A mismatched extension was accepted."); } catch (ArgumentException) { }
    var oversized = Path.Combine(imageDir, "oversized.png");
    using (var file = File.Create(oversized)) file.SetLength(ImagePreviewDecoder.MaxBytes + 1L);
    try { await ProductImage.ReadAsync(oversized); throw new Exception("An oversized image was accepted."); } catch (ArgumentException) { }
    var productHandler = new FakeHandler { ProductFixture = true, ExpectedProductBytes = png.Bytes };
    using var productClient = new StoreClient("https://example.supabase.co", "public-key", productHandler);
    await productClient.Login("admin@example.com", "password");
    var loaded = await ProductService.Load(productClient);
    Check(loaded.Single()["product_number"]?.ToString() == "NS-250", "An administrator must see the saved product number.");
    var oldInput = ProductInput.Create("Whey", "NS-250", "Description", "100", "120", "2", "https://legacy.example.test/old.png", null, true);
    await ProductService.Save(productClient, Guid.Parse("11111111-1111-4111-8111-111111111111"), oldInput);
    Check(productHandler.ProductSavePayload?["p_image_url"]?.ToString() == "https://legacy.example.test/old.png" && productHandler.ProductSavePayload?["p_product_number"]?.ToString() == "NS-250", "Editing without an upload must preserve the existing URL and number.");
    var uploadedUrl = await productClient.UploadProductImage(png);
    Check(uploadedUrl.StartsWith("https://example.supabase.co/storage/v1/object/public/product-images/") && productHandler.ProductUploads == 1, "Product uploads must return the public product image URL.");
    await ProductService.Save(productClient, null, oldInput with { ImageUrl = uploadedUrl });
    Check(productHandler.ProductSavePayload?["p_id"] is null && productHandler.ProductSavePayload?["p_image_url"]?.ToString() == uploadedUrl, "A new product must save its uploaded URL.");
    try { ProductInput.Create("Whey", new string('x', 81), "", "100", "", "", null, null, true); throw new Exception("A long product number was accepted."); } catch (ArgumentException) { }
}
finally { Directory.Delete(imageDir, true); }

var handler = new FakeHandler();
using (var client = new StoreClient("https://example.supabase.co", "public-key", handler))
{
    await client.Login("admin@example.com", "password");
    var rows = await client.GetAll("products", "select=*&order=id.asc");
    Check(rows.Count == 101, "Pagination must return both pages.");
    Check(handler.PageRequests == 2, "Expected two page requests.");
    Check(handler.AuthenticatedRequests == 5, "Expected bearer token on factor, policy, admin and product requests.");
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
    await AdminLogin.Authenticate("", "public-key", "admin@example.com", "password", true, (u, k) => { factoryCalled = true; return new StoreClient(u, k); });
    throw new Exception("Missing sign-in details were accepted.");
}
catch (ArgumentException) { Check(!factoryCalled, "Incomplete details should not start a session."); }
var loginHandler = new FakeHandler();
using (var signedIn = await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true, (u, k) => new StoreClient(u, k, loginHandler)))
    Check(loginHandler.AuthenticatedRequests == 3, "Factor, policy and administrator checks must complete before returning a session.");
var mfaRequired = new FakeHandler { VerifiedMfa = true };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true, (u, k) => new StoreClient(u, k, mfaRequired));
    throw new Exception("A missing second factor was accepted.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("verification is required"))
{ Check(!mfaRequired.AdminChecked && mfaRequired.Disposed, "Missing 2FA must not grant an admin session."); }
var mfaInvalid = new FakeHandler { VerifiedMfa = true, RejectMfa = true };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true,
        (u, k) => new StoreClient(u, k, mfaInvalid), () => Task.FromResult<string?>("123456"));
    throw new Exception("An invalid second factor was accepted.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("Request failed"))
{ Check(!mfaInvalid.AdminChecked && mfaInvalid.Disposed, "Invalid 2FA must not grant an admin session."); }
var mfaValid = new FakeHandler { VerifiedMfa = true };
using (var signedInMfa = await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true,
    (u, k) => new StoreClient(u, k, mfaValid), () => Task.FromResult<string?>("123456")))
    Check(signedInMfa.HasVerifiedAuthenticator && mfaValid.AdminChecked && mfaValid.MfaVerified, "Valid 2FA must precede the admin check.");
var enrollment = new FakeHandler();
using (var admin = await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true, (u, k) => new StoreClient(u, k, enrollment)))
{
    var setup = await admin.EnrollTotp();
    Check(setup.Secret == TestSetupSecret && setup.Uri == TestSetupUri && enrollment.EnrollmentRequested, "Authenticator setup must return the provider's key and URI.");
    var qr = AuthenticatorSetup.CreateQrCode(setup.Secret, setup.Uri);
    Check(qr is not null && qr.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "A matching setup URI must produce a PNG QR code.");
    if (args.Length > 1) File.WriteAllBytes(args[1], qr!);
    Check(AuthenticatorSetup.CreateQrCode(setup.Secret, "otpauth://totp/test?secret=DIFFERENT") is null, "A QR code with a different key must not be shown.");
    Check(AuthenticatorSetup.CreateQrCode(setup.Secret, "otpauth://totp/test?secret=JBSWY3DPEHPK3PXP&secret=DIFFERENT") is null, "A QR code with ambiguous keys must not be shown.");
    Check(AuthenticatorSetup.CreateQrCode(setup.Secret, null) is null, "Missing QR data must leave manual setup available.");
    Check(AuthenticatorSetup.ExportKey(setup.Secret).Contains(setup.Secret), "Saved setup key must match the enrolled factor.");
    try { await admin.VerifyFactor(setup.Id, "123"); throw new Exception("Short authenticator code was accepted."); }
    catch (ArgumentException) { Check(!enrollment.MfaVerified, "Invalid codes must not reach the provider."); }
    await admin.VerifyFactor(setup.Id, "123456");
    Check(admin.HasVerifiedAuthenticator && enrollment.MfaVerified, "Successful enrollment must establish the verified session.");
}
var missingPolicy = new FakeHandler { PolicyReady = false };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true, (u, k) => new StoreClient(u, k, missingPolicy));
    throw new Exception("Sign-in without the MFA policy was accepted.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("2FA policy"))
{ Check(!missingPolicy.AdminChecked && missingPolicy.Disposed, "Missing database policy must block the workspace."); }
var rejectedHandler = new FakeHandler { Admin = false };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "user@example.com", "password", true, (u, k) => new StoreClient(u, k, rejectedHandler));
    throw new Exception("Non-administrator entered the workspace.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("not a store administrator"))
{ Check(rejectedHandler.Disposed, "Rejected sessions must be disposed."); }
var badPassword = new FakeHandler { RejectLogin = true };
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "wrong", true, (u, k) => new StoreClient(u, k, badPassword));
    throw new Exception("Invalid credentials entered the workspace.");
}
catch (InvalidOperationException ex) when (ex.Message.Contains("Request failed"))
{ Check(badPassword.Disposed, "Failed sign-ins must dispose their client."); }
factoryCalled = false;
try
{
    await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", false, (u, k) => { factoryCalled = true; return new StoreClient(u, k); });
    throw new Exception("Sign-in without encryption consent was accepted.");
}
catch (ArgumentException) { Check(!factoryCalled, "Unchecked encryption must not start a session."); }
Check(!SignInFieldPolicy.CanReveal("Password", hasSavedSignIn: true), "A saved sign-in must disable password reveal.");
Check(SignInFieldPolicy.MaskEmail("admin@example.test") == "a•••@example.test" &&
      SignInFieldPolicy.MaskEmail("a@example.test") == "•••@example.test" &&
      SignInFieldPolicy.MaskEmail("invalid") == "•••", "Masking must always conceal part of the saved address.");

using (var admin = await AdminLogin.Authenticate("https://example.supabase.co", "public-key", "admin@example.com", "password", true,
    (u, k) => new StoreClient(u, k, new FakeHandler())))
    Check(await admin.LoadOverview() == (2, 1, 1, 3, 2), "Overview must count all records and distinguish active products and new orders.");

var temporaryDirectory = Path.Combine(Path.GetTempPath(), "nutrin-credentials-test-" + Guid.NewGuid().ToString("N"));
try
{
    var path = Path.Combine(temporaryDirectory, "sign-in.dat");
    var protector = new FakeProtector();
    var store = new CredentialStore(path, protector);
    var details = new SignInDetails("https://example.supabase.co", "public-key", "admin@example.com", "secret-password");
    Check(store.Load() is null, "A missing sign-in should not be restored.");
    var sealedData = store.Protect(details);
    Check(protector.LastPlaintext!.All(b => b == 0), "Temporary plaintext bytes must be cleared after protection.");
    Check(!File.Exists(path), "Protecting edits must not write credentials before sign-in.");
    store.Save(sealedData);
    Check(!File.ReadAllText(path).Contains("secret-password"), "Only protected bytes may be written.");
    Check(store.HasSavedSignIn && store.Unprotect(store.LoadProtected()) == details, "Saved sign-in must restore the original email and password from protected bytes.");
    Check(protector.LastPlaintext!.All(b => b == 0), "Temporary plaintext bytes must be cleared after restoration.");
    var replacement = details with { Password = "updated-password" };
    store.Save(store.Protect(replacement));
    Check(store.Load() == replacement, "Successful sign-in must replace the previous details.");
    store.Delete();
    Check(!store.HasSavedSignIn && store.Load() is null, "Forgotten sign-in must not be restored.");
}
finally { if (Directory.Exists(temporaryDirectory)) Directory.Delete(temporaryDirectory, true); }
if (args.Length > 0)
{
    using var assembly = File.OpenRead(args[0]);
    using var pe = new PEReader(assembly);
    var metadata = pe.GetMetadataReader();
    foreach (var (name, path) in new[] { ("NutrinSports.Admin.Logo.png", "assets/nutrinsports-logo.png"), ("NutrinSports.Admin.Training.jpg", "assets/training.jpg"), ("NutrinSports.Admin.SignInHero.png", "assets/admin-signin-hero.png") })
    {
        var handle = metadata.ManifestResources.Single(h => metadata.GetString(metadata.GetManifestResource(h).Name) == name);
        var resource = metadata.GetManifestResource(handle);
        var data = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress + checked((int)resource.Offset)).GetContent();
        int length = BitConverter.ToInt32(data.AsSpan(0, 4));
        Check(data.AsSpan(4, length).SequenceEqual(File.ReadAllBytes(path)), "Embedded asset must match the storefront file.");
    }
}
var contentHandler = new FakeHandler();
using (var admin = new StoreClient("https://example.supabase.co", "public-key", contentHandler))
{
    await admin.Login("admin@example.com", "password");
    var items = await PageContentService.Load(admin, "about");
    Check(items.Count == 1 && contentHandler.ContentRequests[0].Path.Contains("page=eq.about"), "Content must load for the selected page.");
    var id = Guid.Parse("12345678-1234-4123-8123-123456789012");
    await PageContentService.Save(admin, null, "contact", "faq", " Question ", " Answer ", "10");
    await PageContentService.Save(admin, id, "about", "section", "Heading", "Body", "20");
    await PageContentService.Delete(admin, id, "about");
    Check(contentHandler.ContentRequests[1].Method == HttpMethod.Post, "New content must be inserted.");
    var payload = JsonNode.Parse(contentHandler.ContentRequests[1].Body!)!;
    Check(payload["page"]!.ToString() == "contact" && payload["kind"]!.ToString() == "faq" && payload["title"]!.ToString() == "Question", "Saved text must carry its selected page and type.");
    Check(contentHandler.ContentRequests[2].Method == HttpMethod.Patch && contentHandler.ContentRequests[2].Path.Contains($"id=eq.{id}&page=eq.about"), "Edits must target the selected entry and page.");
    Check(contentHandler.ContentRequests[3].Method == HttpMethod.Delete && contentHandler.ContentRequests[3].Path.Contains($"id=eq.{id}&page=eq.about"), "Deletes must target the selected entry and page.");
    try { await PageContentService.Save(admin, null, "other", "intro", "x", "y", "0"); throw new Exception("Invalid page was accepted."); }
    catch (ArgumentException) { }
    try { await PageContentService.Save(admin, null, "about", "intro", "x", "y", "bad"); throw new Exception("Invalid order was accepted."); }
    catch (ArgumentException) { }
    contentHandler.EmptyContentResult = true;
    try { await PageContentService.Delete(admin, id, "about"); throw new Exception("A missing row was treated as deleted."); }
    catch (InvalidOperationException ex) when (ex.Message.Contains("not deleted")) { }
}
var methodsHandler = new FakeHandler();
using (var admin = new StoreClient("https://example.supabase.co", "public-key", methodsHandler))
{
    await admin.Login("admin@example.com", "password");
    var id = Guid.Parse("12345678-1234-4123-8123-123456789012");
    var input = new ContactMethodInput("email", "Email", "Get in touch", "a@example.test", "", "", "Send email", "mailto:a@example.test", "5", true);
    Check((await ContactMethodService.Load(admin)).Count == 1, "Contact methods must load.");
    await ContactMethodService.Save(admin, null, input);
    await ContactMethodService.Save(admin, id, input with { Title = "Support" });
    await ContactMethodService.Delete(admin, id);
    Check(methodsHandler.MethodRequests[1].Method == HttpMethod.Post, "Contact method must be inserted.");
    var payload = JsonNode.Parse(methodsHandler.MethodRequests[1].Body!)!;
    Check(payload["link_url"]!.ToString() == "mailto:a@example.test" && payload["active"]!.ToString() == "true", "Contact link and visibility must be saved.");
    Check(methodsHandler.MethodRequests[2].Method == HttpMethod.Patch && methodsHandler.MethodRequests[2].Path.Contains($"id=eq.{id}"), "Contact edits must target the selected entry.");
    Check(methodsHandler.MethodRequests[3].Method == HttpMethod.Delete && methodsHandler.MethodRequests[3].Path.Contains($"id=eq.{id}"), "Contact deletion must target the selected entry.");
    foreach (var link in new[] { "javascript:alert(1)", "http://example.test", "https://name:pass@example.test", "mailto:a@example.test?subject=x", "mailto:a%0ab@example.test" })
    {
        try { await ContactMethodService.Save(admin, null, input with { Url = link }); throw new Exception("Unsafe link accepted."); }
        catch (ArgumentException) { }
    }
    methodsHandler.EmptyContentResult = true;
    try { await ContactMethodService.Delete(admin, id); throw new Exception("A missing contact was treated as deleted."); }
    catch (InvalidOperationException ex) when (ex.Message.Contains("not deleted")) { }
}
try { using var client = new StoreClient("http://example.com", "public-key"); throw new Exception("HTTP URL was accepted."); }
catch (ArgumentException) { }
Console.WriteLine("Windows admin client checks passed.");

// A test double; real credential protection is provided by Windows DPAPI.
sealed class FakeProtector : ICredentialProtector
{
    public byte[]? LastPlaintext;
    public byte[] Protect(byte[] plaintext)
    {
        LastPlaintext = plaintext;
        return Encoding.ASCII.GetBytes(Convert.ToBase64String(plaintext));
    }
    public byte[] Unprotect(byte[] ciphertext)
    {
        LastPlaintext = Convert.FromBase64String(Encoding.ASCII.GetString(ciphertext));
        return LastPlaintext;
    }
}

sealed class FakeHandler : HttpMessageHandler
{
    public bool Admin = true, PolicyReady = true, RejectLogin, Disposed, EmptyContentResult, VerifiedMfa, RejectMfa, MfaVerified, AdminChecked, EnrollmentRequested, ProductFixture;
    public int ProductUploads;
    public byte[]? ExpectedProductBytes;
    public JsonNode? ProductSavePayload;
    public List<(string Path, HttpMethod Method, string? Body)> ContentRequests = [];
    public List<(string Path, HttpMethod Method, string? Body)> MethodRequests = [];
    public List<JsonNode?> RecoveryRequests = [];
    protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    public int PageRequests, AuthenticatedRequests, RefreshRequests, Uploads, CategoryUploads, PasswordUpdates, OtherSessionRevocations, LocalSessionRevocations;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!request.Headers.TryGetValues("apikey", out var keys) || keys.Single() != "public-key") throw new Exception("Missing public API key.");
        string path = request.RequestUri!.PathAndQuery;
        string content;
        if (path == "/functions/v1/admin-mfa-recovery")
        {
            if (request.Method != HttpMethod.Post || request.Headers.Authorization is not null) throw new Exception("Unexpected recovery request.");
            RecoveryRequests.Add(JsonNode.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult()));
            content = "{}";
        }
        else if (path.Contains("grant_type=password") && RejectLogin) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        else if (path.Contains("grant_type=password")) content = "{\"access_token\":\"initial\",\"refresh_token\":\"refresh\",\"expires_in\":1}";
        else if (path.Contains("grant_type=refresh_token")) { RefreshRequests++; content = "{\"access_token\":\"renewed\",\"refresh_token\":\"refresh2\",\"expires_in\":3600}"; }
        else
        {
            if (request.Headers.Authorization?.Scheme != "Bearer" || request.Headers.Authorization.Parameter is not ("renewed" or "mfa")) throw new Exception("Missing user bearer token.");
            AuthenticatedRequests++;
            if (path == "/auth/v1/user" && request.Method == HttpMethod.Put)
            {
                if (JsonNode.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult())?["password"]?.ToString() != "Example#1234") throw new Exception("Wrong password update payload.");
                PasswordUpdates++; content = "{}";
            }
            else if (path == "/auth/v1/logout?scope=others" && request.Method == HttpMethod.Post) { OtherSessionRevocations++; content = "{}"; }
            else if (path == "/auth/v1/logout?scope=local" && request.Method == HttpMethod.Post) { LocalSessionRevocations++; content = "{}"; }
            else if (path == "/auth/v1/user") content = VerifiedMfa ? "{\"factors\":[{\"id\":\"12345678-1234-4123-8123-123456789012\",\"status\":\"verified\",\"factor_type\":\"totp\"}]}" : "{\"factors\":[]}";
            else if (path == "/auth/v1/factors" && request.Method == HttpMethod.Post) { EnrollmentRequested = true; content = "{\"id\":\"12345678-1234-4123-8123-123456789012\",\"totp\":{\"secret\":\"JBSWY3DPEHPK3PXP\",\"uri\":\"otpauth://totp/NutrinSports%3Aadmin?secret=JBSWY3DPEHPK3PXP&issuer=NutrinSports\"}}"; }
            else if (path.EndsWith("/challenge")) content = "{\"id\":\"challenge\"}";
            else if (path.EndsWith("/verify"))
            {
                if (RejectMfa) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
                MfaVerified = true; content = "{\"access_token\":\"mfa\",\"refresh_token\":\"refresh2\",\"expires_in\":3600}";
            }
            else if (path.Contains("admin_mfa_policy_ready")) content = PolicyReady ? "true" : "false";
            else if (path.Contains("is_store_admin")) { AdminChecked = true; content = Admin ? "true" : "false"; }
            else if (path.StartsWith("/storage/v1/object/product-images/"))
            {
                if (request.Method != HttpMethod.Post || request.Content?.Headers.ContentType?.MediaType != "image/png" || ExpectedProductBytes is null || !request.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult().SequenceEqual(ExpectedProductBytes)) throw new Exception("Incorrect product image upload.");
                ProductUploads++; content = "{}";
            }
            else if (path == "/rest/v1/rpc/save_admin_product")
            {
                if (request.Method != HttpMethod.Post) throw new Exception("Incorrect product save request.");
                ProductSavePayload = JsonNode.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
                content = "\"11111111-1111-4111-8111-111111111111\"";
            }
            else if (path.StartsWith("/rest/v1/product_admin_numbers?"))
                content = "[{\"product_id\":\"11111111-1111-4111-8111-111111111111\",\"product_number\":\"NS-250\"}]";
            else if (path.StartsWith("/rest/v1/products?select=id,active"))
                content = """[{"id":1,"active":true},{"id":2,"active":false}]""";
            else if (path.StartsWith("/rest/v1/categories?select=id&"))
                content = """[{"id":1}]""";
            else if (path.StartsWith("/rest/v1/orders?select=id,status"))
                content = """[{"id":1,"status":"new"},{"id":2,"status":"shipped"},{"id":3,"status":"new"}]""";
            else if (ProductFixture && path.StartsWith("/rest/v1/products?"))
                content = "[{\"id\":\"11111111-1111-4111-8111-111111111111\",\"name\":\"Whey\"}]";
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
            else if (path.StartsWith("/rest/v1/page_content"))
            {
                ContentRequests.Add((path, request.Method, request.Content?.ReadAsStringAsync().GetAwaiter().GetResult()));
                content = EmptyContentResult ? "[]" : "[{\"id\":\"12345678-1234-4123-8123-123456789012\"}]";
            }
            else if (path.StartsWith("/rest/v1/contact_methods"))
            {
                MethodRequests.Add((path, request.Method, request.Content?.ReadAsStringAsync().GetAwaiter().GetResult()));
                content = EmptyContentResult ? "[]" : "[{\"id\":\"12345678-1234-4123-8123-123456789012\"}]";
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
