namespace RiffTight.Core.Domain;

public sealed record TimeSignature
{
    public int Numerator { get; }
    public int Denominator { get; }
    public int BeatsPerMeasure => IsCompound ? Numerator / 3 : Numerator;
    public int BeatUnitQuarterNoteNumerator => IsCompound ? 3 : 1;
    public int BeatUnitQuarterNoteDenominator => IsCompound || Denominator == 8 ? 2 : 1;
    public double BeatUnitInQuarterNotes =>
        (double)BeatUnitQuarterNoteNumerator / BeatUnitQuarterNoteDenominator;

    private bool IsCompound => Denominator == 8 && Numerator is 6 or 9 or 12;

    public TimeSignature(int numerator, int denominator)
    {
        if (!IsSupported(numerator, denominator))
        {
            throw new ArgumentOutOfRangeException(
                nameof(numerator),
                $"Time signature {numerator}/{denominator} is not supported.");
        }

        Numerator = numerator;
        Denominator = denominator;
    }

    private static bool IsSupported(int numerator, int denominator)
    {
        return denominator switch
        {
            4 => numerator is 2 or 3 or 4 or 5,
            8 => numerator is 6 or 7 or 9 or 12,
            _ => false
        };
    }

    public static IReadOnlyList<TimeSignature> Supported { get; } = Array.AsReadOnly(
    [
        new TimeSignature(2, 4),
        new TimeSignature(3, 4),
        new TimeSignature(4, 4),
        new TimeSignature(5, 4),
        new TimeSignature(6, 8),
        new TimeSignature(7, 8),
        new TimeSignature(9, 8),
        new TimeSignature(12, 8)
    ]);
}
