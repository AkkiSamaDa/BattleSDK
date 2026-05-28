using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.ECS.Movement
{
    // Translates BattleCommand.Move into VelocityComponent each tick.
    // Defaults to zero velocity when no Move command is present for an entity,
    // so releasing WASD cleanly stops the entity.
    // Runs before MoveSystem so the velocity is current when positions advance.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(MovementGroup))]
    public partial struct MoveCommandSystem : ISystem
    {
        private static readonly fp MoveSpeed = (fp)5;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SimulationConfigData>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var cmdBuf = SystemAPI.GetSingletonBuffer<BattleCommandElement>(isReadOnly: true);

            // TODO: O(entities × commands). Replace inner scan with an EntityId→Entity map
            //       once IEntityMapper is wired into systems via dependency injection.
            foreach (var (velRW, idRO) in
                SystemAPI.Query<RefRW<VelocityComponent>, RefRO<EntityIdentityComponent>>())
            {
                velRW.ValueRW.Value = fp3.Zero;

                for (int i = 0; i < cmdBuf.Length; i++)
                {
                    var cmd = cmdBuf[i].Value;
                    if (cmd.EntityId != idRO.ValueRO.EntityId) continue;
                    if (cmd.Type != BattleCommandType.Move) continue;

                    fp2 dir = cmd.Direction;
                    velRW.ValueRW.Value = new fp3(dir.x, fp.Zero, dir.y) * MoveSpeed;
                    break;
                }
            }
        }
    }
}
