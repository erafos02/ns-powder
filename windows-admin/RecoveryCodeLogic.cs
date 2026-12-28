namespace NutrinSports.Admin;

internal static class RecoveryCodeLogic
{
    public static string DigitsForSlot(string text, int index) =>
        new(text.Where(char.IsAsciiDigit).Take(Math.Max(0, 10 - index)).ToArray());

    public static bool IsValid(string code) => code.Length is >= 6 and <= 10 && code.All(char.IsAsciiDigit);

    public static string MaskEmail(string email)
    {
        int at = email.LastIndexOf('@');
        return at > 0 && at < email.Length - 1 ? email[..1] + "***" + email[at..] : "your administrator email";
    }
}
