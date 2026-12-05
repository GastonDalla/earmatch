using System.Globalization;

namespace Earmatch.Core;

public sealed class PracticeStore
{
    private readonly object _gate = new();
    private readonly PracticeHistoryFile _file;
    private readonly TimeZoneInfo _zone;
    private readonly DayOfWeek _firstDayOfWeek;
    private readonly Action<string>? _log;
    private PracticeHistory? _history;
    private bool _mayWrite = true;

    public PracticeStore(PracticeHistoryFile file, TimeZoneInfo zone, Action<string>? log = null, DayOfWeek? firstDayOfWeek = null)
    {
        _file = file;
        _zone = zone;
        _log = log;
        _firstDayOfWeek = firstDayOfWeek ?? CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
    }

    public string? Problem
    {
        get
        {
            lock (_gate) return _problem;
        }
    }

    private string? _problem;

    public PracticeOverview Load()
    {
        lock (_gate) return PracticeOverview.From(Loaded(), _zone, _firstDayOfWeek);
    }

    public PracticeOverview Record(PracticeResult result)
    {
        lock (_gate)
        {
            var history = Loaded();
            history.Record(result);
            if (_mayWrite)
            {
                try
                {
                    _file.Save(history);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    _problem = $"not saved: {error.Message}";
                    _log?.Invoke($"Practice history not saved: {error.Message}");
                }
            }
            return PracticeOverview.From(history, _zone, _firstDayOfWeek);
        }
    }

    private PracticeHistory Loaded()
    {
        if (_history is { } history) return history;
        var loaded = _file.Load();
        if (loaded.Problem is { } problem)
        {
            _problem = problem;
            _log?.Invoke($"Practice history unreadable, starting fresh: {problem}");
        }
        if (loaded.QuarantinedPath is { } kept) _log?.Invoke($"Unreadable practice history kept as {Path.GetFileName(kept)}");
        if (loaded.IsFileInTheWay)
        {
            _mayWrite = false;
            _log?.Invoke("The practice history file was left in place; new mixes are kept until Earmatch quits");
        }
        _history = loaded.History;
        return loaded.History;
    }
}
