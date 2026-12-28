namespace NutrinSports.Admin;

internal static class SignInFieldPolicy
{
    public static bool MaskInitially(string title) => title is "Supabase URL" or "Anon Key" or "Password";
    public static bool CanReveal(string title) => title == "Password";
}
