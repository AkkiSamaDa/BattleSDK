using System;
using System.Collections.Generic;

namespace Battle.Core
{
    public interface IBattleEventBus
    {
        void Subscribe(BattleEventType type, Action<BattleEvent> handler);
        void Unsubscribe(BattleEventType type, Action<BattleEvent> handler);
        void DispatchAll(IReadOnlyList<BattleEventData> rawEvents);
    }
}
