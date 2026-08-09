using System;

namespace UltraStarPermutator
{
    /// <summary>
    /// Converts UltraStar beat positions between different #GAP/#BPM coordinate systems while
    /// preserving absolute audio time.
    ///
    /// #GAP is a millisecond time offset. Note and line-break positions are integer UltraStar
    /// beat units. At a given BPM, one UltraStar beat is 15000 / BPM milliseconds. These two
    /// quantities must never be mixed directly (e.g. by adding a millisecond difference to a
    /// beat position) - that is the root cause this class exists to avoid.
    /// </summary>
    internal static class UltraStarTimingConverter
    {
        private const double MillisecondsPerBeatAtBpm1 = 15000.0;

        internal static double MillisecondsPerBeat(double bpm)
        {
            if (bpm <= 0 || double.IsNaN(bpm) || double.IsInfinity(bpm))
            {
                throw new ArgumentOutOfRangeException(nameof(bpm), bpm, "BPM must be a positive, finite number.");
            }

            return MillisecondsPerBeatAtBpm1 / bpm;
        }

        internal static double BeatToAbsoluteMilliseconds(int beat, double gapMilliseconds, double bpm)
        {
            return gapMilliseconds + (beat * MillisecondsPerBeat(bpm));
        }

        /// <summary>
        /// Converts a beat position expressed on the source #GAP/#BPM grid into the equivalent
        /// beat position on the target #GAP/#BPM grid, preserving absolute audio time. Uses
        /// symmetric nearest-integer rounding (round half away from zero).
        /// </summary>
        internal static int ConvertBeatPosition(
            int sourceBeat,
            double sourceGapMilliseconds,
            double sourceBpm,
            double targetGapMilliseconds,
            double targetBpm)
        {
            double absoluteTimeMilliseconds = BeatToAbsoluteMilliseconds(sourceBeat, sourceGapMilliseconds, sourceBpm);
            double targetBeat = (absoluteTimeMilliseconds - targetGapMilliseconds) / MillisecondsPerBeat(targetBpm);
            return (int)Math.Round(targetBeat, MidpointRounding.AwayFromZero);
        }
    }
}
