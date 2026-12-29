// One timed stack. ApplierId is the NetworkObjectId of whoever applied it
// (kill credit for damage-over-time later; 0 if unknown).
public readonly struct TimedStack
{
    public readonly double EndTime;
    public readonly float Duration;
    public readonly ulong ApplierId;

    public TimedStack(double endTime, float duration, ulong applierId)
    {
        EndTime = endTime;
        Duration = duration;
        ApplierId = applierId;
    }
}
