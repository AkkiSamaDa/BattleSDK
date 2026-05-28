using Unity.Entities;
using Battle.Core;

namespace Battle.ECS.Movement
{
    public struct VelocityComponent : IComponentData
    {
        public fp3 Value;
    }
}
