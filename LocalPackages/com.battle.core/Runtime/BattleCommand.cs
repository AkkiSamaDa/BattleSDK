using System.Runtime.InteropServices;

namespace Battle.Core
{
    public enum BattleCommandType : byte
    {
        None        = 0,
        Move        = 1,
        SkillCast   = 2,
        Jump        = 3,
        Stop        = 4,
        Surrender   = 5,
    }

    // Blittable command struct. 32-byte payload holds move direction, target, skill ID, etc.
    [StructLayout(LayoutKind.Sequential)]
    public struct BattleCommand
    {
        public int              EntityId;
        public int              Tick;
        public BattleCommandType Type;
        public byte             _pad0, _pad1, _pad2;  // alignment padding

        // Generic payload — interpreted by the receiving system based on Type.
        public fp2 Direction;   // Move: normalized movement vector
        public fp3 TargetPos;   // Move / SkillCast: world-space target
        public int SkillId;     // SkillCast: skill to cast
        public int ExtraInt;    // reserved
    }
}
