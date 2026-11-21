using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._Crescent.FactionOps;

// counts down by itself between states
public sealed class CountdownLabel : Label
{
    [Dependency] private readonly IGameTiming _timing = default!;

    private TimeSpan _end;
    private string _loc = string.Empty;
    private int _shown = -1;

    public CountdownLabel()
    {
        IoCManager.InjectDependencies(this);
    }

    public void Set(int seconds, string loc)
    {
        _end = _timing.RealTime + TimeSpan.FromSeconds(seconds);
        _loc = loc;
        _shown = -1;
        Refresh();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        Refresh();
    }

    private void Refresh()
    {
        var left = (int) Math.Max(0, (_end - _timing.RealTime).TotalSeconds);
        if (left == _shown)
            return;

        _shown = left;
        Text = Loc.GetString(_loc, ("time", Format(left)));
    }

    public static string Format(int seconds)
    {
        var minutes = seconds / 60 % 60;
        var secs = seconds % 60;
        return seconds >= 3600 ? $"{seconds / 3600}:{minutes:D2}:{secs:D2}" : $"{minutes:D2}:{secs:D2}";
    }
}
