namespace NutrinSports.Admin;

internal sealed record IdleDraft(string Url, string Email, string Folder, string? File, string Content)
{
    public bool MatchesIdentity(string url, string email)
    {
        if (!Uri.TryCreate(Url, UriKind.Absolute, out var original) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var candidate)) return false;
        return string.Equals(original.Scheme, candidate.Scheme, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(original.IdnHost, candidate.IdnHost, StringComparison.OrdinalIgnoreCase) && original.Port == candidate.Port &&
            string.Equals(original.AbsolutePath.TrimEnd('/'), candidate.AbsolutePath.TrimEnd('/'), StringComparison.Ordinal) &&
            string.Equals(original.Query, candidate.Query, StringComparison.Ordinal) && string.Equals(original.Fragment, candidate.Fragment, StringComparison.Ordinal) &&
            string.Equals(Email, email.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
