using System;
using System.Collections.Generic;

namespace Battle.Core
{
    internal sealed class BattleEventBusImpl : IBattleEventBus
    {
        private readonly Dictionary<BattleEventType, List<Action<BattleEvent>>> _handlers
            = new Dictionary<BattleEventType, List<Action<BattleEvent>>>();

        // Reusable buffer to snapshot handler list before dispatch,
        // allowing safe Unsubscribe calls from within a handler callback.
        private readonly List<Action<BattleEvent>> _dispatchBuffer = new List<Action<BattleEvent>>();

        public void Subscribe(BattleEventType type, Action<BattleEvent> handler)
        {
            if (!_handlers.TryGetValue(type, out var list))
            {
                list = new List<Action<BattleEvent>>();
                _handlers[type] = list;
            }
            list.Add(handler);
        }

        public void Unsubscribe(BattleEventType type, Action<BattleEvent> handler)
        {
            if (_handlers.TryGetValue(type, out var list))
                list.Remove(handler);
        }

        public void DispatchAll(IReadOnlyList<BattleEventData> rawEvents)
        {
            for (int i = 0; i < rawEvents.Count; i++)
            {
                var ev = BattleEvent.FromRaw(rawEvents[i]);
                if (!_handlers.TryGetValue(ev.Type, out var list)) continue;

                _dispatchBuffer.Clear();
                _dispatchBuffer.AddRange(list);

                for (int j = 0; j < _dispatchBuffer.Count; j++)
                {
                    try { _dispatchBuffer[j](ev); }
                    catch (Exception e) { UnityEngine.Debug.LogException(e); }
                }
            }
        }
    }
}
