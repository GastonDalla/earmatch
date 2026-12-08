using Earmatch.Core;

namespace Earmatch.Core.Tests;

public class PracticeHistoryTests
{
    const double Day = 86_400;
    static readonly DateTimeOffset FirstDay = DateTimeOffset.FromUnixTimeSeconds(1_793_836_800);
    static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    static PracticeMix Mix(DateTimeOffset end, double? error = 10, double? match = 5) =>
        new(Guid.NewGuid(), end.AddSeconds(-60), end, OutgoingDeck: 1, IncomingDeck: 2, BothPlayingSeconds: 60, SecondsToMatch: match,
            TempoDriftBPM: match is null ? null : 0.01, MeanPhaseErrorMilliseconds: error, WorstPhaseErrorMilliseconds: error * 2);

    static PracticeResult Result(DateTimeOffset end, double? error = 10)
    {
        var mix = Mix(end, error);
        return new PracticeResult(mix, new PracticeTrace(mix.Id, 60, 5, [new PracticeTraceSample(0, 4)]));
    }

    [Fact]
    public void RecordingAMixKeepsItAndItsTrace()
    {
        var history = new PracticeHistory();
        var result = Result(FirstDay);

        history.Record(result);

        Assert.Equal([result.Mix], history.Mixes);
        Assert.Equal(result.Trace, history.LastTrace);
    }

    [Fact]
    public void OnlyTheNewestTwoHundredMixesAreKept()
    {
        var history = new PracticeHistory();
        var results = Enumerable.Range(0, 205).Select(index => Result(FirstDay.AddSeconds(index * 120))).ToList();

        foreach (var result in results) history.Record(result);

        Assert.Equal(PracticeHistory.Capacity, history.Mixes.Count);
        Assert.Equal(results[5].Mix, history.Mixes[0]);
        Assert.Equal(results[204].Mix, history.Mixes[^1]);
        Assert.Equal(results[204].Trace, history.LastTrace);
    }

    [Fact]
    public void MixesStayInTheOrderTheyEnded()
    {
        var history = new PracticeHistory();
        var late = Result(FirstDay.AddSeconds(600));
        var early = Result(FirstDay);

        history.Record(late);
        history.Record(early);

        Assert.Equal([early.Mix, late.Mix], history.Mixes);
        Assert.Equal(early.Trace, history.LastTrace);
    }

    [Fact]
    public void ProgressIsTheMedianPhaseErrorOfEachDayOldestFirst()
    {
        var mixes = new[]
        {
            Mix(FirstDay.AddSeconds(3_600), error: 30),
            Mix(FirstDay.AddSeconds(7_200), error: 10),
            Mix(FirstDay.AddSeconds(9_000), error: 14),
            Mix(FirstDay.AddSeconds(2 * Day + 60), error: 8),
            Mix(FirstDay.AddSeconds(2 * Day + 120), error: null, match: null),
            Mix(FirstDay.AddSeconds(2 * Day + 180), error: 6),
        };

        var days = PracticeProgress.Days(mixes.Reverse().ToList(), Utc);

        Assert.Equal([FirstDay, FirstDay.AddSeconds(2 * Day)], days.Select(day => day.Day));
        Assert.Equal([3, 3], days.Select(day => day.MixCount));
        Assert.Equal([14.0, 7.0], days.Select(day => day.MedianPhaseErrorMilliseconds));
        Assert.Equal([5.0, 5.0], days.Select(day => day.MedianSecondsToMatch));
    }

    [Fact]
    public void ProgressKeepsTheMostRecentDays()
    {
        var mixes = Enumerable.Range(0, 20).Select(index => Mix(FirstDay.AddSeconds(index * Day + 60))).ToList();

        var days = PracticeProgress.Days(mixes, Utc, limit: 14);

        Assert.Equal(14, days.Count);
        Assert.Equal(FirstDay.AddSeconds(6 * Day), days[0].Day);
        Assert.Equal(FirstDay.AddSeconds(19 * Day), days[^1].Day);
    }

    [Fact]
    public void DaysFollowTheLocalCalendar()
    {
        var madrid = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
        var days = PracticeProgress.Days([Mix(FirstDay.AddSeconds(Day - 1_800))], madrid);
        Assert.Equal(FirstDay.AddSeconds(Day - 3_600), Assert.Single(days).Day);
    }

    [Fact]
    public void WeeklyProgressIsTheMedianPhaseErrorAndTimeToMatchOfEachWeekOldestFirst()
    {
        var monday = FirstDay.AddSeconds(4 * Day);
        Assert.Equal(DayOfWeek.Monday, monday.DayOfWeek);
        var mixes = new[]
        {
            Mix(FirstDay.AddSeconds(3_600), error: 30, match: 20),
            Mix(monday.AddSeconds(3_600), error: 20, match: 12),
            Mix(monday.AddSeconds(Day + 60), error: 10, match: 8),
            Mix(monday.AddSeconds(6 * Day + 60), error: 14, match: null),
            Mix(monday.AddSeconds(7 * Day + 60), error: null, match: null),
        };

        var weeks = PracticeProgress.Weeks(mixes.Reverse().ToList(), Utc, DayOfWeek.Monday);

        Assert.Equal([monday.AddSeconds(-7 * Day), monday, monday.AddSeconds(7 * Day)], weeks.Select(week => week.Day));
        Assert.Equal([1, 3, 1], weeks.Select(week => week.MixCount));
        Assert.Equal([30.0, 14.0, null], weeks.Select(week => week.MedianPhaseErrorMilliseconds));
        Assert.Equal([20.0, 10.0, null], weeks.Select(week => week.MedianSecondsToMatch));
    }

    [Fact]
    public void WeeklyProgressKeepsTheMostRecentTwelveWeeks()
    {
        var mixes = Enumerable.Range(0, 20).Select(index => Mix(FirstDay.AddSeconds(index * 7 * Day + 60))).ToList();

        var weeks = PracticeProgress.Weeks(mixes, Utc, DayOfWeek.Monday);

        Assert.Equal(12, PracticeProgress.WeekLimit);
        Assert.Equal(PracticeProgress.WeekLimit, weeks.Count);
        Assert.Equal(PracticeProgress.StartOfWeek(mixes[19].EndedAt, Utc, DayOfWeek.Monday), weeks[^1].Day);
        Assert.Equal(PracticeProgress.StartOfWeek(mixes[8].EndedAt, Utc, DayOfWeek.Monday), weeks[0].Day);
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, 4)]
    [InlineData(DayOfWeek.Sunday, 3)]
    [InlineData(DayOfWeek.Saturday, 2)]
    public void WeeksStartOnTheFirstDayOfTheUsersWeek(DayOfWeek firstDay, int startDaysAfterFirstDay)
    {
        var wednesday = FirstDay.AddSeconds(6 * Day + 3_600);
        Assert.Equal(DayOfWeek.Wednesday, wednesday.DayOfWeek);

        Assert.Equal(FirstDay.AddSeconds(startDaysAfterFirstDay * Day), PracticeProgress.StartOfWeek(wednesday, Utc, firstDay));
        Assert.Equal(firstDay, PracticeProgress.StartOfWeek(wednesday, Utc, firstDay).DayOfWeek);
    }

    [Fact]
    public void WeeksFollowTheLocalCalendar()
    {
        var madrid = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
        var justAfterMidnightOnMondayInMadrid = FirstDay.AddSeconds(4 * Day - 1_800);
        var weeks = PracticeProgress.Weeks([Mix(justAfterMidnightOnMondayInMadrid)], madrid, DayOfWeek.Monday);
        Assert.Equal(FirstDay.AddSeconds(4 * Day - 3_600), Assert.Single(weeks).Day);
    }

    [Fact]
    public void TheOverviewLeadsWithTheNewestMixAndItsTrace()
    {
        var history = new PracticeHistory();
        var first = Result(FirstDay);
        var second = Result(FirstDay.AddSeconds(300), error: 20);
        history.Record(first);
        history.Record(second);

        var overview = PracticeOverview.From(history, Utc, DayOfWeek.Monday);

        Assert.Equal(second.Mix, overview.LastMix);
        Assert.Equal(second.Trace, overview.LastTrace);
        Assert.Equal(2, overview.MixCount);
        Assert.Equal([15.0], overview.Days.Select(day => day.MedianPhaseErrorMilliseconds));
        Assert.Equal([15.0], overview.Weeks.Select(week => week.MedianPhaseErrorMilliseconds));
        Assert.Equal(overview.Days, overview.Progress(PracticeProgressPeriod.Days));
        Assert.Equal(overview.Weeks, overview.Progress(PracticeProgressPeriod.Weeks));
        Assert.Null(PracticeOverview.Empty.LastMix);
        Assert.Empty(PracticeOverview.Empty.Weeks);
    }
}

public class PracticeTraceTests
{
    static readonly PracticeTrace Trace = new(Guid.Empty, 10, 4,
    [
        new PracticeTraceSample(0, 40), new PracticeTraceSample(2, -30), new PracticeTraceSample(4, 6),
        new PracticeTraceSample(6, -12), new PracticeTraceSample(8, 3), new PracticeTraceSample(10, 1),
    ]);

    [Fact]
    public void TheErrorBetweenTwoSamplesIsInterpolated()
    {
        Assert.Equal(5, Trace.ErrorMilliseconds(1));
        Assert.Equal(-3, Trace.ErrorMilliseconds(5));
        Assert.Equal(6, Trace.ErrorMilliseconds(4));
    }

    [Fact]
    public void BeforeTheFirstOrAfterTheLastSampleTheEdgeHolds()
    {
        Assert.Equal(40, Trace.ErrorMilliseconds(-1));
        Assert.Equal(1, Trace.ErrorMilliseconds(30));
        Assert.Null((Trace with { Samples = [] }).ErrorMilliseconds(3));
    }

    [Fact]
    public void TheWorstSampleIsTheLargestErrorAfterTheTemposMatched()
    {
        Assert.Equal(new PracticeTraceSample(6, -12), Trace.WorstSample);
        Assert.Null((Trace with { MatchedAtSeconds = null }).WorstSample);
    }

    [Fact]
    public void ALiveMixIsLongEnoughAfterEightSecondsTogether()
    {
        var live = new PracticeLiveStatus(2, 1, 8, 7.9, null, null, null, null);
        Assert.False(live.IsLongEnough);
        Assert.False(live.IsMatched);
        Assert.True((live with { BothPlayingSeconds = 8, SecondsToMatch = 3 }).IsLongEnough);
        Assert.True((live with { SecondsToMatch = 3 }).IsMatched);
    }
}
