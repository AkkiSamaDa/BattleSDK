using Unity.Collections;
using Unity.Entities;

namespace Battle.Core
{
    public struct EventQueueSingleton : IComponentData
    {
        public NativeQueue<BattleEventData> Queue;
    }
}
