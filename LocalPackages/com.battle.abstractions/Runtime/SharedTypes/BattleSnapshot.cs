using System.Collections.Generic;

namespace Battle.Core
{
    public struct EntitySnapshot
    {
        public int    EntityId;
        public int    CampId;
        public long   HPRaw;
        public long   ShieldRaw;
        public byte   LifeState;
        public uint   StateTags;
    }

    public class BattleSnapshot
    {
        public int    Tick;
        public bool   IsDelta;
        public int    BaselineTick;
        public EntitySnapshot[] Entities;
        public Dictionary<string, byte[]> Sections = new Dictionary<string, byte[]>();
    }
}
