namespace NutrinSports.Admin;

internal sealed class IdleActivityFilter : IMessageFilter
{
    public long LastActivity { get; private set; } = Environment.TickCount64;
    public void Reset() => LastActivity = Environment.TickCount64;
    public bool PreFilterMessage(ref Message message)
    {
        if (message.Msg is >= 0x0100 and <= 0x0109 or >= 0x0200 and <= 0x020e) Reset();
        return false;
    }
}
