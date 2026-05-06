using Unity.Entities;
using Unity.Mathematics;

namespace Battle.ECS.Movement
{
    // Float-precision position/rotation for the presentation layer.
    // Written each render frame by RenderInterpolationSystem.
    // ViewBridge reads this; simulation never reads it.
    public struct RenderTransformComponent : IComponentData
    {
        public float3    Position;
        public quaternion Rotation;
    }
}
