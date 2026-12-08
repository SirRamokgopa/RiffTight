using RiffTight.Core.Domain;

namespace RiffTight.Tests;

[TestClass]
public sealed class LiveRhythmChangeTests
{
    [TestMethod]
    public void TempoChangeKeepsRemainingSubdivisionsUntilNextBeat()
    {
        var scheduler = new BeatScheduler(48_000, new Tempo(120), new TimeSignature(4, 4), Subdivision.SixteenthNotes);
        scheduler.ReadEvents(6_000);
        scheduler.SetTempo(new Tempo(60));

        var events = scheduler.ReadEvents(42_001);

        CollectionAssert.AreEqual(new[] { 0, 6_000, 12_000, 18_000, 30_000, 42_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new[] { false, false, false, true, false, false }, events.Select(e => e.IsBeat).ToArray());
    }

    [TestMethod]
    public void SignatureAndSubdivisionChangesApplyTogetherAtNextBeat()
    {
        var scheduler = new BeatScheduler(48_000, new Tempo(120), new TimeSignature(4, 4), Subdivision.EighthNotes);
        scheduler.ReadEvents(6_000);
        scheduler.SetTimeSignature(new TimeSignature(6, 8));
        scheduler.SetSubdivision(Subdivision.SixteenthNotes);

        var events = scheduler.ReadEvents(30_001);

        CollectionAssert.AreEqual(new[] { 6_000, 18_000, 22_000, 26_000, 30_000 }, events.Select(e => e.FrameOffset).ToArray());
        Assert.AreEqual(0, events[1].BeatInMeasure);
        Assert.IsTrue(events[1].IsAccented);
    }
}
