using System.Collections.Generic;

namespace Battle.Core
{
    // Per-entity snapshot fields owned by com.battle.core.
    // Other packages add their own fields via ISnapshotContributor.
    public struct EntitySnapshot
    {
        public int    EntityId;
        public int    CampId;
        public long   HPRaw;         // fp.RawValue
        public long   ShieldRaw;     // fp.RawValue
        public byte   LifeState;     // matches LifeStateComponent enum
        public uint   StateTags;     // bitmask
    }

    // Full world snapshot. Assembled by SnapshotBuildSystem at end of each tick.
    public class BattleSnapshot
    {
        public int    Tick;
        public bool   IsDelta;
        public int    BaselineTick;

        // Entity fields from CoreSnapshotContributor.
        public EntitySnapshot[] Entities;

        // Named opaque sections from other ISnapshotContributor implementations.
        // Key: contributor name (e.g. "movement", "skill", "buff").
        public Dictionary<string, byte[]> Sections = new Dictionary<string, byte[]>();
    }
}
