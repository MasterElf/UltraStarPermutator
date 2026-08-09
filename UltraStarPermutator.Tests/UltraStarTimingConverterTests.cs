using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Unit-level tests for the #GAP/#BPM beat conversion math used by the duet timing fix
/// (see claude_fix_ultrastar_duet_gap_sync.md). One UltraStar beat at BPM 400 is
/// 15000/400 = 37.5 ms.
/// </summary>
public class UltraStarTimingConverterTests
{
    [Fact]
    public void SameGapAndBpmMeansNoTimingChange()
    {
        Assert.Equal(0, UltraStarTimingConverter.ConvertBeatPosition(0, 4639, 400, 4639, 400));
        Assert.Equal(20, UltraStarTimingConverter.ConvertBeatPosition(20, 4639, 400, 4639, 400));
        Assert.Equal(-20, UltraStarTimingConverter.ConvertBeatPosition(-20, 4639, 400, 4639, 400));
    }

    [Fact]
    public void RealBariRegressionValuesConvertCorrectly()
    {
        // Source: BPM 400, GAP 4874. Target: BPM 400, GAP 4639 (the real regression case).
        Assert.Equal(-20, UltraStarTimingConverter.ConvertBeatPosition(-26, 4874, 400, 4639, 400));
        Assert.Equal(6, UltraStarTimingConverter.ConvertBeatPosition(0, 4874, 400, 4639, 400));
        Assert.Equal(77, UltraStarTimingConverter.ConvertBeatPosition(71, 4874, 400, 4639, 400));
        Assert.Equal(146, UltraStarTimingConverter.ConvertBeatPosition(140, 4874, 400, 4639, 400));

        // None of these must ever reappear: they are the old millisecond-as-beat bug's output.
        Assert.NotEqual(209, UltraStarTimingConverter.ConvertBeatPosition(-26, 4874, 400, 4639, 400));
        Assert.NotEqual(235, UltraStarTimingConverter.ConvertBeatPosition(0, 4874, 400, 4639, 400));
        Assert.NotEqual(306, UltraStarTimingConverter.ConvertBeatPosition(71, 4874, 400, 4639, 400));
        Assert.NotEqual(375, UltraStarTimingConverter.ConvertBeatPosition(140, 4874, 400, 4639, 400));
    }

    [Theory]
    [InlineData(-40)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(71)]
    [InlineData(500)]
    [InlineData(4000)]
    public void AbsoluteTimeIsPreservedWithinHalfATargetBeat(int sourceBeat)
    {
        const double sourceGapMilliseconds = 4874;
        const double sourceBpm = 400;
        const double targetGapMilliseconds = 4639;
        const double targetBpm = 400;

        double originalAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(sourceBeat, sourceGapMilliseconds, sourceBpm);

        int targetBeat = UltraStarTimingConverter.ConvertBeatPosition(
            sourceBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);

        double reconstructedAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(targetBeat, targetGapMilliseconds, targetBpm);

        double halfTargetBeatMilliseconds = UltraStarTimingConverter.MillisecondsPerBeat(targetBpm) / 2.0;

        Assert.True(
            Math.Abs(reconstructedAbsoluteMilliseconds - originalAbsoluteMilliseconds) <= halfTargetBeatMilliseconds + 1e-9,
            $"beat {sourceBeat}: |{reconstructedAbsoluteMilliseconds} - {originalAbsoluteMilliseconds}| exceeds half a target beat ({halfTargetBeatMilliseconds} ms)");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidBpmThrowsInsteadOfDividingByZeroOrCorruptingTiming(double invalidBpm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UltraStarTimingConverter.MillisecondsPerBeat(invalidBpm));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            UltraStarTimingConverter.ConvertBeatPosition(0, 4639, invalidBpm, 4639, 400));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            UltraStarTimingConverter.ConvertBeatPosition(0, 4639, 400, 4639, invalidBpm));
    }

    [Fact]
    public void DifferentBpmPreservesAbsoluteStartAndEndTime()
    {
        // Source note: BPM 400, GAP 4874, start beat 71, duration 68 beats (matches the real
        // Bari file). Target grid: BPM 200 (half speed), GAP 4639.
        const double sourceGapMilliseconds = 4874;
        const double sourceBpm = 400;
        const double targetGapMilliseconds = 4639;
        const double targetBpm = 200;
        const int sourceStartBeat = 71;
        const int sourceDurationBeats = 68;
        int sourceEndBeat = sourceStartBeat + sourceDurationBeats;

        double sourceStartAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(sourceStartBeat, sourceGapMilliseconds, sourceBpm);
        double sourceEndAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(sourceEndBeat, sourceGapMilliseconds, sourceBpm);

        int targetStartBeat = UltraStarTimingConverter.ConvertBeatPosition(
            sourceStartBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);
        int targetEndBeat = UltraStarTimingConverter.ConvertBeatPosition(
            sourceEndBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);

        double targetStartAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(targetStartBeat, targetGapMilliseconds, targetBpm);
        double targetEndAbsoluteMilliseconds =
            UltraStarTimingConverter.BeatToAbsoluteMilliseconds(targetEndBeat, targetGapMilliseconds, targetBpm);

        double halfTargetBeatMilliseconds = UltraStarTimingConverter.MillisecondsPerBeat(targetBpm) / 2.0;

        Assert.True(
            Math.Abs(targetStartAbsoluteMilliseconds - sourceStartAbsoluteMilliseconds) <= halfTargetBeatMilliseconds + 1e-9);
        Assert.True(
            Math.Abs(targetEndAbsoluteMilliseconds - sourceEndAbsoluteMilliseconds) <= halfTargetBeatMilliseconds + 1e-9);

        // The note must not keep its raw source duration once BPM changes: at half the BPM,
        // the same absolute duration spans roughly half as many target beats.
        int targetDurationBeats = targetEndBeat - targetStartBeat;
        Assert.NotEqual(sourceDurationBeats, targetDurationBeats);
    }
}
