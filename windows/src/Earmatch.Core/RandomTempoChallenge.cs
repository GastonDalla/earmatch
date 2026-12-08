namespace Earmatch.Core;

public enum RandomTempoStep
{
    Faster,
    LittleFaster,
    There,
    LittleSlower,
    Slower,
    Unreadable,
}

public sealed record RandomTempoPrompt(int Deck, RandomTempoStep Step);

public sealed class RandomTempoChallenge
{
    public const double LowestOffset = 1.5;
    public const double HighestOffset = 5.0;
    public const double OffsetStep = 0.1;
    public const double MinimumMove = 1.0;
    public const double NearRange = 1.0;
    public const double Tolerance = 0.1;
    private const double Epsilon = 1e-9;

    private readonly Random _random;

    public RandomTempoChallenge(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public RandomTempoChallenge(double target, int deck, Random? random = null) : this(random)
    {
        Target = target;
        Deck = deck;
    }

    public int? Deck { get; private set; }

    public double? Target { get; private set; }

    public RandomTempoPrompt? Update(LiveDecksSnapshot snapshot)
    {
        var playing = snapshot.Decks.Where(deck => deck.IsPlaying).ToList();
        if (playing.Count > 1)
        {
            Deck = null;
            Target = null;
            return null;
        }
        if (playing.Count == 0) return null;
        var alone = playing[0];
        if (alone.Number != Deck)
        {
            Deck = alone.Number;
            Target = null;
        }
        if (alone.PitchPercent is not { } pitch) return new RandomTempoPrompt(alone.Number, RandomTempoStep.Unreadable);
        var target = Target ?? DrawTarget(pitch);
        Target = target;
        return new RandomTempoPrompt(alone.Number, Step(pitch, target));
    }

    private double DrawTarget(double pitch)
    {
        var low = (int)Math.Round(LowestOffset / OffsetStep);
        var high = (int)Math.Round(HighestOffset / OffsetStep);
        var candidates = Enumerable.Range(low, high - low + 1)
            .Select(steps => Math.Round(steps * OffsetStep, 1))
            .SelectMany(offset => new[] { offset, -offset })
            .Where(offset => Math.Abs(offset - pitch) >= MinimumMove - Epsilon)
            .ToList();
        return candidates.Count == 0 ? HighestOffset : candidates[_random.Next(candidates.Count)];
    }

    private static RandomTempoStep Step(double pitch, double target)
    {
        var gap = target - pitch;
        if (Math.Abs(gap) <= Tolerance + Epsilon) return RandomTempoStep.There;
        if (gap > 0) return gap <= NearRange + Epsilon ? RandomTempoStep.LittleFaster : RandomTempoStep.Faster;
        return -gap <= NearRange + Epsilon ? RandomTempoStep.LittleSlower : RandomTempoStep.Slower;
    }
}
