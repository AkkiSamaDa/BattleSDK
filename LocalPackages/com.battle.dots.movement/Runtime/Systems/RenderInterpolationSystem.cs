using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Battle.Core;

namespace Battle.ECS.Movement
{
    // Runs every render frame inside RenderInterpolationGroup (added by MovementModule.OnInstall).
    // Reads RenderTimeData.Alpha (written by LocalSyncModule) to lerp between
    // PrevPosition and Position, then writes the result into RenderTransformComponent.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(RenderInterpolationGroup))]
    public partial struct RenderInterpolationSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RenderTimeData>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float alpha = SystemAPI.GetSingleton<RenderTimeData>().Alpha;
            // Full interpolation: entities with rotation and predicted render offset.
            state.Dependency = new InterpJob { Alpha = alpha }.ScheduleParallel(state.Dependency);
            // Position-only interpolation: entities without rotation/offset (e.g. projectiles).
            state.Dependency = new InterpJobPositionOnly { Alpha = alpha }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct InterpJob : IJobEntity
        {
            public float Alpha;

            public void Execute(
                ref RenderTransformComponent render,
                in  TransformComponent       t,
                in  RotationComponent        rot,
                in  PredictedOffsetComponent offset)
            {
                float3 prev = Fp3ToFloat3(t.PrevPosition);
                float3 curr = Fp3ToFloat3(t.Position);
                render.Position = math.lerp(prev, curr, Alpha) + offset.Value;
                render.Rotation = FpQuatToQuat(rot.Value);
            }

            // Inline conversion — avoids cross-assembly explicit-operator resolution in Burst.
            // fp Q31.32: value = RawValue / 2^32
            internal static float3 Fp3ToFloat3(fp3 v)
            {
                const float inv = 1f / 4294967296f; // 1 / 2^32
                return new float3(v.x.RawValue * inv, v.y.RawValue * inv, v.z.RawValue * inv);
            }

            internal static quaternion FpQuatToQuat(fpquat q)
            {
                const float inv = 1f / 4294967296f;
                return new quaternion(q.x.RawValue * inv, q.y.RawValue * inv,
                                      q.z.RawValue * inv, q.w.RawValue * inv);
            }
        }

        // Handles entities that have TransformComponent + RenderTransformComponent but no
        // RotationComponent or PredictedOffsetComponent (e.g. simple projectiles, debris).
        [BurstCompile]
        [WithNone(typeof(RotationComponent), typeof(PredictedOffsetComponent))]
        private partial struct InterpJobPositionOnly : IJobEntity
        {
            public float Alpha;

            public void Execute(ref RenderTransformComponent render, in TransformComponent t)
            {
                float3 prev = InterpJob.Fp3ToFloat3(t.PrevPosition);
                float3 curr = InterpJob.Fp3ToFloat3(t.Position);
                render.Position = math.lerp(prev, curr, Alpha);
            }
        }
    }
}
