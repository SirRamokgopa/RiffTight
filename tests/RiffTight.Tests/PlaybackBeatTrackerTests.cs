using RiffTight.Core.Audio;
using RiffTight.Core.Domain;

namespace RiffTight.Tests;

[TestClass]
public sealed class PlaybackBeatTrackerTests
{
    [TestMethod]
    public void TrackerReportsOnlyTheLatestBeatReachedByTheDevice()
    {
        var tracker = new PlaybackBeatTracker();
        var first = new PlaybackBeat(0, 4, true);
        var second = new PlaybackBeat(1, 4, false);
        var third = new PlaybackBeat(2, 4, false);
        tracker.Add(100, first);
        tracker.Add(200, second);
        tracker.Add(300, third);

        Assert.IsNull(tracker.AdvanceTo(99));
        Assert.AreEqual(first, tracker.AdvanceTo(100));
        Assert.AreEqual(first, tracker.AdvanceTo(199));
        Assert.AreEqual(third, tracker.AdvanceTo(350));
        Assert.AreEqual(third, tracker.AdvanceTo(400));
    }

    [TestMethod]
    public void ProviderKeepsBufferedBeatPositionsAndMetersAcrossChanges()
    {
        var provider = new ClickWaveProvider(new Tempo(120), new TimeSignature(4, 4), Subdivision.QuarterNotes);
        var buffer = new byte[48_000];

        provider.Read(buffer, 0, buffer.Length);
        provider.SetTimeSignature(new TimeSignature(3, 4));
        provider.Read(buffer, 0, buffer.Length);

        Assert.AreEqual(new PlaybackBeat(0, 4, true), provider.GetPlayedBeat(0));
        Assert.AreEqual(new PlaybackBeat(0, 4, true), provider.GetPlayedBeat(23_999));
        Assert.AreEqual(new PlaybackBeat(0, 3, true), provider.GetPlayedBeat(24_000));
    }

    [TestMethod]
    public void ProviderTracksBeatFramesAcrossDifferentBufferSizes()
    {
        var provider = new ClickWaveProvider(new Tempo(120), new TimeSignature(2, 4), Subdivision.EighthNotes);
        provider.Read(new byte[20_000], 0, 20_000);
        provider.Read(new byte[30_000], 0, 30_000);

        Assert.AreEqual(new PlaybackBeat(0, 2, true), provider.GetPlayedBeat(23_999));
        Assert.AreEqual(new PlaybackBeat(1, 2, false), provider.GetPlayedBeat(24_000));
    }
}
