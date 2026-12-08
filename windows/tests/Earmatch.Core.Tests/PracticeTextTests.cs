using Earmatch.Core;

namespace Earmatch.Core.Tests;

public class PracticeTextTests
{
    static T Spanish<T>(Func<T> body) => L10n.WithOverride(LocalizationCatalog.Load("es"), body);
    static T English<T>(Func<T> body) => L10n.WithOverride(LocalizationCatalog.Load("en"), body);

    [Fact]
    public void MillisecondsAreRoundedAndSignedOnlyWhenAsked()
    {
        Assert.Equal("6 ms", PracticeText.Milliseconds(6.4));
        Assert.Equal("+6 ms", PracticeText.Milliseconds(6.4, signed: true));
        Assert.Equal("-15 ms", PracticeText.Milliseconds(-14.5, signed: true));
        Assert.Equal("0 ms", PracticeText.Milliseconds(-0.2, signed: true));
        Assert.Equal("1,250 ms", English(() => PracticeText.Milliseconds(1250)));
    }

    [Fact]
    public void TempoDifferencesShowTwoDecimalsInTheUsersNumbers()
    {
        Assert.Equal("+0.02 BPM", English(() => PracticeText.Bpm(0.0201)));
        Assert.Equal("+0,02 BPM", Spanish(() => PracticeText.Bpm(0.0201)));
        Assert.Equal("-0,10 BPM", Spanish(() => PracticeText.Bpm(-0.1)));
        Assert.Equal("0,00 BPM", Spanish(() => PracticeText.Bpm(-0.001)));
    }

    [Theory]
    [InlineData(46, "0:46")]
    [InlineData(70.4, "1:10")]
    [InlineData(3_665, "61:05")]
    [InlineData(-3, "0:00")]
    [InlineData(59.5, "1:00")]
    public void DurationsReadMinutesAndSeconds(double seconds, string expected)
    {
        Assert.Equal(expected, PracticeText.Duration(seconds));
    }

    [Fact]
    public void TheTrendSaysWhetherTheErrorWentDownUpOrStayed()
    {
        Assert.Equal("Down from 39 ms to 11 ms", English(() => PracticeText.Trend(39.2, 11)));
        Assert.Equal("Bajó de 39 ms a 11 ms", Spanish(() => PracticeText.Trend(39.2, 11)));
        Assert.Equal("Up from 11 ms to 39 ms", English(() => PracticeText.Trend(11, 39)));
        Assert.Equal("Steady at 12 ms", English(() => PracticeText.Trend(12.3, 11.6)));
    }

    [Fact]
    public void TheWaitingLineCountsTheSavedMixes()
    {
        Assert.Equal("Waiting for both decks to play", English(() => PracticeText.StatusWaiting(0)));
        Assert.Equal("Waiting for both decks · 1 mix saved", English(() => PracticeText.StatusWaiting(1)));
        Assert.Equal("Esperando ambos decks · 17 mezclas guardadas", Spanish(() => PracticeText.StatusWaiting(17)));
    }

    [Fact]
    public void TheLiveMixNamesItsDecksAndItsTempoMatch()
    {
        Assert.Equal("Deck 2 → Deck 1", English(() => PracticeText.DeckPair(2, 1)));
        Assert.Equal("Tempos ajustados en 0:11", Spanish(() => PracticeText.MatchedAfter(11)));
        Assert.Equal("Media de 9 ms desde que coinciden los tempos", Spanish(() => PracticeText.AverageSinceMatch(9)));
        Assert.Equal("Matching tempos · +0.30 BPM", English(() => PracticeText.Matching(0.3)));
        Assert.Equal("Matching tempos", English(() => PracticeText.Matching(null)));
        Assert.Equal("Cronometrando deck 2 → deck 1", Spanish(() => PracticeText.StatusMixing(2, 1)));
    }

    [Fact]
    public void DaysReadTodayOrAShortDate()
    {
        var zone = TimeZoneInfo.Utc;
        var now = new DateTimeOffset(2026, 11, 12, 18, 0, 0, TimeSpan.Zero);
        Assert.Equal("Today", English(() => PracticeText.ShortDay(now.AddHours(-17), now, zone)));
        Assert.Equal("Hoy", Spanish(() => PracticeText.ShortDay(now.AddHours(-17), now, zone)));
        Assert.Equal("Nov 1", English(() => PracticeText.ShortDay(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), now, zone)));
        Assert.Equal("1 nov", Spanish(() => PracticeText.ShortDay(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), now, zone)));
    }

    [Fact]
    public void TheLastMixLineNamesItsDecksEndAndLength()
    {
        var zone = TimeZoneInfo.Utc;
        var now = new DateTimeOffset(2026, 11, 12, 18, 0, 0, TimeSpan.Zero);
        var mix = new PracticeMix(Guid.Empty, now.AddMinutes(-11), now.AddMinutes(-10), 2, 1, 70, 13, 0.02, 11, 25);
        var line = Spanish(() => PracticeText.LastMixDetail(mix, now, zone));
        Assert.StartsWith("Deck 2 → Deck 1 · ", line);
        Assert.Contains("17:50", line);
        Assert.EndsWith(" · 1:10", line);
    }

    [Fact]
    public void TheTimeToMatchTrendReadsMinutesAndSeconds()
    {
        Assert.Equal("Down from 0:26 to 0:13", English(() => PracticeText.DurationTrend(26.4, 13)));
        Assert.Equal("Bajó de 0:26 a 0:13", Spanish(() => PracticeText.DurationTrend(26.4, 13)));
        Assert.Equal("Up from 0:09 to 1:05", English(() => PracticeText.DurationTrend(9, 65)));
        Assert.Equal("Steady at 0:12", English(() => PracticeText.DurationTrend(12.3, 11.6)));
    }

    [Fact]
    public void TheProgressPeriodsReadAsDaysOrWeeks()
    {
        Assert.Equal(["Days", "Weeks"], English(() => PracticeProgressPeriod.AllCases.Select(PracticeText.Period).ToList()));
        Assert.Equal(["Días", "Semanas"], Spanish(() => PracticeProgressPeriod.AllCases.Select(PracticeText.Period).ToList()));
        Assert.Equal("The median of each week you mixed", English(() => PracticeText.PeriodExplanation(PracticeProgressPeriod.Weeks)));
        Assert.Equal("La mediana de cada día en que mezclaste", Spanish(() => PracticeText.PeriodExplanation(PracticeProgressPeriod.Days)));
        Assert.Equal("Median per day", English(() => PracticeText.ProgressFooter(PracticeProgressPeriod.Days)));
        Assert.Equal("Mediana por semana", Spanish(() => PracticeText.ProgressFooter(PracticeProgressPeriod.Weeks)));
        Assert.Equal(("Progress period", "Phase error", "Time to match"),
            English(() => (PracticeText.ProgressPeriodTitle, PracticeText.PhaseErrorTitle, PracticeText.TimeToMatchTitle)));
    }

    [Fact]
    public void AWeekReadsThisWeekOrTheDateItStarts()
    {
        var zone = TimeZoneInfo.Utc;
        var now = new DateTimeOffset(2026, 12, 4, 18, 0, 0, TimeSpan.Zero);
        var thisWeek = PracticeProgress.StartOfWeek(now, zone, DayOfWeek.Monday);
        var lastWeek = thisWeek.AddDays(-7);

        Assert.Equal("This week", English(() => PracticeText.PeriodLabel(thisWeek, PracticeProgressPeriod.Weeks, now, zone, DayOfWeek.Monday)));
        Assert.Equal("Esta semana", Spanish(() => PracticeText.PeriodLabel(thisWeek, PracticeProgressPeriod.Weeks, now, zone, DayOfWeek.Monday)));
        Assert.Equal("Nov 23", English(() => PracticeText.PeriodLabel(lastWeek, PracticeProgressPeriod.Weeks, now, zone, DayOfWeek.Monday)));
        Assert.Equal("23 nov", Spanish(() => PracticeText.PeriodLabel(lastWeek, PracticeProgressPeriod.Weeks, now, zone, DayOfWeek.Monday)));
        Assert.Equal("Today", English(() => PracticeText.PeriodLabel(now.AddHours(-17), PracticeProgressPeriod.Days, now, zone, DayOfWeek.Monday)));
        Assert.Equal("Nov 23", English(() => PracticeText.PeriodLabel(lastWeek, PracticeProgressPeriod.Days, now, zone, DayOfWeek.Monday)));
    }

    [Fact]
    public void TheRandomTempoGuideNamesItsDeckAndTheWayToMove()
    {
        Assert.Equal("Random tempo · Deck 2", English(() => PracticeText.RandomTempoDeck(2)));
        Assert.Equal("Tempo al azar · Deck 2", Spanish(() => PracticeText.RandomTempoDeck(2)));
        Assert.Equal(["Faster", "A little faster", "There", "A little slower", "Slower", "Can't read this deck's pitch"],
            English(() => Enum.GetValues<RandomTempoStep>().Select(PracticeText.TempoStep).ToList()));
        Assert.Equal(["Más rápido", "Un poco más rápido", "Ahí está", "Un poco más lento", "Más lento", "No se puede leer el pitch de este deck"],
            Spanish(() => Enum.GetValues<RandomTempoStep>().Select(PracticeText.TempoStep).ToList()));
        var guide = "Move the tempo fader until it says There. The target stays hidden.";
        Assert.Equal([guide, guide, "Now bring in the next track and match it by ear.", guide, guide, "Earmatch reads the pitch percentage under the jog."],
            English(() => Enum.GetValues<RandomTempoStep>().Select(PracticeText.TempoCaption).ToList()));
        Assert.Equal("Activa el Modo a ciegas total para que rekordbox también oculte el pitch.", Spanish(() => PracticeText.BlindModeHint));
    }
}

