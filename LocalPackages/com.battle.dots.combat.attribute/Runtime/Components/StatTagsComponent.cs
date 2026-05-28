using System;
using Unity.Entities;

namespace Battle.Combat.Attribute
{
    [Flags]
    public enum StatTag : uint
    {
        None        = 0,
        Invincible  = 1 << 0,
        Stunned     = 1 << 1,
        Silenced    = 1 << 2,
        Rooted      = 1 << 3,
        Airborne    = 1 << 4,
    }

    public struct StatTagsComponent : IComponentData
    {
        public uint Bitmask;

        public bool Has(StatTag tag)  => (Bitmask & (uint)tag) != 0;
        public void Add(StatTag tag)  => Bitmask |=  (uint)tag;
        public void Remove(StatTag tag) => Bitmask &= ~(uint)tag;
    }
}
