using NAudio.Wave;
using RiffTight.Core.Domain;

namespace RiffTight.Core.Audio;

public sealed class MetronomePlaybackErrorEventArgs(Exception exception, long sessionId) : EventArgs
{
    public Exception Exception { get; } = exception;
    public long SessionId { get; } = sessionId;
}

public sealed class MetronomeEngine : IDisposable
{
    private readonly object _gate = new();
    private WaveOutEvent? _output;
    private ClickWaveProvider? _provider;
    private bool _disposed;
    private long _sessionId;

    public event EventHandler<MetronomePlaybackErrorEventArgs>? PlaybackError;

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _output is not null;
            }
        }
    }

    public long SessionId
    {
        get
        {
            lock (_gate)
            {
                return _sessionId;
            }
        }
    }

    public void Start(Tempo tempo, TimeSignature timeSignature, Subdivision subdivision)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_output is not null)
            {
                return;
            }

            var provider = new ClickWaveProvider(tempo, timeSignature, subdivision);
            var output = new WaveOutEvent
            {
                DesiredLatency = 80
            };
            output.PlaybackStopped += Output_PlaybackStopped;

            try
            {
                output.Init(provider);
                output.Play();
            }
            catch
            {
                output.PlaybackStopped -= Output_PlaybackStopped;
                output.Dispose();
                throw;
            }

            _provider = provider;
            _output = output;
            _sessionId++;
        }
    }

    public PlaybackBeat? GetPlayedBeat()
    {
        lock (_gate)
        {
            if (_output is null || _provider is null)
            {
                return null;
            }

            long playedFrames = _output.GetPosition() / _provider.WaveFormat.BlockAlign;
            return _provider.GetPlayedBeat(playedFrames);
        }
    }

    public void SetTempo(Tempo tempo)
    {
        lock (_gate)
        {
            _provider?.SetTempo(tempo);
        }
    }

    public void SetTimeSignature(TimeSignature timeSignature)
    {
        lock (_gate)
        {
            _provider?.SetTimeSignature(timeSignature);
        }
    }

    public void SetSubdivision(Subdivision subdivision)
    {
        lock (_gate)
        {
            _provider?.SetSubdivision(subdivision);
        }
    }

    public void Stop()
    {
        WaveOutEvent? output;
        lock (_gate)
        {
            output = _output;
            _output = null;
            _provider = null;
        }

        StopAndDispose(output);
    }

    public void Dispose()
    {
        WaveOutEvent? output;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            output = _output;
            _output = null;
            _provider = null;
        }

        StopAndDispose(output);
    }

    private void Output_PlaybackStopped(object? sender, StoppedEventArgs e)
    {
        long sessionId;
        lock (_gate)
        {
            if (!ReferenceEquals(sender, _output))
            {
                return;
            }

            sessionId = _sessionId;
        }

        var exception = e.Exception ?? new InvalidOperationException("The audio output stopped unexpectedly.");
        PlaybackError?.Invoke(this, new MetronomePlaybackErrorEventArgs(exception, sessionId));
    }

    private void StopAndDispose(WaveOutEvent? output)
    {
        if (output is null)
        {
            return;
        }

        output.PlaybackStopped -= Output_PlaybackStopped;
        try
        {
            output.Stop();
        }
        finally
        {
            output.Dispose();
        }
    }
}
