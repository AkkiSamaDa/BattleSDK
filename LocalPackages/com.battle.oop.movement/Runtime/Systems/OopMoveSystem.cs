using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Movement
{
    public sealed class OopMoveSystem : IOopSystem
    {
        private IEntityStore _store;
        private fp _tickInterval;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _tickInterval = ctx.Config.TickInterval;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<TransformData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                if (!_store.HasComponent<VelocityData>(id)) continue;

                var t = _store.GetComponent<TransformData>(id);
                var v = _store.GetComponent<VelocityData>(id);

                t.PrevPosition = t.Position;
                t.Position = t.Position + v.Value * _tickInterval;
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
