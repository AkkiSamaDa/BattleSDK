namespace Battle.Core
{
    // Static math library for fixed-point types.
    // Scalar ops (Abs, Min, Max, Clamp, Floor, Ceil, Round, Lerp) and vector/angle
    // utilities are fully deterministic across platforms.
    // Sqrt, Rcp, trig (Sin/Cos/Tan/Asin/Acos/Atan2), and operator/ use double
    // intermediates — see per-method warnings for cross-platform determinism caveats.
    public static class fpmath
    {
        // ── Scalar ───────────────────────────────────────────────────────────

        public static fp Abs(fp v) => v.RawValue < 0 ? new fp(-v.RawValue) : v;

        public static fp Sign(fp v)
        {
            if (v.RawValue > 0) return fp.One;
            if (v.RawValue < 0) return fp.NegOne;
            return fp.Zero;
        }

        public static fp Min(fp a, fp b) => a < b ? a : b;
        public static fp Max(fp a, fp b) => a > b ? a : b;

        public static fp Clamp(fp v, fp min, fp max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static fp Clamp01(fp v) => Clamp(v, fp.Zero, fp.One);

        public static fp Floor(fp v) => new fp(v.RawValue & ~0xFFFFFFFFL);

        public static fp Ceil(fp v)
        {
            long frac = v.RawValue & 0xFFFFFFFFL;
            return frac == 0 ? v : Floor(v) + fp.One;
        }

        public static fp Round(fp v)
        {
            long frac = v.RawValue & 0xFFFFFFFFL;
            fp floored = Floor(v);
            return frac >= (fp.ONE >> 1) ? floored + fp.One : floored;
        }

        public static fp Lerp(fp a, fp b, fp t) => a + (b - a) * t;

        // Newton-Raphson Sqrt, ~4 iterations sufficient for Q31.32.
        public static fp Sqrt(fp v)
        {
            if (v.RawValue <= 0) return fp.Zero;
            // Initial guess via float.
            double init = System.Math.Sqrt((double)v);
            fp x = (fp)init;
            fp two = fp.Two;
            // 4 Newton-Raphson iterations.
            for (int i = 0; i < 4; i++)
                x = (x + v / x) / two;
            return x;
        }

        // Rcp (reciprocal): computes 1/v in Q31.32. Uses double intermediate internally
        // (same precision characteristics and platform-determinism limitations as fp.operator/).
        public static fp Rcp(fp v)
        {
            if (v.RawValue == 0) return fp.MaxValue;
            // (1 << 32) / v — computes 1/v in Q31.32.
            long result = (long)((double)fp.ONE * fp.ONE / v.RawValue);
            return new fp(result);
        }

        // ── Trigonometry (via System.Math — NOT cross-platform deterministic) ──
        // WARNING: System.Math is not guaranteed to produce bit-identical results
        // across ARM and x86 platforms. Do NOT call these from the deterministic
        // simulation path (inside BattleWorldGroup jobs). Replace with a fixed-point
        // LUT in v2 for any trig needed inside the sim.
        // These methods are not Burst-compiled; acceptable for non-sim, non-hot paths.

        public static fp Sin(fp v)  => (fp)System.Math.Sin((double)v);
        public static fp Cos(fp v)  => (fp)System.Math.Cos((double)v);
        public static fp Tan(fp v)  => (fp)System.Math.Tan((double)v);
        public static fp Asin(fp v) => (fp)System.Math.Asin((double)v);
        public static fp Acos(fp v) => (fp)System.Math.Acos((double)v);
        public static fp Atan2(fp y, fp x) => (fp)System.Math.Atan2((double)y, (double)x);

        // ── Angle utilities ──────────────────────────────────────────────────

        public static fp Deg2Rad(fp deg) => deg * fp.Deg2Rad;
        public static fp Rad2Deg(fp rad) => rad * fp.Rad2Deg;

        // Normalizes angle to [-π, π].
        public static fp NormalizeAngle(fp radians)
        {
            radians = radians % fp.TwoPi;
            if (radians > fp.Pi)  radians -= fp.TwoPi;
            if (radians < -fp.Pi) radians += fp.TwoPi;
            return radians;
        }

        // ── Vector shortcuts ─────────────────────────────────────────────────

        public static fp Dot(fp2 a, fp2 b)   => fp2.Dot(a, b);
        public static fp Dot(fp3 a, fp3 b)   => fp3.Dot(a, b);
        public static fp3 Cross(fp3 a, fp3 b) => fp3.Cross(a, b);

        public static fp Length(fp2 v) => v.Magnitude;
        public static fp Length(fp3 v) => v.Magnitude;

        public static fp2 Normalize(fp2 v) => v.Normalized;
        public static fp3 Normalize(fp3 v) => v.Normalized;

        public static fp2 Lerp(fp2 a, fp2 b, fp t) => fp2.Lerp(a, b, t);
        public static fp3 Lerp(fp3 a, fp3 b, fp t) => fp3.Lerp(a, b, t);

        // ── Quaternion shortcuts ─────────────────────────────────────────────

        public static fpquat Slerp(fpquat a, fpquat b, fp t) => fpquat.Slerp(a, b, t);
        public static fpquat Normalize(fpquat q) => q.Normalized;
    }
}
