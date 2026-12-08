using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NAudio;
using RiffTight.Core.Audio;
using RiffTight.Core.Domain;
using System.Runtime.InteropServices;

namespace RiffTight
{
    public sealed partial class MainPage : Page
    {
        private readonly DispatcherQueueTimer _beatTimer;
        private MetronomeEngine? _engine;
        private int _tempo = 120;
        private bool _initialized;
        private int _playbackGeneration;

        public MainPage()
        {
            InitializeComponent();
            TempoInput.Minimum = Tempo.MinimumBeatsPerMinute;
            TempoInput.Maximum = Tempo.MaximumBeatsPerMinute;

            foreach (var signature in TimeSignature.Supported)
            {
                TimeSignatureInput.Items.Add(new Selection<TimeSignature>(
                    $"{signature.Numerator}/{signature.Denominator}", signature));
            }

            TimeSignatureInput.SelectedIndex = 2;
            SubdivisionInput.Items.Add(new Selection<Subdivision>("Quarter notes", Subdivision.QuarterNotes));
            SubdivisionInput.Items.Add(new Selection<Subdivision>("Eighth notes", Subdivision.EighthNotes));
            SubdivisionInput.Items.Add(new Selection<Subdivision>("Sixteenth notes", Subdivision.SixteenthNotes));
            SubdivisionInput.Items.Add(new Selection<Subdivision>("Eighth-note triplets", Subdivision.EighthNoteTriplets));
            SubdivisionInput.SelectedIndex = 0;

            _beatTimer = DispatcherQueue.CreateTimer();
            _beatTimer.Interval = TimeSpan.FromMilliseconds(25);
            _beatTimer.Tick += BeatTimer_Tick;
            Loaded += MainPage_Loaded;
            Unloaded += MainPage_Unloaded;
            _initialized = true;
            UpdateTempoControls();
        }

        private void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            _engine = new MetronomeEngine();
            _engine.PlaybackError += Engine_PlaybackError;
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e) => ReleaseAudio();

        internal void ReleaseAudio()
        {
            if (_engine is null)
            {
                return;
            }

            StopPlayback();
            _engine.PlaybackError -= Engine_PlaybackError;
            _engine.Dispose();
            _engine = null;
        }

        private void DecreaseTempoButton_Click(object sender, RoutedEventArgs e) => SetTempo(_tempo - 1);

        private void IncreaseTempoButton_Click(object sender, RoutedEventArgs e) => SetTempo(_tempo + 1);

        private void TempoInput_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (!_initialized || !double.IsFinite(args.NewValue))
            {
                return;
            }

            SetTempo((int)Math.Round(args.NewValue, MidpointRounding.AwayFromZero));
        }

        private void TimeSignatureInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_initialized && TimeSignatureInput.SelectedItem is Selection<TimeSignature> selection)
            {
                _engine?.SetTimeSignature(selection.Value);
                string beatUnit = selection.Value.BeatUnitInQuarterNotes switch
                {
                    1.5 => "dotted-quarter",
                    0.5 => "eighth-note",
                    _ => "quarter-note"
                };
                BeatUnitLabel.Text = $"BPM counts {beatUnit} beats.";
            }
        }

        private void SubdivisionInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_initialized && SubdivisionInput.SelectedItem is Selection<Subdivision> selection)
            {
                _engine?.SetSubdivision(selection.Value);
            }
        }

        private void StartStopButton_Click(object sender, RoutedEventArgs e)
        {
            if (_engine is null)
            {
                ShowError("The metronome is not ready.");
                return;
            }

            if (_engine.IsRunning)
            {
                StopPlayback();
                return;
            }

            if (TimeSignatureInput.SelectedItem is not Selection<TimeSignature> signature ||
                SubdivisionInput.SelectedItem is not Selection<Subdivision> subdivision)
            {
                ShowError("Choose a time signature and subdivision before starting.");
                return;
            }

            try
            {
                PlaybackErrorBar.IsOpen = false;
                _playbackGeneration++;
                _engine.Start(new Tempo(_tempo), signature.Value, subdivision.Value);
                StartStopButton.Content = "Stop";
                BeatStatus.Text = "Starting...";
                _beatTimer.Start();
            }
            catch (Exception ex) when (IsPlaybackException(ex))
            {
                ShowError($"Could not start audio: {ex.Message}");
            }
        }

        private void StopPlayback()
        {
            _playbackGeneration++;
            _beatTimer.Stop();
            StartStopButton.Content = "Start";
            BeatStatus.Text = "Ready";
            AccentIndicator.Visibility = Visibility.Collapsed;
            try
            {
                _engine?.Stop();
            }
            catch (Exception ex) when (IsPlaybackException(ex))
            {
                ShowError($"Could not stop audio: {ex.Message}");
            }
        }

        private void BeatTimer_Tick(DispatcherQueueTimer sender, object args)
        {
            try
            {
                PlaybackBeat? beat = _engine?.GetPlayedBeat();
                if (beat is not PlaybackBeat current)
                {
                    return;
                }

                string status = $"Beat {current.BeatInMeasure + 1} of {current.BeatsPerMeasure}";
                if (BeatStatus.Text != status)
                {
                    BeatStatus.Text = status;
                }

                AccentIndicator.Visibility = current.IsAccented ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex) when (IsPlaybackException(ex))
            {
                StopPlayback();
                ShowError($"Could not read audio position: {ex.Message}");
            }
        }

        private void Engine_PlaybackError(object? sender, MetronomePlaybackErrorEventArgs e)
        {
            int generation = _playbackGeneration;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (generation != _playbackGeneration || !ReferenceEquals(sender, _engine) ||
                    _engine?.SessionId != e.SessionId)
                {
                    return;
                }

                StopPlayback();
                ShowError($"Audio playback stopped: {e.Exception.Message}");
            });
        }

        private void SetTempo(int tempo)
        {
            int clampedTempo = Math.Clamp(tempo, Tempo.MinimumBeatsPerMinute, Tempo.MaximumBeatsPerMinute);
            if (_tempo != clampedTempo)
            {
                _tempo = clampedTempo;
                _engine?.SetTempo(new Tempo(_tempo));
            }

            UpdateTempoControls();
        }

        private void UpdateTempoControls()
        {
            TempoDisplay.Text = _tempo.ToString();
            if (TempoInput.Value != _tempo)
            {
                TempoInput.Value = _tempo;
            }
        }

        private void ShowError(string message)
        {
            PlaybackErrorBar.Message = message;
            PlaybackErrorBar.IsOpen = true;
        }

        private static bool IsPlaybackException(Exception ex) =>
            ex is MmException or InvalidOperationException or COMException;

        private sealed record Selection<T>(string Label, T Value)
        {
            public override string ToString() => Label;
        }
    }
}
