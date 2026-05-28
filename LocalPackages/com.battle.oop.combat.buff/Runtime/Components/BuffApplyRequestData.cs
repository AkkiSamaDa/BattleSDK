using Battle.Core;

namespace Battle.Oop.Combat.Buff
{
    public sealed class BuffApplyRequestData
    {
        public int BuffId;
        public int SourceEntityId;
        public byte Stacks = 1;
        public fp DurationSecs;
    }
}
