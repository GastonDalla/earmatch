import Foundation

public struct RandomTempoPrompt: Equatable, Sendable {
    public enum Step: Equatable, Sendable {
        case faster
        case littleFaster
        case there
        case littleSlower
        case slower
        case unreadable
    }

    public var deck: Int
    public var step: Step

    public init(deck: Int, step: Step) {
        self.deck = deck
        self.step = step
    }
}

public struct RandomTempoChallenge: Sendable {
    public static let offsetRange = 1.5 ... 5.0
    public static let offsetStep = 0.1
    public static let minimumMove = 1.0
    public static let nearRange = 1.0
    public static let tolerance = 0.1
    static let epsilon = 1e-9

    public private(set) var deck: Int?
    public private(set) var target: Double?

    public init() {}

    public init(target: Double, deck: Int) {
        self.target = target
        self.deck = deck
    }

    public mutating func update(_ snapshot: LiveDecksSnapshot) -> RandomTempoPrompt? {
        var random = SystemRandomNumberGenerator()
        return update(snapshot, using: &random)
    }

    public mutating func update(_ snapshot: LiveDecksSnapshot, using random: inout some RandomNumberGenerator) -> RandomTempoPrompt? {
        let playing = snapshot.decks.filter(\.isPlaying)
        if playing.count > 1 {
            deck = nil
            target = nil
            return nil
        }
        guard let alone = playing.first else { return nil }
        if alone.number != deck {
            deck = alone.number
            target = nil
        }
        guard let pitch = alone.pitchPercent else { return RandomTempoPrompt(deck: alone.number, step: .unreadable) }
        let target = target ?? Self.drawTarget(awayFrom: pitch, using: &random)
        self.target = target
        return RandomTempoPrompt(deck: alone.number, step: Self.step(from: pitch, to: target))
    }

    static func drawTarget(awayFrom pitch: Double, using random: inout some RandomNumberGenerator) -> Double {
        let low = Int((offsetRange.lowerBound / offsetStep).rounded())
        let high = Int((offsetRange.upperBound / offsetStep).rounded())
        let candidates = (low ... high).flatMap { tenths -> [Double] in
            let offset = Double(tenths) * offsetStep
            return [offset, -offset]
        }.filter { abs($0 - pitch) >= minimumMove - epsilon }
        return candidates.randomElement(using: &random) ?? offsetRange.upperBound
    }

    static func step(from pitch: Double, to target: Double) -> RandomTempoPrompt.Step {
        let gap = target - pitch
        if abs(gap) <= tolerance + epsilon { return .there }
        if gap > 0 { return gap <= nearRange + epsilon ? .littleFaster : .faster }
        return -gap <= nearRange + epsilon ? .littleSlower : .slower
    }
}
