using RiffTight.Core.Domain;

namespace RiffTight.Tests;

[TestClass]
public sealed class MetronomeDomainTests
{
    [TestMethod]
    public void TempoAcceptsSupportedMinimumAndMaximum()
    {
        Assert.AreEqual(40, new Tempo(40).BeatsPerMinute);
        Assert.AreEqual(300, new Tempo(300).BeatsPerMinute);
    }

    [TestMethod]
    public void TempoRejectsValuesOutsideSupportedRange()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Tempo(39));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Tempo(301));
    }

    [TestMethod]
    public void SupportedTimeSignaturesMatchSpecification()
    {
        TimeSignature[] expected =
        [
            new(2, 4), new(3, 4), new(4, 4), new(5, 4),
            new(6, 8), new(7, 8), new(9, 8), new(12, 8)
        ];

        CollectionAssert.AreEqual(expected, TimeSignature.Supported.ToArray());
    }

    [TestMethod]
    public void CompoundSignaturesUseDottedQuarterPulses()
    {
        Assert.AreEqual(2, new TimeSignature(6, 8).BeatsPerMeasure);
        Assert.AreEqual(3, new TimeSignature(9, 8).BeatsPerMeasure);
        Assert.AreEqual(4, new TimeSignature(12, 8).BeatsPerMeasure);
        Assert.AreEqual(1.5, new TimeSignature(6, 8).BeatUnitInQuarterNotes);
        Assert.AreEqual(7, new TimeSignature(7, 8).BeatsPerMeasure);
        Assert.AreEqual(0.5, new TimeSignature(7, 8).BeatUnitInQuarterNotes);
    }

    [TestMethod]
    public void TimeSignatureRejectsUnsupportedValues()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new TimeSignature(4, 8));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new TimeSignature(3, 16));
    }

    [TestMethod]
    public void BeatSchedulerMarksTheFirstBeatOfEachMeasure()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(4, 4),
            Subdivision.QuarterNotes);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(192_000);

        CollectionAssert.AreEqual(new[] { 0, 24_000, 48_000, 72_000, 96_000, 120_000, 144_000, 168_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new[] { true, false, false, false, true, false, false, false }, events.Select(e => e.IsAccented).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0, 1, 2, 3 }, events.Select(e => e.BeatInMeasure).ToArray());
    }

    [TestMethod]
    public void CompoundMeterUsesDottedQuarterBeatsAndThreeEighthNotesPerBeat()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(6, 8),
            Subdivision.EighthNotes);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(48_000);

        CollectionAssert.AreEqual(new[] { 0, 8_000, 16_000, 24_000, 32_000, 40_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new[] { 0, -1, -1, 1, -1, -1 }, events.Select(e => e.BeatInMeasure).ToArray());
        CollectionAssert.AreEqual(new[] { true, false, false, false, false, false }, events.Select(e => e.IsAccented).ToArray());
        CollectionAssert.AreEqual(new[] { true, false, false, true, false, false }, events.Select(e => e.IsBeat).ToArray());
    }

    [TestMethod]
    public void BeatSchedulerMaintainsExactAverageIntervalOverOneMinute()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(137),
            new TimeSignature(4, 4),
            Subdivision.QuarterNotes);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(2_880_000);
        IReadOnlyList<BeatEvent> nextEvent = scheduler.ReadEvents(1);

        Assert.AreEqual(137, events.Count);
        Assert.AreEqual(0, nextEvent.Single().FrameOffset);
        Assert.AreEqual(1, nextEvent.Single().BeatInMeasure);
    }

    [TestMethod]
    public void TempoChangeTakesEffectAtTheNextBeatBoundary()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(4, 4),
            Subdivision.QuarterNotes);

        scheduler.ReadEvents(24_000);
        scheduler.SetTempo(new Tempo(60));

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(48_001);

        CollectionAssert.AreEqual(new[] { 0, 48_000 }, events.Select(e => e.FrameOffset).ToArray());
    }

    [TestMethod]
    public void SubdivisionsCreateExpectedEventsPerBeat()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(2, 4),
            Subdivision.SixteenthNotes);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(24_000);

        CollectionAssert.AreEqual(new[] { 0, 6_000, 12_000, 18_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new long[] { 0, 1, 2, 3 }, events.Select(e => e.SubdivisionIndex).ToArray());
    }

    [TestMethod]
    public void EighthNoteTripletsHaveThreeEventsPerQuarterNoteBeat()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(4, 4),
            Subdivision.EighthNoteTriplets);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(24_000);

        CollectionAssert.AreEqual(new[] { 0, 8_000, 16_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new[] { true, false, false }, events.Select(e => e.IsBeat).ToArray());
    }

    [TestMethod]
    public void QuarterNoteSubdivisionInSevenEightOccursEveryTwoEighthNoteBeats()
    {
        var scheduler = new BeatScheduler(
            48_000,
            new Tempo(120),
            new TimeSignature(7, 8),
            Subdivision.QuarterNotes);

        IReadOnlyList<BeatEvent> events = scheduler.ReadEvents(168_000);

        CollectionAssert.AreEqual(new[] { 0, 24_000, 48_000, 72_000, 96_000, 120_000, 144_000 }, events.Select(e => e.FrameOffset).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, events.Select(e => e.BeatInMeasure).ToArray());
        CollectionAssert.AreEqual(new long[] { 0, -1, 1, -1, 2, -1, 3 }, events.Select(e => e.SubdivisionIndex).ToArray());
    }
}
