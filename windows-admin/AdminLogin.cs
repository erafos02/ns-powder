namespace NutrinSports.Admin;

internal static class AdminLogin
{
    public static async Task<StoreClient> Authenticate(string url, string key, string email, string password, bool encryptionConfirmed, Func<string, string, StoreClient>? createClient = null, Func<Task<string?>>? requestMfaCode = null)
    {
        if (!encryptionConfirmed)
            throw new ArgumentException("Select encrypted local sign-in before signing in.");
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key) ||
            string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new ArgumentException("Enter the Supabase URL, anon key, email and password.");

        var candidate = (createClient ?? ((projectUrl, anonKey) => new StoreClient(projectUrl, anonKey)))(url, key);
        try
        {
            await candidate.Login(email.Trim(), password, requestMfaCode);
            return candidate;
        }
        catch
        {
            candidate.Dispose();
            throw;
        }
    }
}
