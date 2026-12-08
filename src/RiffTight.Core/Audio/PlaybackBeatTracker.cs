namespace RiffTight.Core.Audio;

public readonly record struct PlaybackBeat(int BeatInMeasure, int BeatsPerMeasure, bool IsAccented);

internal sealed class PlaybackBeatTracker
{
    private const int MaximumPendingBeats = 1024;
    private readonly Queue<(long Frame, PlaybackBeat Beat)> _pending = new();
    private PlaybackBeat? _current;

    public void Add(long frame, PlaybackBeat beat)
    {
        if (_pending.Count == MaximumPendingBeats)
        {
            _pending.Dequeue();
        }

        _pending.Enqueue((frame, beat));
    }

    public PlaybackBeat? AdvanceTo(long playedFrame)
    {
        while (_pending.TryPeek(out var next) && next.Frame <= playedFrame)
        {
            _current = _pending.Dequeue().Beat;
        }

        return _current;
    }
}
