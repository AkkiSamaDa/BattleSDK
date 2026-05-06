using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Presentation.ViewBridge
{
    // Accumulates BattleEvents dispatched each tick via IBattleEventBus subscriptions,
    // then delivers a per-tick batch to registered presentation callbacks.
    // Implements ITickObserver so LocalSyncModule drives the flush after each simulation step.
    public sealed class ViewBridgeImpl : IBattleViewBridge, ITickObserver
    {
        // Raised on the main thread after each tick's events are batched.
        // Presentation code (e.g. SandboxViewBridge) subscribes here.
        public event Action<IReadOnlyList<BattleEvent>> OnEventsReceived;

        private readonly List<BattleEvent> _frameEvents = new List<BattleEvent>();

        // Called by ViewBridgeModule.OnInitialize for every subscribed event type.
        internal void AccumulateEvent(BattleEvent ev) => _frameEvents.Add(ev);

        // ── IBattleViewBridge ─────────────────────────────────────────────────

        public void OnBattleEvents(IReadOnlyList<BattleEvent> events)
        {
            OnEventsReceived?.Invoke(events);
        }

        public void OnTick(IBattleQuery query) { }

        // ── ITickObserver ─────────────────────────────────────────────────────

        public void OnAfterTick(int tick, IBattleQuery query)
        {
            if (_frameEvents.Count > 0)
            {
                OnBattleEvents(_frameEvents);
                _frameEvents.Clear();
            }
            OnTick(query);
        }
    }
}
