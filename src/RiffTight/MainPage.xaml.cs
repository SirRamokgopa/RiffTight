using Microsoft.UI.Xaml.Controls;
using RiffTight.Core.Domain;

namespace RiffTight
{
    public sealed partial class MainPage : Page
    {
        private int _tempo = 120;
        private bool _isRunning;

        public MainPage()
        {
            InitializeComponent();
            TempoInput.Minimum = Tempo.MinimumBeatsPerMinute;
            TempoInput.Maximum = Tempo.MaximumBeatsPerMinute;
            UpdateTempoControls();
        }

        private void DecreaseTempoButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            SetTempo(_tempo - 1);
        }

        private void IncreaseTempoButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            SetTempo(_tempo + 1);
        }

        private void TempoInput_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (!double.IsFinite(args.NewValue))
            {
                return;
            }

            int tempo = (int)Math.Round(args.NewValue, MidpointRounding.AwayFromZero);
            SetTempo(tempo);
        }

        private void StartStopButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            _isRunning = !_isRunning;
            StartStopButton.Content = _isRunning ? "Stop" : "Start";
        }

        private void SetTempo(int tempo)
        {
            _tempo = Math.Clamp(tempo, Tempo.MinimumBeatsPerMinute, Tempo.MaximumBeatsPerMinute);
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
    }
}
