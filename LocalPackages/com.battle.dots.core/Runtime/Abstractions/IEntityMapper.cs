using Unity.Entities;

namespace Battle.Dots
{
    public interface IEntityMapper
    {
        void Register(int entityId, Entity entity);
        void Unregister(int entityId);
        bool TryGetEntity(int entityId, out Entity entity);
    }
}
