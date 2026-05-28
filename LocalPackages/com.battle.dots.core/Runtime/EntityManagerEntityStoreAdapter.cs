using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;

namespace Battle.Dots.Core
{
    /// <summary>
    /// Adapts Unity DOTS EntityManager to the IEntityStore interface.
    /// Entity lifecycle is backed by real DOTS entities with EntityIdentityComponent.
    /// Component storage uses an in-memory Dictionary (shadow store) since IEntityStore
    /// requires class-constrained types incompatible with DOTS struct IComponentData.
    /// Call RefreshEntityMap() after structural changes to keep the ID mapping current.
    /// </summary>
    public sealed class EntityManagerEntityStoreAdapter : IEntityStore
    {
        private readonly EntityManager _em;
        private readonly Dictionary<int, Entity> _idToEntity = new Dictionary<int, Entity>();
        private readonly Dictionary<Type, Dictionary<int, object>> _components = new Dictionary<Type, Dictionary<int, object>>();
        private readonly HashSet<int> _entities = new HashSet<int>();
        private int _nextId = 1;

        public EntityManagerEntityStoreAdapter(EntityManager em)
        {
            _em = em;
            RefreshEntityMap();
        }

        public void RefreshEntityMap()
        {
            _idToEntity.Clear();
            _entities.Clear();

            var query = _em.CreateEntityQuery(ComponentType.ReadOnly<EntityIdentityComponent>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var e in entities)
            {
                int id = _em.GetComponentData<EntityIdentityComponent>(e).EntityId;
                _idToEntity[id] = e;
                _entities.Add(id);
                if (id >= _nextId) _nextId = id + 1;
            }
            query.Dispose();
        }

        public EntityManager EntityManager => _em;

        public bool TryGetDotsEntity(int entityId, out Entity entity) =>
            _idToEntity.TryGetValue(entityId, out entity);

        // ── IEntityStore ────────────────────────────────────────────────────────

        public int CreateEntity()
        {
            int id = _nextId++;
            var entity = _em.CreateEntity();
            _em.AddComponentData(entity, new EntityIdentityComponent { EntityId = id });
            _idToEntity[id] = entity;
            _entities.Add(id);
            return id;
        }

        public void DestroyEntity(int entityId)
        {
            if (_idToEntity.TryGetValue(entityId, out var entity))
            {
                if (_em.Exists(entity))
                    _em.DestroyEntity(entity);
                _idToEntity.Remove(entityId);
            }
            _entities.Remove(entityId);
            foreach (var dict in _components.Values)
                dict.Remove(entityId);
        }

        public bool EntityExists(int entityId) => _entities.Contains(entityId);

        public void AddComponent<T>(int entityId, T component) where T : class, new()
        {
            if (!_entities.Contains(entityId))
                throw new InvalidOperationException($"Entity {entityId} does not exist.");
            var type = typeof(T);
            if (!_components.TryGetValue(type, out var dict))
            {
                dict = new Dictionary<int, object>();
                _components[type] = dict;
            }
            if (dict.ContainsKey(entityId))
                throw new InvalidOperationException($"Entity {entityId} already has component {type.Name}.");
            dict[entityId] = component;
        }

        public void RemoveComponent<T>(int entityId) where T : class, new()
        {
            if (_components.TryGetValue(typeof(T), out var dict))
                dict.Remove(entityId);
        }

        public bool HasComponent<T>(int entityId) where T : class, new()
        {
            return _components.TryGetValue(typeof(T), out var dict) && dict.ContainsKey(entityId);
        }

        public T GetComponent<T>(int entityId) where T : class, new()
        {
            if (_components.TryGetValue(typeof(T), out var dict) && dict.TryGetValue(entityId, out var obj))
                return (T)obj;
            throw new InvalidOperationException($"Entity {entityId} does not have component {typeof(T).Name}.");
        }

        public void SetComponent<T>(int entityId, T component) where T : class, new()
        {
            var type = typeof(T);
            if (!_components.TryGetValue(type, out var dict) || !dict.ContainsKey(entityId))
                throw new InvalidOperationException($"Entity {entityId} does not have component {type.Name}.");
            dict[entityId] = component;
        }

        public IReadOnlyList<int> Query<T>() where T : class, new()
        {
            if (!_components.TryGetValue(typeof(T), out var dict))
                return Array.Empty<int>();
            return new List<int>(dict.Keys);
        }

        public IReadOnlyList<int> GetAllEntityIds()
        {
            return new List<int>(_entities);
        }
    }
}
