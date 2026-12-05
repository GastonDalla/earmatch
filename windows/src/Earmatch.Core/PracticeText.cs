using System.Globalization;

namespace Earmatch.Core;

public static class PracticeText
{
    public const string NoValue = "—";

    private static CultureInfo Culture => L10n.Culture ?? CultureInfo.InvariantCulture;

    public static string Milliseconds(double value, bool signed = false)
    {
        var rounded = Numbers.Round(value);
        var number = rounded == 0 ? 0 : rounded;
        var text = number.ToString("#,0", Culture);
        return (signed && number > 0 ? "+" + text : text) + " ms";
    }

    public static string Bpm(double value)
    {
        var rounded = Numbers.Round(value * 100) / 100;
        var number = rounded == 0 ? 0 : rounded;
        var text = number.ToString("N2", Culture);
        return (number > 0 ? "+" + text : text) + " BPM";
    }

    public static string Duration(double seconds)
    {
        var total = (long)Math.Max(0, Numbers.Round(seconds));
        return $"{total / 60}:{total % 60:00}";
    }

    public static string DeckPair(int outgoing, int incoming) => L10n.Format("Deck %ld → Deck %ld", outgoing, incoming);

    public static string MatchedAfter(double seconds) => L10n.Format("Tempos matched in %@", Duration(seconds));

    public static string Matching(double? difference) =>
        difference is { } value ? L10n.Format("Matching tempos · %@", Bpm(value)) : L10n.Text("Matching tempos");

    public static string AverageSinceMatch(double? milliseconds) =>
        milliseconds is { } value
            ? L10n.Format("Average %@ since the tempos matched", Milliseconds(value))
            : L10n.Text("Average appears once the tempos match");

    public static string WorstAt(double seconds) => L10n.Format("Worst at %@", Duration(seconds));

    public static string ReplayPosition(double seconds, double total) => $"{Duration(seconds)} / {Duration(total)}";

    public static string Trend(double first, double last) => Trend(first, last, value => Milliseconds(value));

    public static string DurationTrend(double first, double last) => Trend(first, last, Duration);

    private static string Trend(double first, double last, Func<double, string> format)
    {
        var change = Numbers.Round(last) - Numbers.Round(first);
        if (change < 0) return L10n.Format("Down from %@ to %@", format(first), format(last));
        if (change > 0) return L10n.Format("Up from %@ to %@", format(first), format(last));
        return L10n.Format("Steady at %@", format(last));
    }

    public static string ProgressPeriodTitle => L10n.Text("Progress period");

    public static string PhaseErrorTitle => L10n.Text("Phase error");

    public static string TimeToMatchTitle => L10n.Text("Time to match");

    public static string Period(PracticeProgressPeriod period) =>
        period == PracticeProgressPeriod.Weeks ? L10n.Text("Weeks") : L10n.Text("Days");

    public static string PeriodExplanation(PracticeProgressPeriod period) =>
        period == PracticeProgressPeriod.Weeks ? L10n.Text("The median of each week you mixed") : L10n.Text("The median of each day you mixed");

    public static string ProgressFooter(PracticeProgressPeriod period) =>
        period == PracticeProgressPeriod.Weeks ? L10n.Text("Median per week") : L10n.Text("Median per day");

    public static string PeriodLabel(DateTimeOffset start, PracticeProgressPeriod period, DateTimeOffset now, TimeZoneInfo zone, DayOfWeek firstDayOfWeek)
    {
        if (period == PracticeProgressPeriod.Days) return ShortDay(start, now, zone);
        var week = PracticeProgress.StartOfWeek(start, zone, firstDayOfWeek);
        return week == PracticeProgress.StartOfWeek(now, zone, firstDayOfWeek) ? L10n.Text("This week") : ShortDate(TimeZoneInfo.ConvertTime(start, zone).DateTime);
    }

    public static string RandomTempoDeck(int deck) => L10n.Format("Random tempo · Deck %ld", deck);

    public static string TempoStep(RandomTempoStep step) => step switch
    {
        RandomTempoStep.Faster => L10n.Text("Faster"),
        RandomTempoStep.LittleFaster => L10n.Text("A little faster"),
        RandomTempoStep.There => L10n.Text("There"),
        RandomTempoStep.LittleSlower => L10n.Text("A little slower"),
        RandomTempoStep.Slower => L10n.Text("Slower"),
        _ => L10n.Text("Can't read this deck's pitch"),
    };

    public static string TempoCaption(RandomTempoStep step) => step switch
    {
        RandomTempoStep.There => L10n.Text("Now bring in the next track and match it by ear."),
        RandomTempoStep.Unreadable => L10n.Text("Earmatch reads the pitch percentage under the jog."),
        _ => L10n.Text("Move the tempo fader until it says There. The target stays hidden."),
    };

    public static string BlindModeHint => L10n.Text("Turn on Full blind mode so rekordbox hides the pitch too.");

    public static string StatusMixing(int outgoing, int incoming) => L10n.Format("Timing deck %ld → deck %ld", outgoing, incoming);

    public static string StatusWaiting(int savedMixes) =>
        savedMixes == 0 ? L10n.Text("Waiting for both decks to play") : L10n.Plural("Waiting for both decks · %ld mixes saved", savedMixes);

    public static string ShortDay(DateTimeOffset day, DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(day, zone).DateTime;
        return local.Date == TimeZoneInfo.ConvertTime(now, zone).DateTime.Date ? L10n.Text("Today") : ShortDate(local);
    }

    private static string ShortDate(DateTime local)
    {
        var culture = Culture;
        var month = culture.DateTimeFormat.GetAbbreviatedMonthName(local.Month).TrimEnd('.');
        var monthFirst = culture.TwoLetterISOLanguageName is "en" or "iv";
        return monthFirst ? $"{month} {local.Day}" : $"{local.Day} {month}";
    }

    public static string EndTime(DateTimeOffset date, DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(date, zone).DateTime;
        var time = local.ToString(Culture.DateTimeFormat.ShortTimePattern, Culture);
        return local.Date == TimeZoneInfo.ConvertTime(now, zone).DateTime.Date ? time : $"{ShortDay(date, now, zone)}, {time}";
    }

    public static string LastMixDetail(PracticeMix mix, DateTimeOffset now, TimeZoneInfo zone) =>
        $"{DeckPair(mix.OutgoingDeck, mix.IncomingDeck)} · {EndTime(mix.EndedAt, now, zone)} · {Duration(mix.BothPlayingSeconds)}";
}
