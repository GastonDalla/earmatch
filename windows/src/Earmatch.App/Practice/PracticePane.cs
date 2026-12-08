using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Earmatch.App.Controls;
using Earmatch.App.Drawing;
using Earmatch.App.Panes;
using Earmatch.App.Theme;
using Earmatch.Core;

namespace Earmatch.App.Practice;

public sealed class PracticePane : PaneView
{
    private const double ChartHeight = 52;

    private readonly Grid _columns;
    private readonly AccentSwitch _trainer;
    private readonly Grid _randomTempoRow;
    private readonly AccentSwitch _randomTempo;
    private readonly SegmentedPicker<PracticeProgressPeriod> _period;
    private readonly ContentControl _session = new() { Focusable = false };
    private readonly ContentControl _history = new() { Focusable = false, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly ContentControl _progressRows = new() { Focusable = false };
    private string _sessionKey = "";
    private string _historyKey = "";
    private string _progressKey = "";

    public PracticePane(MainWindowModel model) : base(model, MainWindowPane.Practice.Title)
    {
        var (trainerRow, trainer) = Parts.SwitchRow(OptionText.MixTrainerTitle, OptionText.MixTrainerSubtitle);
        _trainer = trainer;
        _trainer.Toggled += on => Model.Update((ref OverlaySettings settings) => settings.IsMixTrainerEnabled = on);
        (_randomTempoRow, _randomTempo) = Parts.SwitchRow(OptionText.RandomTempoTitle, OptionText.RandomTempoSubtitle);
        _randomTempo.Toggled += on => Model.Update((ref OverlaySettings settings) => settings.IsRandomTempoEnabled = on);
        _period = new SegmentedPicker<PracticeProgressPeriod>(PracticeText.ProgressPeriodTitle,
            PracticeProgressPeriod.AllCases.Select(value => (PracticeText.Period(value), value)).ToList(), PracticeText.PeriodExplanation,
            model.Settings.ProgressPeriod) { Width = 176 };
        _period.SelectionChanged += value => Model.Update((ref OverlaySettings settings) => settings.ProgressPeriod = value);
        _columns = Columns(Column(PaneCard.Make(null, null, trainerRow, Ui.Divider(), _randomTempoRow), _session), _history);
        SetContent(_columns);
        Refresh();
    }

    private RandomTempoPrompt? TempoPrompt =>
        Model.Settings.IsMixTrainerEnabled && Model.Settings.IsRandomTempoEnabled ? Model.TempoPrompt : null;

    private bool IsPitchHidden => Model.Settings.IsEnabled && Model.Settings.IsBlindModeEnabled;

    public override void Refresh()
    {
        var settings = Model.Settings;
        _trainer.IsOn = settings.IsMixTrainerEnabled;
        _randomTempo.IsOn = settings.IsRandomTempoEnabled;
        _randomTempoRow.IsEnabled = settings.IsMixTrainerEnabled;
        _randomTempoRow.Opacity = settings.IsMixTrainerEnabled ? 1 : 0.45;
        _period.Selected = settings.ProgressPeriod;
        _columns.Opacity = settings.IsEnabled ? 1 : 0.55;
        var overview = Model.PracticeOverview;
        var key = $"{overview.LastMix?.Id}:{overview.MixCount}:{Model.PracticeLive}";
        var sessionKey = $"{key}:{TempoPrompt}:{IsPitchHidden}";
        if (sessionKey != _sessionKey)
        {
            _sessionKey = sessionKey;
            _session.Content = SessionCard(overview);
        }
        if (key != _historyKey)
        {
            _historyKey = key;
            _history.Content = History(overview);
        }
        var progressKey = $"{key}:{settings.ProgressPeriod}";
        if (progressKey == _progressKey) return;
        _progressKey = progressKey;
        _progressRows.Content = ProgressRows(overview, settings.ProgressPeriod);
    }

    private Border SessionCard(PracticeOverview overview)
    {
        var title = Ui.Text(PracticeStrings.Title, TypeStyle.Headline, WindowTheme.PrimaryText);
        AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
        var heading = Ui.VStack(2, title, Ui.Text(PracticeStrings.Subtitle, TypeStyle.Caption, WindowTheme.SecondaryText));
        UIElement live = Model.PracticeLive is { } status ? LiveMix(status)
            : TempoPrompt is { } prompt ? TempoGuide(prompt, IsPitchHidden)
            : Waiting();
        var line = Model.PracticeLive is { } mixing && Model.IsMixing
            ? new StatusLine(StatusTone.Live, PracticeText.StatusMixing(mixing.OutgoingDeck, mixing.IncomingDeck))
            : new StatusLine(StatusTone.Waiting, PracticeText.StatusWaiting(overview.MixCount));
        return overview.LastMix is { } mix
            ? PaneCard.Make(null, null, heading, live, Ui.Divider(), Summary(mix), new CardStatusRow(line))
            : PaneCard.Make(null, null, heading, live, new CardStatusRow(line));
    }

    private static FrameworkElement LiveMix(PracticeLiveStatus live)
    {
        var pair = Ui.Text(PracticeText.DeckPair(live.OutgoingDeck, live.IncomingDeck), TypeStyle.BodyStrong, WindowTheme.PrimaryText);
        var elapsed = Ui.Text(PracticeText.Duration(live.ElapsedSeconds), TypeStyle.Status, WindowTheme.SecondaryText);
        var top = Ui.Row(pair, elapsed);

        var colour = live.IsMatched ? WindowTheme.AccentColor : WindowTheme.WaitingColor;
        var matchText = live.SecondsToMatch is { } seconds ? PracticeText.MatchedAfter(seconds) : PracticeText.Matching(live.TempoDifferenceBPM);
        var tempo = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = WindowTheme.Solid(colour, 0.10),
            BorderBrush = WindowTheme.Solid(colour, 0.22),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10 - 1, 4 - 1, 10 - 1, 4 - 1),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = Ui.HStack(Spacing.Small,
                new Icon(live.IsMatched ? IconKind.CheckCircleFill : IconKind.Metronome, 15, WindowTheme.Solid(colour), 1.8) { VerticalAlignment = VerticalAlignment.Center },
                Ui.Text(matchText, TypeStyle.Status, WindowTheme.White(0.92 * 0.88))),
        };

        var meter = new PracticeErrorMeter { Height = 34 };
        meter.Show(live.PhaseErrorMilliseconds, isDimmed: !live.IsMatched);
        var errorBrush = live.PhaseErrorMilliseconds is { } error && live.IsMatched ? PracticeErrorMeter.BrushFor(error) : WindowTheme.SecondaryText;
        var value = Ui.Text(live.PhaseErrorMilliseconds is { } shown ? PracticeText.Milliseconds(shown, signed: true) : PracticeText.NoValue,
            new TypeStyle(17, FontWeights.SemiBold, IsMono: true), errorBrush);
        value.Width = 76;
        value.TextAlignment = TextAlignment.Right;
        var meterRow = new Grid();
        meterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        meterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        meterRow.Children.Add(meter);
        value.Margin = new Thickness(Spacing.Medium, 0, 0, 0);
        Grid.SetColumn(value, 1);
        meterRow.Children.Add(value);

        var caption = !live.IsLongEnough ? PracticeStrings.WaitingForTempo
            : live.PhaseErrorMilliseconds is null && live.IsMatched ? PracticeStrings.NoPhase
            : PracticeText.AverageSinceMatch(live.MeanPhaseErrorMilliseconds);
        var view = Ui.VStack(Spacing.Small, top, tempo, meterRow, Ui.Text(caption, TypeStyle.Caption, WindowTheme.SecondaryText));
        return new SpokenGroup(view, () => PracticeSpeech.Live(live));
    }

    private static FrameworkElement Waiting()
    {
        var icon = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Background = WindowTheme.Well,
            Child = new Icon(IconKind.Metronome, 20, WindowTheme.SectionText, 1.7) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        var texts = Ui.VStack(2, Ui.Text(PracticeStrings.WaitingTitle, TypeStyle.BodyStrong, WindowTheme.PrimaryText),
            Ui.Text(PracticeStrings.WaitingBody, TypeStyle.Caption, WindowTheme.SecondaryText, wraps: true));
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        icon.VerticalAlignment = VerticalAlignment.Top;
        row.Children.Add(icon);
        texts.Margin = new Thickness(Spacing.Medium, 0, 0, 0);
        Grid.SetColumn(texts, 1);
        row.Children.Add(texts);
        return row;
    }

    private static FrameworkElement TempoGuide(RandomTempoPrompt prompt, bool isPitchHidden)
    {
        var (kind, colour) = prompt.Step switch
        {
            RandomTempoStep.Faster or RandomTempoStep.LittleFaster => (IconKind.HareFill, WindowTheme.WaitingColor),
            RandomTempoStep.Slower or RandomTempoStep.LittleSlower => (IconKind.TortoiseFill, WindowTheme.WaitingColor),
            RandomTempoStep.There => (IconKind.CheckCircleFill, WindowTheme.AccentColor),
            _ => (IconKind.QuestionCircle, WindowTheme.WithOpacity(Colors.White, 0.42)),
        };
        var icon = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Background = WindowTheme.Solid(colour, 0.12),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Icon(kind, 18, WindowTheme.Solid(colour), 1.8) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        var step = Ui.Text(PracticeText.TempoStep(prompt.Step), new TypeStyle(17, FontWeights.SemiBold),
            prompt.Step == RandomTempoStep.There ? WindowTheme.Accent : WindowTheme.PrimaryText);
        var texts = Ui.VStack(3,
            Ui.Text(PracticeText.RandomTempoDeck(prompt.Deck), TypeStyle.Caption, WindowTheme.SecondaryText),
            step,
            Ui.Text(PracticeText.TempoCaption(prompt.Step), TypeStyle.Caption, WindowTheme.SecondaryText, wraps: true),
            isPitchHidden ? null : Ui.Text(PracticeText.BlindModeHint, TypeStyle.Caption, WindowTheme.Waiting, wraps: true));
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(icon);
        texts.Margin = new Thickness(Spacing.Medium, 0, 0, 0);
        Grid.SetColumn(texts, 1);
        row.Children.Add(texts);
        return new SpokenGroup(row, () => PracticeSpeech.Tempo(prompt));
    }

    private FrameworkElement Summary(PracticeMix mix)
    {
        TextBlock Detail() => Ui.Text(PracticeText.LastMixDetail(mix, Model.Now, TimeZoneInfo.Local), TypeStyle.Status, WindowTheme.SecondaryText);
        var heading = new FirstThatFits();
        heading.Children.Add(Ui.Row(Label(PracticeStrings.LastMix), Detail()));
        heading.Children.Add(Ui.VStack(Spacing.Tight, Label(PracticeStrings.LastMix), Detail()));

        static Brush ErrorBrush(double? milliseconds) =>
            milliseconds is { } value && value <= PracticeErrorMeter.InPhase ? WindowTheme.Accent : WindowTheme.PrimaryText;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Spacing.Small) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Spacing.Small) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Place(grid, Metric(PracticeStrings.TempoMatch, mix.SecondsToMatch is { } match ? PracticeText.Duration(match) : PracticeStrings.NotMatched,
            mix.SecondsToMatch is null ? WindowTheme.Waiting : WindowTheme.PrimaryText), 0, 0);
        Place(grid, Metric(PracticeStrings.Drift, mix.TempoDriftBPM is { } drift ? PracticeText.Bpm(drift) : PracticeText.NoValue, WindowTheme.PrimaryText), 0, 2);
        Place(grid, Metric(PracticeStrings.AverageError, mix.MeanPhaseErrorMilliseconds is { } mean ? PracticeText.Milliseconds(mean) : PracticeText.NoValue,
            ErrorBrush(mix.MeanPhaseErrorMilliseconds)), 2, 0);
        Place(grid, Metric(PracticeStrings.WorstError, mix.WorstPhaseErrorMilliseconds is { } worst ? PracticeText.Milliseconds(worst) : PracticeText.NoValue,
            ErrorBrush(mix.WorstPhaseErrorMilliseconds)), 2, 2);
        return new SpokenGroup(Ui.VStack(Spacing.Small, heading, grid), () => PracticeSpeech.Summary(mix));
    }

    private static void Place(Grid grid, UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    private static Border Metric(string title, string value, Brush colour) => Ui.Surface(
        Ui.VStack(2, Ui.Text(value, new TypeStyle(17, FontWeights.SemiBold), colour), Ui.Text(title, TypeStyle.Caption, WindowTheme.SecondaryText)),
        10, WindowTheme.Well, WindowTheme.Hairline, new Thickness(12 - 1, 10 - 1, 12 - 1, 10 - 1));

    public static FrameworkElement Label(string text)
    {
        var label = new TrackedText(text, TypeStyle.Label, 2.2, WindowTheme.SectionText) { VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(label, text);
        return label;
    }

    private UIElement History(PracticeOverview overview)
    {
        if (overview.LastMix is not { } mix) return EmptyHistory();
        var cards = new List<UIElement>();
        if (overview.LastTrace is { } trace && trace.MixID == mix.Id && trace.Samples.Count > 0) cards.Add(PaneCard.Make(null, null, new PracticeReplay(trace, 76)));
        if (overview.Days.Count > 0) cards.Add(PaneCard.Make(null, null, Progress()));
        return Column([.. cards]);
    }

    private FrameworkElement Progress() =>
        Ui.VStack(Spacing.Small, Ui.Row(Label(PracticeStrings.Progress), Detached(_period)), Detached(_progressRows));

    private static T Detached<T>(T element) where T : FrameworkElement
    {
        if (element.Parent is Panel panel) panel.Children.Remove(element);
        return element;
    }

    private UIElement? ProgressRows(PracticeOverview overview, PracticeProgressPeriod period)
    {
        var periods = overview.Progress(period);
        if (periods.Count == 0) return null;
        var firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        string PeriodName(DateTimeOffset start) => PracticeText.PeriodLabel(start, period, Model.Now, TimeZoneInfo.Local, firstDayOfWeek);
        var errors = periods.Select(entry => entry.MedianPhaseErrorMilliseconds).ToList();
        var matches = periods.Select(entry => entry.MedianSecondsToMatch).ToList();
        var phaseError = new SpokenGroup(ProgressRow(PracticeText.PhaseErrorTitle, errors, PracticeText.Trend, PracticeProgressKind.PhaseError),
            () => PracticeSpeech.Progress(periods.Select(entry => (PeriodName(entry.Day), entry.MedianPhaseErrorMilliseconds)), period));
        var timeToMatch = new SpokenGroup(ProgressRow(PracticeText.TimeToMatchTitle, matches, PracticeText.DurationTrend, PracticeProgressKind.TimeToMatch),
            () => PracticeSpeech.MatchProgress(periods.Select(entry => (PeriodName(entry.Day), entry.MedianSecondsToMatch)), period));
        var footer = Footer(PeriodName(periods[0].Day), PracticeText.ProgressFooter(period), PeriodName(periods[^1].Day));
        return Ui.Surface(Ui.VStack(10, phaseError, timeToMatch, footer), 10, WindowTheme.Well, WindowTheme.Hairline, new Thickness(12 - 1));
    }

    private static FrameworkElement ProgressRow(string title, IReadOnlyList<double?> values, Func<double, double, string> trend, PracticeProgressKind kind)
    {
        var measured = values.OfType<double>().ToList();
        UIElement? trendText = null;
        if (measured.Count > 1)
        {
            var (first, last) = (measured[0], measured[^1]);
            trendText = Ui.Text(trend(first, last), TypeStyle.Status,
                Math.Round(last, MidpointRounding.AwayFromZero) < Math.Round(first, MidpointRounding.AwayFromZero) ? WindowTheme.Accent : WindowTheme.SecondaryText);
        }
        var chart = new PracticeProgressView { Height = ChartHeight, Kind = kind, Values = values };
        return Ui.VStack(6, Ui.Row(Ui.Text(title, TypeStyle.Caption, WindowTheme.SecondaryText), trendText, Spacing.Small, VerticalAlignment.Bottom), chart);
    }

    public static Grid Footer(string left, string centre, string right)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var style = new TypeStyle(10.5, FontWeights.Normal);
        var leftText = Ui.Text(left, style, WindowTheme.SectionText);
        var centreText = Ui.Text(centre, style, WindowTheme.SectionText);
        centreText.HorizontalAlignment = HorizontalAlignment.Center;
        centreText.Margin = new Thickness(Spacing.Small, 0, Spacing.Small, 0);
        var rightText = Ui.Text(right, style, WindowTheme.SectionText);
        grid.Children.Add(leftText);
        Grid.SetColumn(centreText, 1);
        grid.Children.Add(centreText);
        Grid.SetColumn(rightText, 2);
        grid.Children.Add(rightText);
        return grid;
    }

    private static Border EmptyHistory()
    {
        var body = Ui.Text(PracticeStrings.EmptyBody, TypeStyle.Caption, WindowTheme.SecondaryText, wraps: true);
        body.TextAlignment = TextAlignment.Center;
        body.MaxWidth = 280;
        var title = Ui.Text(PracticeStrings.EmptyTitle, TypeStyle.Headline, WindowTheme.PrimaryText);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        var icon = new Icon(IconKind.ChartUptrend, 28, WindowTheme.SectionText, 2) { HorizontalAlignment = HorizontalAlignment.Center };
        var stack = Ui.VStack(Spacing.Small, icon, title, body);
        stack.VerticalAlignment = VerticalAlignment.Center;
        stack.HorizontalAlignment = HorizontalAlignment.Center;
        var card = Ui.Surface(stack, 14, WindowTheme.Card, WindowTheme.Hairline, new Thickness(Spacing.Large - 1));
        card.VerticalAlignment = VerticalAlignment.Stretch;
        AutomationProperties.SetName(card, $"{PracticeStrings.EmptyTitle}. {PracticeStrings.EmptyBody}");
        return card;
    }
}
