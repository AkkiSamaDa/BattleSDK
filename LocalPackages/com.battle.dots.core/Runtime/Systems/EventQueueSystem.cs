using Unity.Collections;
using Unity.Entities;

namespace Battle.Core
{
    // Managed system that owns the NativeQueue<BattleEventData> lifetime.
    // The queue is also exposed via EventQueueSingleton on the singleton entity
    // so ISystem (unmanaged) systems can access it through SystemAPI.
    [DisableAutoCreation]
    public partial class EventQueueSystem : SystemBase
    {
        public NativeQueue<BattleEventData> Queue;

        protected override void OnCreate()
        {
            Queue = new NativeQueue<BattleEventData>(Allocator.Persistent);
        }

        protected override void OnDestroy()
        {
            if (Queue.IsCreated) Queue.Dispose();
        }

        protected override void OnUpdate() { }
    }
}
