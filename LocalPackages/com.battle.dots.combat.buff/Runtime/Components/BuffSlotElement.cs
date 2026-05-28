using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Buff
{
    // DynamicBuffer<BuffSlotElement> on entities that can hold buffs.
    public struct BuffSlotElement : IBufferElementData
    {
        public int  BuffId;
        public byte StackCount;
        public fp   RemainingTime;
    }
}
