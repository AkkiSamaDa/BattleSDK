using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace Battle.Core
{
    [StructLayout(LayoutKind.Sequential)]
    public struct fp3
    {
        public fp x, y, z;

        public fp3(fp x, fp y, fp z) { this.x = x; this.y = y; this.z = z; }
        public fp3(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }

        public static fp3 Zero    => new fp3(fp.Zero, fp.Zero, fp.Zero);
        public static fp3 One     => new fp3(fp.One,  fp.One,  fp.One);
        public static fp3 UnitX   => new fp3(fp.One,  fp.Zero, fp.Zero);
        public static fp3 UnitY   => new fp3(fp.Zero, fp.One,  fp.Zero);
        public static fp3 UnitZ   => new fp3(fp.Zero, fp.Zero, fp.One);
        public static fp3 Up      => UnitY;
        public static fp3 Forward => UnitZ;
        public static fp3 Right   => UnitX;

        public static fp3 operator +(fp3 a, fp3 b) => new fp3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static fp3 operator -(fp3 a, fp3 b) => new fp3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static fp3 operator -(fp3 a)        => new fp3(-a.x, -a.y, -a.z);
        public static fp3 operator *(fp3 a, fp s)  => new fp3(a.x * s, a.y * s, a.z * s);
        public static fp3 operator *(fp s, fp3 a)  => new fp3(a.x * s, a.y * s, a.z * s);
        public static fp3 operator /(fp3 a, fp s)  => new fp3(a.x / s, a.y / s, a.z / s);

        public static bool operator ==(fp3 a, fp3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        public static bool operator !=(fp3 a, fp3 b) => !(a == b);

        public override bool Equals(object obj) => obj is fp3 v && this == v;
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 11) ^ (z.GetHashCode() << 22);
        public override string ToString() => $"({x}, {y}, {z})";

        public static fp Dot(fp3 a, fp3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        public static fp3 Cross(fp3 a, fp3 b) => new fp3(
            a.y * b.z - a.z * b.y,
            a.z * b.x - a.x * b.z,
            a.x * b.y - a.y * b.x);

        public fp SqrMagnitude => Dot(this, this);

        public fp Magnitude => fpmath.Sqrt(SqrMagnitude);

        public fp3 Normalized
        {
            get
            {
                fp mag = Magnitude;
                return mag == fp.Zero ? Zero : this / mag;
            }
        }

        public static fp3 Normalize(fp3 v) => v.Normalized;

        public static fp3 Lerp(fp3 a, fp3 b, fp t)
            => new fp3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);

        public static fp3 LerpUnclamped(fp3 a, fp3 b, fp t) => Lerp(a, b, t);

        public fp2 XZ => new fp2(x, z);
        public fp2 XY => new fp2(x, y);

        // Render-path only — do not use in simulation code.
        public float3 ToFloat3() => new float3((float)x, (float)y, (float)z);
        public static explicit operator float3(fp3 v) => v.ToFloat3();
    }
}
