using System.Collections.Generic;

namespace Battle.Core
{
    // Unified entity storage abstraction.
    // Replaces EntityManager in all abstraction-layer interfaces.
    // OOP implementation: Dictionary-based. DOTS implementation: adapter over EntityManager.
    public interface IEntityStore
    {
        int CreateEntity();
        void DestroyEntity(int entityId);
        bool EntityExists(int entityId);

        void AddComponent<T>(int entityId, T component) where T : class, new();
        void RemoveComponent<T>(int entityId) where T : class, new();
        bool HasComponent<T>(int entityId) where T : class, new();
        T GetComponent<T>(int entityId) where T : class, new();
        void SetComponent<T>(int entityId, T component) where T : class, new();

        // Returns a snapshot copy of entity IDs that have component T.
        // Safe to iterate while calling Add/Remove on the store.
        IReadOnlyList<int> Query<T>() where T : class, new();

        // Returns all live entity IDs as a snapshot copy.
        IReadOnlyList<int> GetAllEntityIds();
    }
}
