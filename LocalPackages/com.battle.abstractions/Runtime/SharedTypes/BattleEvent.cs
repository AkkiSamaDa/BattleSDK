using System.Runtime.InteropServices;

namespace Battle.Core
{
    public enum BattleEventType : int
    {
        None            = 0,
        EntitySpawned   = 1,
        EntityDied      = 2,
        DamageApplied   = 3,
        HealApplied     = 4,
        SkillStarted    = 5,
        SkillEnded      = 6,
        BuffAdded       = 7,
        BuffRemoved     = 8,
        HitConfirmed    = 9,
        BattleEnd       = 100,
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BattleEventData
    {
        public BattleEventType Type;
        public int             SourceId;
        public int             TargetId;
        public int             Tick;
        public uint            Flags;
        public long            Data0;
        public long            Data1;
        public long            Data2;
        public byte            ChainDepth;
    }

    public struct BattleEvent
    {
        public BattleEventData Raw;
        public string DebugLabel;

        public BattleEventType Type     => Raw.Type;
        public int             SourceId => Raw.SourceId;
        public int             TargetId => Raw.TargetId;
        public int             Tick     => Raw.Tick;

        public static BattleEvent FromRaw(BattleEventData data) =>
            new BattleEvent { Raw = data };
    }
}
