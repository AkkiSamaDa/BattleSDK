using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Combat.Buff
{
    public struct BuffSlot
    {
        public int BuffId;
        public byte StackCount;
        public fp RemainingTime;
    }

    public sealed class BuffSlotsData
    {
        public List<BuffSlot> Slots = new List<BuffSlot>();
    }
}
