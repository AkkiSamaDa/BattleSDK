using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopEntityStore : IEntityStore
    {
        private readonly Dictionary<Type, Dictionary<int, object>> _components = new Dictionary<Type, Dictionary<int, object>>();
        private readonly HashSet<int> _entities = new HashSet<int>();
        private int _nextId = 1;

        public int CreateEntity()
        {
            int id = _nextId++;
            _entities.Add(id);
            return id;
        }

        public void DestroyEntity(int entityId)
        {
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
