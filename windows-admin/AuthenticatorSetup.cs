using QRCoder;

namespace NutrinSports.Admin;

internal static class AuthenticatorSetup
{
    // Never show a QR code for a different secret than the manual setup key.
    public static byte[]? CreateQrCode(string secret, string? provisioningUri)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(provisioningUri) || provisioningUri.Length > 4096 ||
            !System.Uri.TryCreate(provisioningUri, UriKind.Absolute, out var uri) ||
            uri.Scheme != "otpauth" || uri.Host != "totp" || string.IsNullOrEmpty(uri.AbsolutePath)) return null;

        var keys = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(part => part.Length == 2 && System.Uri.UnescapeDataString(part[0]).Equals("secret", StringComparison.OrdinalIgnoreCase))
            .Select(part => System.Uri.UnescapeDataString(part[1])).ToArray();
        if (keys.Length != 1 || !string.Equals(keys[0], secret, StringComparison.OrdinalIgnoreCase)) return null;

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(provisioningUri, QRCodeGenerator.ECCLevel.Q);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(8);
    }

    public static string ExportKey(string secret) =>
        "NutrinSports authenticator setup key\n\n" + secret +
        "\n\nFinish verification in the admin app to activate this key. " +
        "Keep this file private: anyone with the key can generate your authenticator codes.\n";
}
