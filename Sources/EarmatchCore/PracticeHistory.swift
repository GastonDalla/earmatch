import Foundation

public struct PracticeHistory: Equatable, Sendable {
    public static let capacity = 200

    public private(set) var mixes: [PracticeMix]
    public private(set) var lastTrace: PracticeTrace?

    public init(mixes: [PracticeMix] = [], lastTrace: PracticeTrace? = nil) {
        self.mixes = Array(mixes.sorted { $0.endedAt < $1.endedAt }.suffix(Self.capacity))
        self.lastTrace = lastTrace
    }

    public mutating func record(_ result: PracticeResult) {
        let index = mixes.lastIndex { $0.endedAt <= result.mix.endedAt }.map { $0 + 1 } ?? 0
        mixes.insert(result.mix, at: index)
        if mixes.count > Self.capacity { mixes.removeFirst(mixes.count - Self.capacity) }
        lastTrace = result.trace
    }
}

public struct PracticeDay: Equatable, Hashable, Sendable, Identifiable {
    public var day: Date
    public var mixCount: Int
    public var medianPhaseErrorMilliseconds: Double?
    public var medianSecondsToMatch: Double?

    public var id: Date { day }

    public init(day: Date, mixCount: Int, medianPhaseErrorMilliseconds: Double?, medianSecondsToMatch: Double?) {
        self.day = day
        self.mixCount = mixCount
        self.medianPhaseErrorMilliseconds = medianPhaseErrorMilliseconds
        self.medianSecondsToMatch = medianSecondsToMatch
    }
}

public enum PracticeProgress {
    public static let dayLimit = 14
    public static let weekLimit = 12

    public static func days(from mixes: [PracticeMix], calendar: Calendar, limit: Int = dayLimit) -> [PracticeDay] {
        periods(from: mixes, limit: limit) { calendar.startOfDay(for: $0) }
    }

    public static func weeks(from mixes: [PracticeMix], calendar: Calendar, limit: Int = weekLimit) -> [PracticeDay] {
        periods(from: mixes, limit: limit) { calendar.dateInterval(of: .weekOfYear, for: $0)?.start ?? calendar.startOfDay(for: $0) }
    }

    private static func periods(from mixes: [PracticeMix], limit: Int, start: (Date) -> Date) -> [PracticeDay] {
        let byPeriod = Dictionary(grouping: mixes) { start($0.endedAt) }
        return byPeriod.keys.sorted().suffix(limit).map { period in
            let mixes = byPeriod[period] ?? []
            return PracticeDay(day: period, mixCount: mixes.count,
                               medianPhaseErrorMilliseconds: median(mixes.compactMap(\.meanPhaseErrorMilliseconds)),
                               medianSecondsToMatch: median(mixes.compactMap(\.secondsToMatch)))
        }
    }

    static func median(_ values: [Double]) -> Double? {
        guard !values.isEmpty else { return nil }
        let sorted = values.sorted()
        let middle = sorted.count / 2
        return sorted.count.isMultiple(of: 2) ? (sorted[middle - 1] + sorted[middle]) / 2 : sorted[middle]
    }
}

public struct PracticeOverview: Equatable, Sendable {
    public var lastMix: PracticeMix?
    public var lastTrace: PracticeTrace?
    public var mixCount: Int
    public var days: [PracticeDay]
    public var weeks: [PracticeDay]

    public static let empty = PracticeOverview(lastMix: nil, lastTrace: nil, mixCount: 0, days: [], weeks: [])

    public init(lastMix: PracticeMix?, lastTrace: PracticeTrace?, mixCount: Int, days: [PracticeDay], weeks: [PracticeDay] = []) {
        self.lastMix = lastMix
        self.lastTrace = lastTrace
        self.mixCount = mixCount
        self.days = days
        self.weeks = weeks
    }

    public init(history: PracticeHistory, calendar: Calendar) {
        self.init(lastMix: history.mixes.last,
                  lastTrace: history.lastTrace,
                  mixCount: history.mixes.count,
                  days: PracticeProgress.days(from: history.mixes, calendar: calendar),
                  weeks: PracticeProgress.weeks(from: history.mixes, calendar: calendar))
    }

    public func progress(_ period: PracticeProgressPeriod) -> [PracticeDay] {
        switch period {
        case .days: days
        case .weeks: weeks
        }
    }
}
