using System.Collections.Generic;
using Unity.Entities;

namespace Battle.Core
{
    // Thread-safety constraint: all methods must be called from the main thread
    // at structural-change safe points (after ECB.Playback, not inside Jobs).
    //
    // Population: Register() must be called by a spawn system whenever an entity
    // is created (planned for v2). Until a spawn system is wired up, the registry
    // remains empty and TryGetEntity will always return false.
    internal sealed class EntityRegistry : IEntityMapper
    {
        private readonly Dictionary<int, Entity> _map = new Dictionary<int, Entity>();

        public void Register(int entityId, Entity entity)
        {
            if (_map.ContainsKey(entityId))
                UnityEngine.Debug.LogWarning($"[EntityRegistry] EntityId {entityId} already registered; overwriting.");
            _map[entityId] = entity;
        }

        public void Unregister(int entityId) => _map.Remove(entityId);

        public bool TryGetEntity(int entityId, out Entity entity) =>
            _map.TryGetValue(entityId, out entity);
    }
}
