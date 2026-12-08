namespace RiffTight.Core.Domain;

public readonly record struct BeatEvent(
    int FrameOffset,
    int BeatInMeasure,
    long SubdivisionIndex,
    bool IsBeat,
    bool IsAccented,
    TimeSignature TimeSignature);

public sealed class BeatScheduler
{
    private readonly int _sampleRate;
    private Tempo _tempo;
    private TimeSignature _timeSignature;
    private Subdivision _subdivision;
    private Tempo? _pendingTempo;
    private TimeSignature? _pendingTimeSignature;
    private Subdivision? _pendingSubdivision;
    private long _framePosition;
    private long _nextBeatFrame;
    private long _nextSubdivisionFrame;
    private long _beatIndex;
    private long _subdivisionIndex;
    private long _beatRemainder;
    private long _subdivisionRemainder;

    public BeatScheduler(
        int sampleRate,
        Tempo tempo,
        TimeSignature timeSignature,
        Subdivision subdivision)
    {
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        }

        _sampleRate = sampleRate;
        _tempo = tempo;
        _timeSignature = timeSignature;
        _subdivision = subdivision;
    }

    public IReadOnlyList<BeatEvent> ReadEvents(int frameCount)
    {
        if (frameCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        }

        var events = new List<BeatEvent>();
        long endFrame = _framePosition + frameCount;

        while (true)
        {
            bool hasBeat = _nextBeatFrame < endFrame;
            bool hasSubdivision = _nextSubdivisionFrame < endFrame;
            if (!hasBeat && !hasSubdivision)
            {
                break;
            }

            long eventFrame = hasBeat && hasSubdivision
                ? Math.Min(_nextBeatFrame, _nextSubdivisionFrame)
                : hasBeat ? _nextBeatFrame : _nextSubdivisionFrame;
            bool isBeat = hasBeat && _nextBeatFrame == eventFrame;
            if (isBeat)
            {
                ApplyPendingChanges();
            }

            bool isSubdivision = _nextSubdivisionFrame == eventFrame;
            int beatInMeasure = isBeat ? (int)(_beatIndex % _timeSignature.BeatsPerMeasure) : -1;
            long subdivisionIndex = isSubdivision ? _subdivisionIndex : -1;

            events.Add(new BeatEvent(
                (int)(eventFrame - _framePosition),
                beatInMeasure,
                subdivisionIndex,
                isBeat,
                isBeat && beatInMeasure == 0,
                _timeSignature));

            if (isBeat)
            {
                _nextBeatFrame += GetNextBeatInterval();
                _beatIndex++;
            }

            if (isSubdivision)
            {
                _nextSubdivisionFrame += GetNextSubdivisionInterval();
                _subdivisionIndex++;
            }
        }

        _framePosition = endFrame;
        return events;
    }

    public void SetTempo(Tempo tempo)
    {
        _pendingTempo = tempo;
    }

    public void SetTimeSignature(TimeSignature timeSignature)
    {
        ArgumentNullException.ThrowIfNull(timeSignature);
        _pendingTimeSignature = timeSignature;
    }

    public void SetSubdivision(Subdivision subdivision)
    {
        _ = GetNoteDuration(subdivision);
        _pendingSubdivision = subdivision;
    }

    private void ApplyPendingChanges()
    {
        if (_pendingTempo is null && _pendingTimeSignature is null && _pendingSubdivision is null)
        {
            return;
        }

        if (_pendingTempo is Tempo tempo)
        {
            _tempo = tempo;
            _pendingTempo = null;
            _beatRemainder = 0;
        }

        if (_pendingTimeSignature is TimeSignature signature)
        {
            _timeSignature = signature;
            _pendingTimeSignature = null;
            _beatIndex = 0;
        }

        if (_pendingSubdivision is Subdivision subdivision)
        {
            _subdivision = subdivision;
            _pendingSubdivision = null;
        }

        ResetSubdivisionGrid();
    }

    private long GetNextBeatInterval()
    {
        return GetNextInterval(_sampleRate * 60L, _tempo.BeatsPerMinute, ref _beatRemainder);
    }

    private long GetNextSubdivisionInterval()
    {
        (int noteNumerator, int noteDenominator) = GetNoteDuration(_subdivision);
        long frameNumerator = (long)_sampleRate * 60 * noteNumerator * _timeSignature.BeatUnitQuarterNoteDenominator;
        long frameDenominator = (long)_tempo.BeatsPerMinute * noteDenominator * _timeSignature.BeatUnitQuarterNoteNumerator;
        return GetNextInterval(frameNumerator, frameDenominator, ref _subdivisionRemainder);
    }

    private static long GetNextInterval(long numerator, long denominator, ref long remainder)
    {
        long frames = numerator / denominator;
        remainder += numerator % denominator;

        if (remainder >= denominator)
        {
            frames++;
            remainder -= denominator;
        }

        return frames;
    }

    private void ResetSubdivisionGrid()
    {
        _nextSubdivisionFrame = _nextBeatFrame;
        _subdivisionIndex = 0;
        _subdivisionRemainder = 0;
    }

    private static (int Numerator, int Denominator) GetNoteDuration(Subdivision subdivision)
    {
        return subdivision switch
        {
            Subdivision.QuarterNotes => (1, 1),
            Subdivision.EighthNotes => (1, 2),
            Subdivision.SixteenthNotes => (1, 4),
            Subdivision.EighthNoteTriplets => (1, 3),
            _ => throw new ArgumentOutOfRangeException(nameof(subdivision))
        };
    }
}
