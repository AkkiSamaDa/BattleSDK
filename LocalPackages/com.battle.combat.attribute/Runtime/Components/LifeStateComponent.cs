using Unity.Entities;

namespace Battle.Combat.Attribute
{
    public enum LifeState : byte
    {
        Alive      = 0,
        Dead       = 1,
        Respawning = 2,
    }

    public struct LifeStateComponent : IComponentData
    {
        public LifeState Value;
    }
}
