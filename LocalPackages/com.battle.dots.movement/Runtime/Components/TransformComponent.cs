using Unity.Entities;
using Battle.Core;

namespace Battle.ECS.Movement
{
    // Deterministic world-space position. PrevPosition is written at tick start
    // so the render system can interpolate between ticks.
    public struct TransformComponent : IComponentData
    {
        public fp3 Position;
        public fp3 PrevPosition;
    }
}
