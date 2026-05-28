using System.Collections.Generic;
using Unity.Entities;
using Battle.Dots;

namespace Battle.Core
{
    internal sealed class EntityRegistry : Battle.Dots.IEntityMapper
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
