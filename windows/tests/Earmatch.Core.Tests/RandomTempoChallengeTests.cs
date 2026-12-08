using Earmatch.Core;

namespace Earmatch.Core.Tests;

public class RandomTempoChallengeTests
{
    static LiveDeckSnapshot Deck(int number, bool playing = true, double? pitch = 0) =>
        new(number, $"Track {number}", IsMaster: number == 1, Meter: null, PhaseInBar: 1, BeatsPerSecond: playing ? 2 : 0, PitchPercent: pitch);

    static LiveDecksSnapshot Snapshot(params LiveDeckSnapshot[] decks) => new([.. decks], 60, 2);

    [Fact]
    public void TheHiddenTargetIsOneAndAHalfToFivePercentAwayFromZeroInTenthsAndAtLeastAPointFromThePitch()
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var pitch = (seed % 21 - 10) / 4.0;
            var challenge = new RandomTempoChallenge(new Random(seed));
            challenge.Update(Snapshot(Deck(1, pitch: pitch)));

            var target = Assert.IsType<double>(challenge.Target);
            Assert.InRange(Math.Abs(target), 1.5, 5.0);
            Assert.True(Math.Abs(target * 10 - Math.Round(target * 10)) < 1e-9, $"{target} is not in tenths");
            Assert.True(Math.Abs(target - pitch) >= 1 - 1e-9, $"{target} is less than a point from {pitch}");
        }
    }

    [Fact]
    public void BothDirectionsAreDrawn()
    {
        var random = new Random(7);
        var signs = new HashSet<bool>();
        for (var draw = 0; draw < 40; draw++)
        {
            var challenge = new RandomTempoChallenge(random);
            challenge.Update(Snapshot(Deck(1)));
            signs.Add((challenge.Target ?? 0) > 0);
        }
        Assert.Equal([false, true], signs.Order());
    }

    [Fact]
    public void ThePromptSaysOnlyWhichWayToMoveNeverTheNumber()
    {
        var challenge = new RandomTempoChallenge(target: 3.4, deck: 1);

        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.Faster), challenge.Update(Snapshot(Deck(1, pitch: 0))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.LittleFaster), challenge.Update(Snapshot(Deck(1, pitch: 2.4))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.There), challenge.Update(Snapshot(Deck(1, pitch: 3.3))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.There), challenge.Update(Snapshot(Deck(1, pitch: 3.5))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.LittleSlower), challenge.Update(Snapshot(Deck(1, pitch: 3.56))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.LittleSlower), challenge.Update(Snapshot(Deck(1, pitch: 4.4))));
        Assert.Equal(new RandomTempoPrompt(1, RandomTempoStep.Slower), challenge.Update(Snapshot(Deck(1, pitch: 4.5))));
        Assert.Equal(3.4, challenge.Target);
    }

    [Fact]
    public void TheTargetStaysWhileTheSameDeckPlaysAloneAndWhileNothingPlays()
    {
        var challenge = new RandomTempoChallenge(new Random(3));
        challenge.Update(Snapshot(Deck(1, pitch: 0), Deck(2, playing: false)));
        var target = challenge.Target;

        challenge.Update(Snapshot(Deck(1, pitch: 2), Deck(2, playing: false)));
        Assert.Null(challenge.Update(Snapshot(Deck(1, playing: false), Deck(2, playing: false))));
        challenge.Update(Snapshot(Deck(1, pitch: -1), Deck(2, playing: false)));

        Assert.NotNull(target);
        Assert.Equal(target, challenge.Target);
        Assert.Equal(1, challenge.Deck);
    }

    [Fact]
    public void AMixUsesTheTargetUpAndTheNextDeckAloneGetsANewOne()
    {
        var challenge = new RandomTempoChallenge(target: 3.4, deck: 1, new Random(11));

        Assert.Null(challenge.Update(Snapshot(Deck(1, pitch: 3.4), Deck(2))));
        Assert.Null(challenge.Target);
        Assert.Null(challenge.Deck);

        var prompt = challenge.Update(Snapshot(Deck(1, playing: false), Deck(2, pitch: 3.4)));
        Assert.Equal(2, prompt?.Deck);
        var target = Assert.IsType<double>(challenge.Target);
        Assert.True(Math.Abs(target - 3.4) >= 1 - 1e-9);
    }

    [Fact]
    public void AnotherDeckPlayingAloneDrawsANewTargetForIt()
    {
        var challenge = new RandomTempoChallenge(target: 3.4, deck: 1, new Random(5));

        var prompt = challenge.Update(Snapshot(Deck(1, playing: false), Deck(2, pitch: 0)));

        Assert.Equal(2, prompt?.Deck);
        Assert.Equal(2, challenge.Deck);
        Assert.NotNull(challenge.Target);
    }

    [Fact]
    public void AnUnreadablePitchSaysSoAndWaitsToDraw()
    {
        var challenge = new RandomTempoChallenge(new Random(1));

        var prompt = challenge.Update(Snapshot(Deck(2, pitch: null)));

        Assert.Equal(new RandomTempoPrompt(2, RandomTempoStep.Unreadable), prompt);
        Assert.Null(challenge.Target);
        Assert.NotEqual(RandomTempoStep.Unreadable, challenge.Update(Snapshot(Deck(2, pitch: 1)))?.Step);
        Assert.NotNull(challenge.Target);
    }

    [Fact]
    public void NothingPlayingShowsNoPrompt()
    {
        var challenge = new RandomTempoChallenge();

        Assert.Null(challenge.Update(Snapshot(Deck(1, playing: false), Deck(2, playing: false))));
        Assert.Null(challenge.Update(Snapshot()));
        Assert.Null(challenge.Target);
        Assert.Null(challenge.Deck);
    }
}
