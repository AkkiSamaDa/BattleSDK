using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Hitbox
{
    public sealed class OopHitboxLifetimeSystem : IOopSystem
    {
        private IEntityStore _store;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var tagged = _store.Query<HitboxHitResultTag>();
            for (int i = 0; i < tagged.Count; i++)
                _store.RemoveComponent<HitboxHitResultTag>(tagged[i]);

            var hitboxes = _store.Query<HitboxData>();
            for (int i = 0; i < hitboxes.Count; i++)
            {
                int id = hitboxes[i];
                var hb = _store.GetComponent<HitboxData>(id);
                if (hb.ValidTick < ctx.CurrentTick)
                    _store.DestroyEntity(id);
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
