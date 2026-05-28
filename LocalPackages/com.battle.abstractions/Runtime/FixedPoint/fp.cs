using System;
using System.Runtime.InteropServices;

namespace Battle.Core
{
    [StructLayout(LayoutKind.Sequential)]
    public struct fp : IEquatable<fp>, IComparable<fp>
    {
        public long RawValue;

        internal const long ONE = 1L << 32;

        public static fp Zero     => new fp(0);
        public static fp One      => new fp(ONE);
        public static fp Two      => new fp(2L * ONE);
        public static fp Half     => new fp(ONE >> 1);
        public static fp NegOne   => new fp(-ONE);
        public static fp MaxValue => new fp(long.MaxValue);
        public static fp MinValue => new fp(long.MinValue);
        public static fp Pi       => new fp(13493037705L);
        public static fp PiOver2  => new fp(6746518852L);
        public static fp TwoPi    => new fp(26986075410L);
        public static fp Deg2Rad  => new fp(74961320L);
        public static fp Rad2Deg  => new fp(245866240348L);
        public static fp Epsilon  => new fp(1L);

        public fp(long rawValue) { RawValue = rawValue; }

        public static implicit operator fp(int v)    => new fp((long)v * ONE);
        public static explicit operator fp(float v)  => new fp((long)(v * ONE));
        public static explicit operator fp(double v) => new fp((long)(v * ONE));
        public static explicit operator int(fp v)    => (int)(v.RawValue >> 32);
        public static explicit operator float(fp v)  => (float)v.RawValue / ONE;
        public static explicit operator double(fp v) => (double)v.RawValue / ONE;

        public static fp operator +(fp a, fp b) => new fp(a.RawValue + b.RawValue);
        public static fp operator -(fp a, fp b) => new fp(a.RawValue - b.RawValue);
        public static fp operator -(fp a)       => new fp(-a.RawValue);

        public static fp operator *(fp a, fp b)
        {
            long ra = a.RawValue, rb = b.RawValue;
            bool neg = (ra < 0) != (rb < 0);
            ulong ua = ra < 0 ? (ulong)-ra : (ulong)ra;
            ulong ub = rb < 0 ? (ulong)-rb : (ulong)rb;

            ulong aHi = ua >> 32, aLo = ua & 0xFFFFFFFFL;
            ulong bHi = ub >> 32, bLo = ub & 0xFFFFFFFFL;

            ulong r = (aLo * bLo) >> 32;
            r += aHi * bLo;
            r += aLo * bHi;
            r += aHi * bHi << 32;

            return new fp(neg ? -(long)r : (long)r);
        }

        public static fp operator /(fp a, fp b)
        {
            if (b.RawValue == 0) return a.RawValue >= 0 ? MaxValue : MinValue;
            long result = (long)((double)a.RawValue / b.RawValue * ONE);
            return new fp(result);
        }

        public static fp operator %(fp a, fp b) => new fp(a.RawValue % b.RawValue);

        public static bool operator ==(fp a, fp b) => a.RawValue == b.RawValue;
        public static bool operator !=(fp a, fp b) => a.RawValue != b.RawValue;
        public static bool operator  <(fp a, fp b) => a.RawValue  < b.RawValue;
        public static bool operator  >(fp a, fp b) => a.RawValue  > b.RawValue;
        public static bool operator <=(fp a, fp b) => a.RawValue <= b.RawValue;
        public static bool operator >=(fp a, fp b) => a.RawValue >= b.RawValue;

        public bool Equals(fp other)          => RawValue == other.RawValue;
        public override bool Equals(object o) => o is fp f && Equals(f);
        public override int GetHashCode()     => RawValue.GetHashCode();
        public int CompareTo(fp other)        => RawValue.CompareTo(other.RawValue);
        public override string ToString()     => ((double)this).ToString("F6");
    }
}
