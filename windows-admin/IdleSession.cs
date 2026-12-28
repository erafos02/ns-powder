namespace NutrinSports.Admin;

internal static class IdleSessionPolicy
{
    public const long TimeoutMilliseconds = 30 * 60 * 1000;
    public static bool IsExpired(bool enabled, long lastActivity, long now) => enabled && now >= lastActivity && now - lastActivity >= TimeoutMilliseconds;
}
