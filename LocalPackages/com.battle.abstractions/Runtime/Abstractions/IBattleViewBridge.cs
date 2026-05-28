using System.Collections.Generic;

namespace Battle.Core
{
    public interface IBattleViewBridge
    {
        void OnBattleEvents(IReadOnlyList<BattleEvent> events);
        void OnTick(IBattleQuery query);
    }
}
