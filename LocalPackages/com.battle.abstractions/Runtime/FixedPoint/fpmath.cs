namespace Battle.Core
{
    public static class fpmath
    {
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

        public static fp Sqrt(fp v)
        {
            if (v.RawValue <= 0) return fp.Zero;
            double init = System.Math.Sqrt((double)v);
            fp x = (fp)init;
            fp two = fp.Two;
            for (int i = 0; i < 4; i++)
                x = (x + v / x) / two;
            return x;
        }

        public static fp Rcp(fp v)
        {
            if (v.RawValue == 0) return fp.MaxValue;
            long result = (long)((double)fp.ONE * fp.ONE / v.RawValue);
            return new fp(result);
        }

        public static fp Sin(fp v)  => (fp)System.Math.Sin((double)v);
        public static fp Cos(fp v)  => (fp)System.Math.Cos((double)v);
        public static fp Tan(fp v)  => (fp)System.Math.Tan((double)v);
        public static fp Asin(fp v) => (fp)System.Math.Asin((double)v);
        public static fp Acos(fp v) => (fp)System.Math.Acos((double)v);
        public static fp Atan2(fp y, fp x) => (fp)System.Math.Atan2((double)y, (double)x);

        public static fp Deg2Rad(fp deg) => deg * fp.Deg2Rad;
        public static fp Rad2Deg(fp rad) => rad * fp.Rad2Deg;

        public static fp NormalizeAngle(fp radians)
        {
            radians = radians % fp.TwoPi;
            if (radians > fp.Pi)  radians -= fp.TwoPi;
            if (radians < -fp.Pi) radians += fp.TwoPi;
            return radians;
        }

        public static fp Dot(fp2 a, fp2 b)   => fp2.Dot(a, b);
        public static fp Dot(fp3 a, fp3 b)   => fp3.Dot(a, b);
        public static fp3 Cross(fp3 a, fp3 b) => fp3.Cross(a, b);

        public static fp Length(fp2 v) => v.Magnitude;
        public static fp Length(fp3 v) => v.Magnitude;

        public static fp2 Normalize(fp2 v) => v.Normalized;
        public static fp3 Normalize(fp3 v) => v.Normalized;

        public static fp2 Lerp(fp2 a, fp2 b, fp t) => fp2.Lerp(a, b, t);
        public static fp3 Lerp(fp3 a, fp3 b, fp t) => fp3.Lerp(a, b, t);

        public static fpquat Slerp(fpquat a, fpquat b, fp t) => fpquat.Slerp(a, b, t);
        public static fpquat Normalize(fpquat q) => q.Normalized;
    }
}
