using Unity.Entities;

namespace Battle.Core
{
    // Core identity stamped onto every battle entity at spawn time.
    // Read-only after creation; never modified during simulation.
    public struct EntityIdentityComponent : IComponentData
    {
        public int EntityId;
        public int CampId;
    }
}
