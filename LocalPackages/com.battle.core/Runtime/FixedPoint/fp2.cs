using System.Runtime.InteropServices;

namespace Battle.Core
{
    [StructLayout(LayoutKind.Sequential)]
    public struct fp2
    {
        public fp x, y;

        public fp2(fp x, fp y) { this.x = x; this.y = y; }
        public fp2(int x, int y) { this.x = x; this.y = y; }

        public static fp2 Zero  => new fp2(fp.Zero, fp.Zero);
        public static fp2 One   => new fp2(fp.One,  fp.One);
        public static fp2 UnitX => new fp2(fp.One,  fp.Zero);
        public static fp2 UnitY => new fp2(fp.Zero, fp.One);

        public static fp2 operator +(fp2 a, fp2 b) => new fp2(a.x + b.x, a.y + b.y);
        public static fp2 operator -(fp2 a, fp2 b) => new fp2(a.x - b.x, a.y - b.y);
        public static fp2 operator -(fp2 a)        => new fp2(-a.x, -a.y);
        public static fp2 operator *(fp2 a, fp s)  => new fp2(a.x * s, a.y * s);
        public static fp2 operator *(fp s, fp2 a)  => new fp2(a.x * s, a.y * s);
        public static fp2 operator /(fp2 a, fp s)  => new fp2(a.x / s, a.y / s);

        public static bool operator ==(fp2 a, fp2 b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(fp2 a, fp2 b) => !(a == b);

        public override bool Equals(object obj) => obj is fp2 v && this == v;
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 16);
        public override string ToString() => $"({x}, {y})";

        public static fp Dot(fp2 a, fp2 b) => a.x * b.x + a.y * b.y;

        public fp SqrMagnitude => Dot(this, this);

        public fp Magnitude => fpmath.Sqrt(SqrMagnitude);

        public fp2 Normalized
        {
            get
            {
                fp mag = Magnitude;
                return mag == fp.Zero ? Zero : this / mag;
            }
        }

        public static fp2 Normalize(fp2 v) => v.Normalized;

        public static fp2 Lerp(fp2 a, fp2 b, fp t)
            => new fp2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);

        public static fp2 LerpUnclamped(fp2 a, fp2 b, fp t) => Lerp(a, b, t);
    }
}
