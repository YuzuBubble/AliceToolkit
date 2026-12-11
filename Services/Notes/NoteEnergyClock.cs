using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

public static class NoteEnergyClock
{
    public const int RecoverySecondsPerPoint = 360;

    public static NoteEnergyState Project(NoteSnapshot snapshot, DateTimeOffset now)
    {
        var current = snapshot.Energy;
        var limit = snapshot.EnergyLimit;
        if (current is int known && limit is int cap && known >= cap)
        {
            return new NoteEnergyState(known, cap, 0);
        }

        if (snapshot.SecondsToFull is not int fullTime || fullTime < 0 ||
            (fullTime == 0 && current is int below && limit is int maximum && below < maximum))
        {
            return new NoteEnergyState(current, limit, null);
        }

        var elapsed = Math.Max(0, Math.Floor((now - snapshot.CapturedAt).TotalSeconds));
        var remaining = (int)Math.Max(0, fullTime - elapsed);
        if (current is int baseline && limit is int upper)
        {
            var unfilled = (int)Math.Ceiling(remaining / (double)RecoverySecondsPerPoint);
            current = Math.Clamp(upper - unfilled, baseline, upper);
        }
        return new NoteEnergyState(current, limit, remaining);
    }

    public static NoteSnapshot Mock(DateTimeOffset now) => new(now, 219, 240, 20 * RecoverySecondsPerPoint + 5,
        "已刮", "经营中", new NoteProgress(300, 400), new NoteProgress(1, 2), IsMock: true);
}
