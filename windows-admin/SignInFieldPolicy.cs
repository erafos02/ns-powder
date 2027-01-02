namespace NutrinSports.Admin;

internal static class SignInFieldPolicy
{
    public static bool MaskInitially(string title) => title is "Supabase URL" or "Anon Key" or "Password";
    public static bool CanReveal(string title, bool hasSavedSignIn = false) => title == "Password" && !hasSavedSignIn;

    public static string MaskEmail(string email)
    {
        var separator = email.LastIndexOf('@');
        if (separator <= 0 || separator == email.Length - 1) return "•••";
        var first = System.Globalization.StringInfo.GetNextTextElement(email);
        return (first.Length < separator ? first : "") + "•••" + email[separator..];
    }
}
