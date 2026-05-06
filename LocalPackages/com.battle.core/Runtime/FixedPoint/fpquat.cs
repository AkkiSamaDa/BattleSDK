using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace Battle.Core
{
    // Unit quaternion for deterministic 3D rotations. Internal representation: fp x,y,z,w.
    // Convention: right-handed, same as Unity (w,x,y,z ordering in math but stored as x,y,z,w).
    [StructLayout(LayoutKind.Sequential)]
    public struct fpquat
    {
        public fp x, y, z, w;

        public fpquat(fp x, fp y, fp z, fp w) { this.x = x; this.y = y; this.z = z; this.w = w; }

        public static fpquat Identity => new fpquat(fp.Zero, fp.Zero, fp.Zero, fp.One);

        // ── Factory methods (use fpmath trig — NOT cross-platform deterministic) ──
        // WARNING: Euler, AxisAngle, and any method below that calls fpmath.Sin/Cos
        // are not deterministic across ARM/x86. Do NOT call from the deterministic
        // simulation path. For sim use, replace underlying trig with a LUT in v2.

        // Euler angles in degrees (YXZ intrinsic order, matching Unity convention).
        public static fpquat Euler(fp pitch, fp yaw, fp roll)
        {
            fp p = fpmath.Deg2Rad(pitch) / fp.Two;
            fp ya = fpmath.Deg2Rad(yaw)  / fp.Two;
            fp r  = fpmath.Deg2Rad(roll) / fp.Two;

            fp sp = fpmath.Sin(p), cp = fpmath.Cos(p);
            fp sy = fpmath.Sin(ya), cy = fpmath.Cos(ya);
            fp sr = fpmath.Sin(r), cr = fpmath.Cos(r);

            return new fpquat(
                cy * sp * cr + sy * cp * sr,
                sy * cp * cr - cy * sp * sr,
                cy * cp * sr - sy * sp * cr,
                cy * cp * cr + sy * sp * sr);
        }

        public static fpquat Euler(fp3 eulerDegrees) => Euler(eulerDegrees.x, eulerDegrees.y, eulerDegrees.z);

        // Axis must be normalized.
        public static fpquat AxisAngle(fp3 axis, fp angleDeg)
        {
            fp half = fpmath.Deg2Rad(angleDeg) / fp.Two;
            fp s = fpmath.Sin(half);
            return new fpquat(axis.x * s, axis.y * s, axis.z * s, fpmath.Cos(half));
        }

        // Builds rotation that looks along forward with up reference.
        public static fpquat LookRotation(fp3 forward, fp3 up)
        {
            fp3 f = fp3.Normalize(forward);
            fp3 r = fp3.Normalize(fp3.Cross(up, f));
            fp3 u = fp3.Cross(f, r);

            fp m00 = r.x, m01 = r.y, m02 = r.z;
            fp m10 = u.x, m11 = u.y, m12 = u.z;
            fp m20 = f.x, m21 = f.y, m22 = f.z;

            fp trace = m00 + m11 + m22;
            fp qw, qx, qy, qz;

            if (trace > fp.Zero)
            {
                fp s = fpmath.Sqrt(trace + fp.One) * fp.Two;
                fp invS = fp.One / s;
                qw = s / (fp)4;
                qx = (m12 - m21) * invS;
                qy = (m20 - m02) * invS;
                qz = (m01 - m10) * invS;
            }
            else if (m00 > m11 && m00 > m22)
            {
                fp s = fpmath.Sqrt(fp.One + m00 - m11 - m22) * fp.Two;
                fp invS = fp.One / s;
                qw = (m12 - m21) * invS;
                qx = s / (fp)4;
                qy = (m01 + m10) * invS;
                qz = (m20 + m02) * invS;
            }
            else if (m11 > m22)
            {
                fp s = fpmath.Sqrt(fp.One + m11 - m00 - m22) * fp.Two;
                fp invS = fp.One / s;
                qw = (m20 - m02) * invS;
                qx = (m01 + m10) * invS;
                qy = s / (fp)4;
                qz = (m12 + m21) * invS;
            }
            else
            {
                fp s = fpmath.Sqrt(fp.One + m22 - m00 - m11) * fp.Two;
                fp invS = fp.One / s;
                qw = (m01 - m10) * invS;
                qx = (m20 + m02) * invS;
                qy = (m12 + m21) * invS;
                qz = s / (fp)4;
            }

            return new fpquat(qx, qy, qz, qw).Normalized;
        }

        // ── Operations ────────────────────────────────────────────────────────

        // Hamilton product.
        public static fpquat operator *(fpquat a, fpquat b) => new fpquat(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

        // Rotate a vector by this quaternion.
        public static fp3 operator *(fpquat q, fp3 v)
        {
            fp3 qv = new fp3(q.x, q.y, q.z);
            fp3 uv = fp3.Cross(qv, v);
            fp3 uuv = fp3.Cross(qv, uv);
            return v + ((uv * q.w) + uuv) * fp.Two;
        }

        public static bool operator ==(fpquat a, fpquat b) =>
            a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        public static bool operator !=(fpquat a, fpquat b) => !(a == b);

        public override bool Equals(object obj) => obj is fpquat q && this == q;
        public override int GetHashCode() =>
            x.GetHashCode() ^ (y.GetHashCode() << 8) ^ (z.GetHashCode() << 16) ^ (w.GetHashCode() << 24);
        public override string ToString() => $"({x}, {y}, {z}, {w})";

        // ── Normalization ─────────────────────────────────────────────────────

        public fp SqrMagnitude => x * x + y * y + z * z + w * w;

        public fpquat Normalized
        {
            get
            {
                fp mag = fpmath.Sqrt(SqrMagnitude);
                if (mag == fp.Zero) return Identity;
                return new fpquat(x / mag, y / mag, z / mag, w / mag);
            }
        }

        public fpquat Conjugate => new fpquat(-x, -y, -z, w);

        // ── Slerp (uses fpmath.Acos/Sin — NOT cross-platform deterministic) ────

        public static fpquat Slerp(fpquat a, fpquat b, fp t)
        {
            fp dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;

            // Ensure shortest path.
            if (dot < fp.Zero)
            {
                b = new fpquat(-b.x, -b.y, -b.z, -b.w);
                dot = -dot;
            }

            // Clamp to valid range for Acos.
            dot = fpmath.Clamp(dot, fp.NegOne, fp.One);

            fp theta = fpmath.Acos(dot);
            fp sinTheta = fpmath.Sin(theta);

            fp wa, wb;
            if (sinTheta > fp.Epsilon)
            {
                fp invSin = fp.One / sinTheta;
                wa = fpmath.Sin((fp.One - t) * theta) * invSin;
                wb = fpmath.Sin(t * theta) * invSin;
            }
            else
            {
                // Quaternions nearly identical — linear interpolation.
                wa = fp.One - t;
                wb = t;
            }

            return new fpquat(
                wa * a.x + wb * b.x,
                wa * a.y + wb * b.y,
                wa * a.z + wb * b.z,
                wa * a.w + wb * b.w).Normalized;
        }

        // Render-path only — do not use in simulation code.
        public quaternion ToQuaternion() => new quaternion((float)x, (float)y, (float)z, (float)w);
        public static explicit operator quaternion(fpquat q) => q.ToQuaternion();

        // Convert to Euler angles in degrees (YXZ, same order as Unity).
        // WARNING: uses fpmath.Atan2/Asin — NOT cross-platform deterministic.
        public fp3 ToEulerDegrees()
        {
            fp sinrCosp = fp.Two * (w * x + y * z);
            fp cosrCosp = fp.One - fp.Two * (x * x + y * y);
            fp pitch = fpmath.Atan2(sinrCosp, cosrCosp);

            fp sinp = fp.Two * (w * y - z * x);
            fp yaw;
            if (fpmath.Abs(sinp) >= fp.One)
                yaw = fpmath.Sign(sinp) * fp.PiOver2;
            else
                yaw = fpmath.Asin(sinp);

            fp sinyCosp = fp.Two * (w * z + x * y);
            fp cosyCosp = fp.One - fp.Two * (y * y + z * z);
            fp roll = fpmath.Atan2(sinyCosp, cosyCosp);

            return new fp3(
                fpmath.Rad2Deg(pitch),
                fpmath.Rad2Deg(yaw),
                fpmath.Rad2Deg(roll));
        }
    }
}
