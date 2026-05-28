using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Movement
{
    public sealed class OopMoveCommandSystem : IOopSystem
    {
        private OopMovementConfig _config;
        private IEntityStore _store;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _config = ctx.Config.GetExtension<OopMovementConfig>() ?? new OopMovementConfig();
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<VelocityData>();
            for (int i = 0; i < entities.Count; i++)
            {
                var vel = _store.GetComponent<VelocityData>(entities[i]);
                vel.Value = fp3.Zero;
            }

            var commands = ctx.FrameCommands;
            for (int c = 0; c < commands.Count; c++)
            {
                var cmd = commands[c];
                if (cmd.Type != BattleCommandType.Move) continue;

                var ids = _store.Query<VelocityData>();
                for (int i = 0; i < ids.Count; i++)
                {
                    int id = ids[i];
                    if (!_store.HasComponent<EntityIdentityData>(id)) continue;
                    var identity = _store.GetComponent<EntityIdentityData>(id);
                    if (identity.EntityId != cmd.EntityId) continue;

                    var vel = _store.GetComponent<VelocityData>(id);
                    fp3 dir = new fp3(cmd.Direction.x, fp.Zero, cmd.Direction.y);
                    fp len = fpmath.Length(dir);
                    if (len > fp.Zero)
                        dir = dir / len;
                    vel.Value = dir * _config.MoveSpeed;
                    break;
                }
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
