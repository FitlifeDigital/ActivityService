namespace Activity.Api.Domain;

public class InactivityPolicy
{
    public const int NoActivity = -1;
    private readonly TimeSpan _inactivityLimit;

    public InactivityPolicy(TimeSpan inactivityLimit)
    {
        _inactivityLimit = inactivityLimit;
    }

    public bool IsInactive(DateTime? lastActivityUtc, DateTime nowUtc)
    {
        if (lastActivityUtc is null)
            return true;

        return (nowUtc - lastActivityUtc.Value) >= _inactivityLimit;
    }

    public int DaysSinceLastActivity(DateTime? lastActivityUtc, DateTime nowUtc)
    {
        if (lastActivityUtc is null)
            return NoActivity;

        return (int)(nowUtc - lastActivityUtc.Value).TotalDays;
    }
}