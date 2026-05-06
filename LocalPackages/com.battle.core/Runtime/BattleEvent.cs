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

    // Blittable event struct used inside simulation (NativeQueue, Snapshot).
    // All fields are value types; no managed references.
    [StructLayout(LayoutKind.Sequential)]
    public struct BattleEventData
    {
        public BattleEventType Type;
        public int             SourceId;
        public int             TargetId;
        public int             Tick;
        public uint            Flags;
        public long            Data0;   // e.g. damage amount raw bits
        public long            Data1;   // e.g. skill id / buff id
        public long            Data2;   // reserved
        public byte            ChainDepth;  // loop prevention: max 8
    }

    // Rich event for main-thread consumption; may contain managed data (string labels).
    // Constructed from BattleEventData by IBattleEventBus.DispatchAll.
    public struct BattleEvent
    {
        public BattleEventData Raw;

        // Human-readable label for debugging; may be null in release builds.
        public string DebugLabel;

        // Convenience accessors derived from Raw.
        public BattleEventType Type     => Raw.Type;
        public int             SourceId => Raw.SourceId;
        public int             TargetId => Raw.TargetId;
        public int             Tick     => Raw.Tick;

        public static BattleEvent FromRaw(BattleEventData data) =>
            new BattleEvent { Raw = data };
    }
}
