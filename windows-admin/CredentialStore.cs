using System.Security.Cryptography;
using System.Text.Json;

namespace NutrinSports.Admin;

internal sealed record SignInDetails(string Url, string Key, string Email, string Password);

internal interface ICredentialProtector
{
    byte[] Protect(byte[] plaintext);
    byte[] Unprotect(byte[] ciphertext);
}

internal sealed class CredentialStore(string path, ICredentialProtector protector)
{
    public byte[] Protect(SignInDetails details)
    {
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(details);
        try { return protector.Protect(plaintext); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    public SignInDetails Unprotect(byte[] protectedData)
    {
        var plaintext = protector.Unprotect(protectedData);
        try { return JsonSerializer.Deserialize<SignInDetails>(plaintext) ?? throw new InvalidDataException("Saved sign-in is invalid."); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    public bool HasSavedSignIn => File.Exists(path);

    public byte[] LoadProtected() => File.ReadAllBytes(path);

    public SignInDetails? Load() => File.Exists(path) ? Unprotect(File.ReadAllBytes(path)) : null;

    public void Save(byte[] protectedData)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidOperationException("Sign-in storage is unavailable.");
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temporary, protectedData);
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public void Delete() => File.Delete(path);
}
