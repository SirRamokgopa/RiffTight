using NAudio.Wave;
using RiffTight.Core.Domain;

namespace RiffTight.Core.Audio;

internal sealed class ClickWaveProvider : IWaveProvider
{
    private const int SampleRate = 48_000;
    private const int BitsPerSample = 16;
    private const double ClickDurationSeconds = 0.012;
    private readonly object _gate = new();
    private readonly BeatScheduler _scheduler;
    private readonly PlaybackBeatTracker _beatTracker = new();
    private readonly int _clickSampleCount = (int)(SampleRate * ClickDurationSeconds);
    private TimeSignature _timeSignature;
    private long _generatedFrames;
    private int _clickSampleIndex;
    private double _clickFrequency;
    private double _clickAmplitude;

    public WaveFormat WaveFormat { get; } = new(SampleRate, BitsPerSample, 1);

    public ClickWaveProvider(Tempo tempo, TimeSignature timeSignature, Subdivision subdivision)
    {
        _scheduler = new BeatScheduler(SampleRate, tempo, timeSignature, subdivision);
        _timeSignature = timeSignature;
    }

    public PlaybackBeat? GetPlayedBeat(long playedFrames)
    {
        lock (_gate)
        {
            return _beatTracker.AdvanceTo(playedFrames);
        }
    }

    public void SetTempo(Tempo tempo)
    {
        lock (_gate)
        {
            _scheduler.SetTempo(tempo);
        }
    }

    public void SetTimeSignature(TimeSignature timeSignature)
    {
        lock (_gate)
        {
            _scheduler.SetTimeSignature(timeSignature);
            _timeSignature = timeSignature;
        }
    }

    public void SetSubdivision(Subdivision subdivision)
    {
        lock (_gate)
        {
            _scheduler.SetSubdivision(subdivision);
        }
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset + count, buffer.Length);

        if (count % WaveFormat.BlockAlign != 0)
        {
            throw new ArgumentException("The requested byte count must align to a complete PCM sample.", nameof(count));
        }

        lock (_gate)
        {
            var events = _scheduler.ReadEvents(count / WaveFormat.BlockAlign);
            foreach (var beat in events)
            {
                if (beat.IsBeat)
                {
                    _beatTracker.Add(_generatedFrames + beat.FrameOffset,
                        new PlaybackBeat(beat.BeatInMeasure, _timeSignature.BeatsPerMeasure, beat.IsAccented));
                }
            }

            _generatedFrames += count / WaveFormat.BlockAlign;
            int eventIndex = 0;

            for (int frame = 0; frame < count / WaveFormat.BlockAlign; frame++)
            {
                while (eventIndex < events.Count && events[eventIndex].FrameOffset == frame)
                {
                    StartClick(events[eventIndex].IsAccented);
                    eventIndex++;
                }

                short sample = ReadClickSample();
                int byteIndex = offset + frame * WaveFormat.BlockAlign;
                buffer[byteIndex] = (byte)(sample & 0xff);
                buffer[byteIndex + 1] = (byte)((sample >> 8) & 0xff);
            }
        }

        return count;
    }

    private void StartClick(bool accented)
    {
        _clickSampleIndex = 0;
        _clickFrequency = accented ? 1_760.0 : 1_320.0;
        _clickAmplitude = accented ? 0.8 : 0.45;
    }

    private short ReadClickSample()
    {
        if (_clickSampleIndex >= _clickSampleCount)
        {
            return 0;
        }

        double seconds = (double)_clickSampleIndex / SampleRate;
        double envelope = Math.Exp(-7.0 * seconds);
        double wave = Math.Sin(2.0 * Math.PI * _clickFrequency * seconds);
        double value = _clickAmplitude * envelope * wave;
        _clickSampleIndex++;

        return (short)Math.Clamp((int)(value * short.MaxValue), short.MinValue, short.MaxValue);
    }
}
