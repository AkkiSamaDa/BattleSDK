using Unity.Entities;

namespace Battle.Core
{
    // Maps logical entity IDs (int) to DOTS Entity handles.
    // Must only be called from the main thread at structural-change safe points
    // (after ECB.Playback, never inside a Job).
    public interface IEntityMapper
    {
        void Register(int entityId, Entity entity);

        void Unregister(int entityId);

        bool TryGetEntity(int entityId, out Entity entity);
    }
}
