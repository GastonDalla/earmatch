import Testing
import EarmatchCore

struct SeededGenerator: RandomNumberGenerator {
    private var state: UInt64

    init(seed: UInt64) { state = seed }

    mutating func next() -> UInt64 {
        state &+= 0x9E37_79B9_7F4A_7C15
        var mixed = state
        mixed = (mixed ^ (mixed >> 30)) &* 0xBF58_476D_1CE4_E5B9
        mixed = (mixed ^ (mixed >> 27)) &* 0x94D0_49BB_1331_11EB
        return mixed ^ (mixed >> 31)
    }
}

struct RandomTempoChallengeTests {
    static func deck(_ number: Int, playing: Bool = true, pitch: Double? = 0) -> LiveDeckSnapshot {
        LiveDeckSnapshot(number: number, title: "Track \(number)", isMaster: number == 1, meter: nil,
                         phaseInBar: 1, beatsPerSecond: playing ? 2 : 0, pitchPercent: pitch)
    }

    static func snapshot(_ decks: LiveDeckSnapshot...) -> LiveDecksSnapshot {
        LiveDecksSnapshot(decks: decks, framesPerSecond: 60, latencyMilliseconds: 2)
    }

    @Test func `the hidden target is 1.5 to 5 percent away from zero, in tenths, and at least a point from the pitch`() throws {
        for seed in 0 ..< 400 {
            var random = SeededGenerator(seed: UInt64(seed))
            let pitch = Double(seed % 21 - 10) / 4
            var challenge = RandomTempoChallenge()
            _ = challenge.update(Self.snapshot(Self.deck(1, pitch: pitch)), using: &random)

            let target = try #require(challenge.target)
            #expect((1.5 ... 5.0).contains(abs(target)))
            #expect(abs(target * 10 - (target * 10).rounded()) < 1e-9)
            #expect(abs(target - pitch) >= 1 - 1e-9)
        }
    }

    @Test func `both directions are drawn`() {
        var random = SeededGenerator(seed: 7)
        var signs = Set<Bool>()
        for _ in 0 ..< 40 {
            var challenge = RandomTempoChallenge()
            _ = challenge.update(Self.snapshot(Self.deck(1)), using: &random)
            signs.insert((challenge.target ?? 0) > 0)
        }
        #expect(signs == [true, false])
    }

    @Test func `the prompt says only which way to move, never the number`() {
        var challenge = RandomTempoChallenge(target: 3.4, deck: 1)

        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 0))) == RandomTempoPrompt(deck: 1, step: .faster))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 2.4))) == RandomTempoPrompt(deck: 1, step: .littleFaster))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 3.3))) == RandomTempoPrompt(deck: 1, step: .there))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 3.5))) == RandomTempoPrompt(deck: 1, step: .there))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 3.56))) == RandomTempoPrompt(deck: 1, step: .littleSlower))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 4.4))) == RandomTempoPrompt(deck: 1, step: .littleSlower))
        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 4.5))) == RandomTempoPrompt(deck: 1, step: .slower))
        #expect(challenge.target == 3.4)
    }

    @Test func `the target stays while the same deck plays alone, and while nothing plays`() {
        var random = SeededGenerator(seed: 3)
        var challenge = RandomTempoChallenge()
        _ = challenge.update(Self.snapshot(Self.deck(1, pitch: 0), Self.deck(2, playing: false)), using: &random)
        let target = challenge.target

        _ = challenge.update(Self.snapshot(Self.deck(1, pitch: 2), Self.deck(2, playing: false)), using: &random)
        #expect(challenge.update(Self.snapshot(Self.deck(1, playing: false), Self.deck(2, playing: false)), using: &random) == nil)
        _ = challenge.update(Self.snapshot(Self.deck(1, pitch: -1), Self.deck(2, playing: false)), using: &random)

        #expect(challenge.target == target)
    }

    @Test func `a mix uses the target up and the next deck alone gets a new one`() {
        var challenge = RandomTempoChallenge(target: 3.4, deck: 1)

        #expect(challenge.update(Self.snapshot(Self.deck(1, pitch: 3.4), Self.deck(2))) == nil)
        #expect(challenge.target == nil)

        var random = SeededGenerator(seed: 11)
        let prompt = challenge.update(Self.snapshot(Self.deck(1, playing: false), Self.deck(2, pitch: 3.4)), using: &random)
        #expect(prompt?.deck == 2)
        #expect(challenge.target != nil)
        #expect(abs((challenge.target ?? 0) - 3.4) >= 1 - 1e-9)
    }

    @Test func `another deck playing alone draws a new target for it`() {
        var random = SeededGenerator(seed: 5)
        var challenge = RandomTempoChallenge(target: 3.4, deck: 1)

        let prompt = challenge.update(Self.snapshot(Self.deck(1, playing: false), Self.deck(2, pitch: 0)), using: &random)

        #expect(prompt?.deck == 2)
        #expect(challenge.deck == 2)
    }

    @Test func `an unreadable pitch says so and waits to draw`() {
        var random = SeededGenerator(seed: 1)
        var challenge = RandomTempoChallenge()

        let prompt = challenge.update(Self.snapshot(Self.deck(2, pitch: nil)), using: &random)

        #expect(prompt == RandomTempoPrompt(deck: 2, step: .unreadable))
        #expect(challenge.target == nil)
        #expect(challenge.update(Self.snapshot(Self.deck(2, pitch: 1)), using: &random)?.step != .unreadable)
        #expect(challenge.target != nil)
    }

    @Test func `nothing playing shows no prompt`() {
        var challenge = RandomTempoChallenge()

        #expect(challenge.update(Self.snapshot(Self.deck(1, playing: false), Self.deck(2, playing: false))) == nil)
        #expect(challenge.update(Self.snapshot()) == nil)
        #expect(challenge.target == nil)
    }
}
