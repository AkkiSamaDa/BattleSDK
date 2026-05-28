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

    [StructLayout(LayoutKind.Sequential)]
    public struct BattleCommand
    {
        public int              EntityId;
        public int              Tick;
        public BattleCommandType Type;
        public byte             _pad0, _pad1, _pad2;

        public fp2 Direction;
        public fp3 TargetPos;
        public int SkillId;
        public int ExtraInt;
    }
}
