using System;

namespace Salmeun.VFX
{
    public static class VFXRateMath
    {
        // Retain sub-integer increments across samples; do not truncate
        // each frame independently or allow an unchecked numeric cast.
        public static bool TryQuantize(double delta, double remainder, out int whole, out double next)
        {
            whole = 0;
            next = remainder;
            var total = delta + remainder;
            if (double.IsNaN(total) || double.IsInfinity(total) ||
                double.IsNaN(remainder) || double.IsInfinity(remainder) || Math.Abs(remainder) >= 1d)
                return false;
            if (total >= int.MaxValue) { whole = int.MaxValue; next = 0d; return true; }
            if (total <= int.MinValue) { whole = int.MinValue; next = 0d; return true; }
            // Remove only negligible floating-point drift at integer boundaries.
            var nearest = Math.Round(total);
            if (Math.Abs(total - nearest) < 1e-9) total = nearest;
            whole = (int)total;
            next = total - whole;
            return true;
        }
    }
}
