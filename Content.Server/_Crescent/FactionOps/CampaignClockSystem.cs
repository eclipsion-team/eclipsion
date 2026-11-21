namespace Content.Server._Crescent.FactionOps;

// wall clock for everything that has to keep running between rounds
public sealed class CampaignClockSystem : EntitySystem
{
    private long _skipped;

    public long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + _skipped;

    // admin/testing, not saved
    public void Skip(long seconds)
    {
        _skipped += seconds;
    }
}
