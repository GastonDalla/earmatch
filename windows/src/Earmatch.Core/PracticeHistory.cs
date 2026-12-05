namespace Earmatch.Core;

public sealed class PracticeHistory
{
    public const int Capacity = 200;

    private readonly List<PracticeMix> _mixes;

    public PracticeHistory(IEnumerable<PracticeMix>? mixes = null, PracticeTrace? lastTrace = null)
    {
        _mixes = (mixes ?? []).OrderBy(mix => mix.EndedAt).TakeLast(Capacity).ToList();
        LastTrace = lastTrace;
    }

    public IReadOnlyList<PracticeMix> Mixes => _mixes;
    public PracticeTrace? LastTrace { get; private set; }

    public void Record(PracticeResult result)
    {
        var index = _mixes.FindLastIndex(mix => mix.EndedAt <= result.Mix.EndedAt) + 1;
        _mixes.Insert(index, result.Mix);
        if (_mixes.Count > Capacity) _mixes.RemoveRange(0, _mixes.Count - Capacity);
        LastTrace = result.Trace;
    }
}

public sealed record PracticeDay(DateTimeOffset Day, int MixCount, double? MedianPhaseErrorMilliseconds, double? MedianSecondsToMatch);

public static class PracticeProgress
{
    public const int DayLimit = 14;
    public const int WeekLimit = 12;

    public static ValueList<PracticeDay> Days(IReadOnlyList<PracticeMix> mixes, TimeZoneInfo zone, int limit = DayLimit) =>
        Periods(mixes, limit, moment => StartOfDay(moment, zone));

    public static ValueList<PracticeDay> Weeks(IReadOnlyList<PracticeMix> mixes, TimeZoneInfo zone, DayOfWeek firstDayOfWeek, int limit = WeekLimit) =>
        Periods(mixes, limit, moment => StartOfWeek(moment, zone, firstDayOfWeek));

    private static ValueList<PracticeDay> Periods(IReadOnlyList<PracticeMix> mixes, int limit, Func<DateTimeOffset, DateTimeOffset> start) =>
        mixes.GroupBy(mix => start(mix.EndedAt))
            .OrderBy(group => group.Key)
            .TakeLast(limit)
            .Select(group => new PracticeDay(group.Key, group.Count(),
                Median(group.Select(mix => mix.MeanPhaseErrorMilliseconds)),
                Median(group.Select(mix => mix.SecondsToMatch))))
            .ToValueList();

    public static DateTimeOffset StartOfDay(DateTimeOffset moment, TimeZoneInfo zone) => LocalMidnight(TimeZoneInfo.ConvertTime(moment, zone).DateTime.Date, zone);

    public static DateTimeOffset StartOfWeek(DateTimeOffset moment, TimeZoneInfo zone, DayOfWeek firstDayOfWeek)
    {
        var local = TimeZoneInfo.ConvertTime(moment, zone).DateTime.Date;
        var daysIntoWeek = ((int)local.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        return LocalMidnight(local.AddDays(-daysIntoWeek), zone);
    }

    private static DateTimeOffset LocalMidnight(DateTime date, TimeZoneInfo zone) => new(date, zone.GetUtcOffset(date));

    internal static double? Median(IEnumerable<double?> values)
    {
        var sorted = values.OfType<double>().Order().ToList();
        if (sorted.Count == 0) return null;
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 0 ? (sorted[middle - 1] + sorted[middle]) / 2 : sorted[middle];
    }
}

public sealed record PracticeOverview(PracticeMix? LastMix, PracticeTrace? LastTrace, int MixCount, ValueList<PracticeDay> Days)
{
    public static PracticeOverview Empty { get; } = new(null, null, 0, []);

    public ValueList<PracticeDay> Weeks { get; init; } = [];

    public ValueList<PracticeDay> Progress(PracticeProgressPeriod period) => period == PracticeProgressPeriod.Weeks ? Weeks : Days;

    public static PracticeOverview From(PracticeHistory history, TimeZoneInfo zone, DayOfWeek firstDayOfWeek) =>
        new(history.Mixes.Count > 0 ? history.Mixes[^1] : null, history.LastTrace, history.Mixes.Count, PracticeProgress.Days(history.Mixes, zone))
        {
            Weeks = PracticeProgress.Weeks(history.Mixes, zone, firstDayOfWeek),
        };
}
