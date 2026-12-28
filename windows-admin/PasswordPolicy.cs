namespace NutrinSports.Admin;

internal static class PasswordPolicy
{
    public static bool IsValid(string password) => password.Length >= 12 && password.Any(char.IsUpper) &&
        password.Any(char.IsDigit) && password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));
}
