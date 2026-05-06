using Unity.Entities;
using Battle.Core;

namespace Battle.ECS.Movement
{
    public struct RotationComponent : IComponentData
    {
        public fpquat Value;
    }
}
