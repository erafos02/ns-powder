namespace NutrinSports.Admin;

internal static class RecoveryCodeLogic
{
    public const int DefaultVisibleSlots = 8;
    public const int MaximumSlots = 10;

    public static string DigitsForSlot(string text, int index) =>
        new(text.Where(char.IsAsciiDigit).Take(Math.Max(0, MaximumSlots - index)).ToArray());

    public static int VisibleSlotCount(int lastFilledIndex) =>
        Math.Clamp(lastFilledIndex + 1, DefaultVisibleSlots, MaximumSlots);

    public static int FocusAfterEntry(int index, int digitsEntered)
    {
        int position = index + digitsEntered;
        return position < DefaultVisibleSlots ? position : Math.Min(MaximumSlots - 1, position - 1);
    }

    public static bool IsValid(string code) => code.Length is >= 6 and <= 10 && code.All(char.IsAsciiDigit);

    public static string MaskEmail(string email)
    {
        int at = email.LastIndexOf('@');
        return at > 0 && at < email.Length - 1 ? email[..1] + "***" + email[at..] : "your administrator email";
    }
}
