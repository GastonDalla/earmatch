import EarmatchCore
import Foundation

enum PracticeStrings {
    static var title: String { L10n.text("Last mixes") }
    static var subtitle: String { L10n.text("Times every mix you make by ear") }
    static var waitingTitle: String { L10n.text("Waiting for a mix") }
    static var waitingBody: String { L10n.text("Play both decks together. Each mix of 8 seconds or more is timed and saved.") }
    static var emptyTitle: String { L10n.text("No mixes yet") }
    static var emptyBody: String { L10n.text("Your mixes show up here with a replay of the last one and your progress by day or by week.") }
    static var lastMix: String { L10n.text("LAST MIX") }
    static var replay: String { L10n.text("REPLAY") }
    static var progress: String { L10n.text("PROGRESS") }
    static var tempoMatch: String { L10n.text("Tempo match") }
    static var drift: String { L10n.text("Drift") }
    static var averageError: String { L10n.text("Avg error") }
    static var worstError: String { L10n.text("Worst") }
    static var notMatched: String { L10n.text("Not matched") }
    static let noValue = "—"
    static var behind: String { L10n.text("BEHIND") }
    static var ahead: String { L10n.text("AHEAD") }
    static var play: String { L10n.text("Replay") }
    static var stop: String { L10n.text("Stop") }
    static var playHint: String { L10n.text("Replays the phase error of the last transition") }
    static var stopHint: String { L10n.text("Stops the replay") }
    static var medianPerDay: String { L10n.text("Median phase error per day") }
    static var today: String { L10n.text("Today") }
    static var waitingForTempo: String { L10n.text("Saved once the decks play 8 seconds together") }
    static var noPhase: String { L10n.text("Reading the beat grids…") }
    static var matchingTempos: String { L10n.text("Matching tempos") }
    static var averageAfterMatch: String { L10n.text("Average appears once the tempos match") }
    static var waitingForDecks: String { L10n.text("Waiting for both decks to play") }
    static var temposNeverMatched: String { L10n.text("tempos never matched") }
    static var inPhase: String { L10n.text("in phase") }
    static var timeAxis: String { L10n.text("Time") }
    static var phaseErrorAxis: String { L10n.text("Phase error") }
    static var timeToMatch: String { L10n.text("Time to match") }
    static var days: String { L10n.text("Days") }
    static var weeks: String { L10n.text("Weeks") }
    static var progressPeriod: String { L10n.text("Progress period") }
    static var daysExplanation: String { L10n.text("The median of each day you mixed") }
    static var weeksExplanation: String { L10n.text("The median of each week you mixed") }
    static var medianPerWeek: String { L10n.text("Median phase error per week") }
    static var medianMatchPerDay: String { L10n.text("Median time to match per day") }
    static var medianMatchPerWeek: String { L10n.text("Median time to match per week") }
    static var mediansPerDay: String { L10n.text("Median per day") }
    static var mediansPerWeek: String { L10n.text("Median per week") }
    static var thisWeek: String { L10n.text("This week") }
    static var faster: String { L10n.text("Faster") }
    static var littleFaster: String { L10n.text("A little faster") }
    static var there: String { L10n.text("There") }
    static var littleSlower: String { L10n.text("A little slower") }
    static var slower: String { L10n.text("Slower") }
    static var pitchUnreadable: String { L10n.text("Can't read this deck's pitch") }
    static var tempoGuide: String { L10n.text("Move the tempo fader until it says There. The target stays hidden.") }
    static var tempoReady: String { L10n.text("Now bring in the next track and match it by ear.") }
    static var tempoUnreadable: String { L10n.text("Earmatch reads the pitch percentage under the jog.") }
    static var blindModeHint: String { L10n.text("Turn on Full blind mode so rekordbox hides the pitch too.") }

    private static var deckPairFormat: String { L10n.template("Deck %ld → Deck %ld") }
    private static var matchedAfterFormat: String { L10n.template("Tempos matched in %@") }
    private static var matchingFormat: String { L10n.template("Matching tempos · %@") }
    private static var averageSinceMatchFormat: String { L10n.template("Average %@ since the tempos matched") }
    private static var worstAtFormat: String { L10n.template("Worst at %@") }
    private static var downFormat: String { L10n.template("Down from %@ to %@") }
    private static var upFormat: String { L10n.template("Up from %@ to %@") }
    private static var steadyFormat: String { L10n.template("Steady at %@") }
    private static var timingFormat: String { L10n.template("Timing deck %ld → deck %ld") }
    private static var mixingIntoFormat: String { L10n.template("Mixing deck %ld into deck %ld for %@") }
    private static var temposMatchedAfterFormat: String { L10n.template("tempos matched after %@") }
    private static var temposApartFormat: String { L10n.template("tempos %@ apart") }
    private static var phaseErrorFormat: String { L10n.template("phase error %@") }
    private static var lastMixFormat: String { L10n.template("Last mix, %@, %@ long") }
    private static var driftFormat: String { L10n.template("drift %@") }
    private static var averagePhaseErrorFormat: String { L10n.template("average phase error %@") }
    private static var worstFormat: String { L10n.template("worst %@") }
    private static var replaySummaryFormat: String { L10n.template("Phase error of the last transition, %@ long") }
    private static var temposMatchedAtFormat: String { L10n.template("tempos matched at %@") }
    private static var worstErrorAtFormat: String { L10n.template("worst %@ at %@") }
    private static var noPhaseErrorFormat: String { L10n.template("%@, no phase error") }
    private static var aheadFormat: String { L10n.template("%@ ahead") }
    private static var behindFormat: String { L10n.template("%@ behind") }
    private static var randomTempoDeckFormat: String { L10n.template("Random tempo · Deck %ld") }
    private static var noTempoMatchFormat: String { L10n.template("%@, tempos not matched") }

    private static var locale: Locale { AppLanguage.locale }

    private static func fill(_ format: String, _ arguments: any CVarArg...) -> String {
        String(format: format, locale: locale, arguments: arguments)
    }

    static func deckPair(_ outgoing: Int, _ incoming: Int) -> String {
        fill(deckPairFormat, outgoing, incoming)
    }

    static func matchedAfter(_ seconds: Double) -> String {
        fill(matchedAfterFormat, duration(seconds))
    }

    static func matching(_ difference: Double?) -> String {
        guard let difference else { return matchingTempos }
        return fill(matchingFormat, bpm(difference))
    }

    static func averageSinceMatch(_ milliseconds: Double?) -> String {
        guard let milliseconds else { return averageAfterMatch }
        return fill(averageSinceMatchFormat, self.milliseconds(milliseconds))
    }

    static func lastMixDetail(_ mix: PracticeMix) -> String {
        "\(deckPair(mix.outgoingDeck, mix.incomingDeck)) · \(endTime(mix.endedAt)) · \(duration(mix.bothPlayingSeconds))"
    }

    static func worstAt(_ seconds: Double) -> String {
        fill(worstAtFormat, duration(seconds))
    }

    static func replayPosition(_ seconds: Double, of total: Double) -> String {
        "\(duration(seconds)) / \(duration(total))"
    }

    static func trend(from first: Double, to last: Double) -> String {
        trend(from: first, to: last, format: { milliseconds($0) })
    }

    static func durationTrend(from first: Double, to last: Double) -> String {
        trend(from: first, to: last, format: { duration($0) })
    }

    private static func trend(from first: Double, to last: Double, format: (Double) -> String) -> String {
        let change = last.rounded() - first.rounded()
        if change < 0 { return fill(downFormat, format(first), format(last)) }
        if change > 0 { return fill(upFormat, format(first), format(last)) }
        return fill(steadyFormat, format(last))
    }

    static func randomTempoDeck(_ deck: Int) -> String {
        fill(randomTempoDeckFormat, deck)
    }

    static func tempoStep(_ step: RandomTempoPrompt.Step) -> String {
        switch step {
        case .faster: faster
        case .littleFaster: littleFaster
        case .there: there
        case .littleSlower: littleSlower
        case .slower: slower
        case .unreadable: pitchUnreadable
        }
    }

    static func tempoCaption(_ step: RandomTempoPrompt.Step) -> String {
        switch step {
        case .there: tempoReady
        case .unreadable: tempoUnreadable
        case .faster, .littleFaster, .littleSlower, .slower: tempoGuide
        }
    }

    static func tempoAccessibility(_ prompt: RandomTempoPrompt) -> String {
        "\(randomTempoDeck(prompt.deck)). \(tempoStep(prompt.step)). \(tempoCaption(prompt.step))"
    }

    static func period(_ period: PracticeProgressPeriod) -> String {
        switch period {
        case .days: days
        case .weeks: weeks
        }
    }

    static func periodExplanation(_ period: PracticeProgressPeriod) -> String {
        switch period {
        case .days: daysExplanation
        case .weeks: weeksExplanation
        }
    }

    static func mediansPer(_ period: PracticeProgressPeriod) -> String {
        period == .days ? mediansPerDay : mediansPerWeek
    }

    static func periodLabel(_ date: Date, period: PracticeProgressPeriod, calendar: Calendar = .autoupdatingCurrent) -> String {
        switch period {
        case .days: return shortDay(date, calendar: calendar)
        case .weeks:
            if calendar.isDate(date, equalTo: Date(), toGranularity: .weekOfYear) { return thisWeek }
            return date.formatted(.dateTime.month(.abbreviated).day().locale(locale))
        }
    }

    static func statusMixing(_ outgoing: Int, _ incoming: Int) -> String {
        fill(timingFormat, outgoing, incoming)
    }

    static func statusWaiting(savedMixes: Int) -> String {
        savedMixes == 0 ? waitingForDecks : L10n.plural("Waiting for both decks · %ld mixes saved", savedMixes)
    }

    static func milliseconds(_ value: Double, signed: Bool = false) -> String {
        let rounded = value.rounded()
        let number = rounded == 0 ? 0 : rounded
        let style = FloatingPointFormatStyle<Double>.number.precision(.fractionLength(0)).locale(locale)
        let text = signed ? number.formatted(style.sign(strategy: .always(includingZero: false))) : number.formatted(style)
        return "\(text) ms"
    }

    static func bpm(_ value: Double) -> String {
        let rounded = (value * 100).rounded() / 100
        let number = rounded == 0 ? 0 : rounded
        let style = FloatingPointFormatStyle<Double>.number.precision(.fractionLength(2))
            .sign(strategy: .always(includingZero: false)).locale(locale)
        return "\(number.formatted(style)) BPM"
    }

    static func duration(_ seconds: Double) -> String {
        Duration.seconds(max(0, seconds.rounded())).formatted(.time(pattern: .minuteSecond).locale(locale))
    }

    static func shortDay(_ date: Date, calendar: Calendar = .autoupdatingCurrent) -> String {
        calendar.isDateInToday(date) ? today : date.formatted(.dateTime.month(.abbreviated).day().locale(locale))
    }

    static func endTime(_ date: Date, calendar: Calendar = .autoupdatingCurrent) -> String {
        calendar.isDateInToday(date)
            ? date.formatted(Date.FormatStyle(date: .omitted, time: .shortened, locale: locale))
            : date.formatted(.dateTime.month(.abbreviated).day().hour().minute().locale(locale))
    }

    static func liveAccessibility(_ live: PracticeLiveStatus) -> String {
        var parts = [fill(mixingIntoFormat, live.outgoingDeck, live.incomingDeck, spokenDuration(live.elapsedSeconds))]
        if let matched = live.secondsToMatch {
            parts.append(fill(temposMatchedAfterFormat, spokenDuration(matched)))
        } else if let difference = live.tempoDifferenceBPM {
            parts.append(fill(temposApartFormat, bpm(abs(difference))))
        }
        if let error = live.phaseErrorMilliseconds { parts.append(fill(phaseErrorFormat, spokenError(error))) }
        return parts.joined(separator: ". ")
    }

    static func summaryAccessibility(_ mix: PracticeMix) -> String {
        var parts = [fill(lastMixFormat, deckPair(mix.outgoingDeck, mix.incomingDeck), spokenDuration(mix.bothPlayingSeconds))]
        if let match = mix.secondsToMatch {
            parts.append(fill(temposMatchedAfterFormat, spokenDuration(match)))
        } else {
            parts.append(temposNeverMatched)
        }
        if let drift = mix.tempoDriftBPM { parts.append(fill(driftFormat, bpm(drift))) }
        if let average = mix.meanPhaseErrorMilliseconds { parts.append(fill(averagePhaseErrorFormat, milliseconds(average))) }
        if let worst = mix.worstPhaseErrorMilliseconds { parts.append(fill(worstFormat, milliseconds(worst))) }
        return parts.joined(separator: ", ")
    }

    static func replayAccessibility(duration total: Double, matchedAt: Double?, worst: (seconds: Double, error: Double)?) -> String {
        var parts = [fill(replaySummaryFormat, spokenDuration(total))]
        if let matchedAt { parts.append(fill(temposMatchedAtFormat, duration(matchedAt))) }
        if let worst { parts.append(fill(worstErrorAtFormat, spokenError(worst.error), duration(worst.seconds))) }
        return parts.joined(separator: ", ")
    }

    static func replayValue(seconds: Double, error: Double?) -> String {
        guard let error else { return duration(seconds) }
        return "\(duration(seconds)), \(spokenError(error))"
    }

    static func progressAccessibility(_ days: [(day: String, error: Double?)], period: PracticeProgressPeriod = .days) -> String {
        let entries = days.map { day in day.error.map { "\(day.day), \(milliseconds($0))" } ?? fill(noPhaseErrorFormat, day.day) }
        return "\(period == .days ? medianPerDay : medianPerWeek): \(entries.joined(separator: "; "))"
    }

    static func matchProgressAccessibility(_ periods: [(day: String, seconds: Double?)], period: PracticeProgressPeriod) -> String {
        let entries = periods.map { entry in
            entry.seconds.map { "\(entry.day), \(spokenDuration($0))" } ?? fill(noTempoMatchFormat, entry.day)
        }
        return "\(period == .days ? medianMatchPerDay : medianMatchPerWeek): \(entries.joined(separator: "; "))"
    }

    static func spokenError(_ milliseconds: Double) -> String {
        let magnitude = self.milliseconds(abs(milliseconds))
        if milliseconds.rounded() == 0 { return inPhase }
        return fill(milliseconds > 0 ? aheadFormat : behindFormat, magnitude)
    }

    static func spokenDuration(_ seconds: Double) -> String {
        Duration.seconds(max(0, seconds.rounded())).formatted(.units(allowed: [.minutes, .seconds], width: .wide).locale(locale))
    }
}
