using System;
using System.Collections.Generic;

namespace Battle.Core
{
    // Decoupled event dispatch. Events are accumulated during simulation and
    // dispatched to subscribers on the main thread by ISyncModule after DrainEvents.
    public interface IBattleEventBus
    {
        // Subscribe to events of type T (must be BattleEventData or subtype readable by handler).
        // Subscription is tied to the subscriber object's lifetime; caller is responsible for Unsubscribe.
        void Subscribe(BattleEventType type, Action<BattleEvent> handler);

        void Unsubscribe(BattleEventType type, Action<BattleEvent> handler);

        // Dispatch all events to registered subscribers. Called by ISyncModule after DrainEvents.
        void DispatchAll(IReadOnlyList<BattleEventData> rawEvents);
    }
}
