using System.Collections.Generic;

namespace Battle.Core
{
    // Receives simulation output on the main thread for presentation.
    // IBattleViewBridge implementations must NOT hold references to IBattleQuery beyond the callback.
    public interface IBattleViewBridge
    {
        // Called after each tick's events have been dispatched.
        void OnBattleEvents(IReadOnlyList<BattleEvent> events);

        // Called once per tick, after OnBattleEvents, for polling entity state.
        void OnTick(IBattleQuery query);
    }
}
