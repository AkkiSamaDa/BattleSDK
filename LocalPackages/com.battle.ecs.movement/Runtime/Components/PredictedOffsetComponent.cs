using Unity.Entities;
using Unity.Mathematics;

namespace Battle.ECS.Movement
{
    // Client-side prediction offset added on top of interpolated position.
    // Zero in v1; StateSync (v1.5) fills this for local player smoothing.
    public struct PredictedOffsetComponent : IComponentData
    {
        public float3 Value;
    }
}
