namespace RiffTight.Core.Domain;

public readonly record struct Tempo
{
    public const int MinimumBeatsPerMinute = 40;
    public const int MaximumBeatsPerMinute = 300;

    public int BeatsPerMinute { get; }

    public Tempo(int beatsPerMinute)
    {
        if (beatsPerMinute is < MinimumBeatsPerMinute or > MaximumBeatsPerMinute)
        {
            throw new ArgumentOutOfRangeException(
                nameof(beatsPerMinute),
                beatsPerMinute,
                $"Tempo must be between {MinimumBeatsPerMinute} and {MaximumBeatsPerMinute} BPM.");
        }

        BeatsPerMinute = beatsPerMinute;
    }
}
