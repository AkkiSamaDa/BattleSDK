using Unity.Entities;

namespace Battle.Core
{
    // DynamicBuffer on the singleton entity; written by ApplyFrameInputs, read by skill/input systems.
    public struct BattleCommandElement : IBufferElementData
    {
        public BattleCommand Value;
    }
}
