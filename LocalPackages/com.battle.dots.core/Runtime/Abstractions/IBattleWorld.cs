using System;
using Unity.Entities;

namespace Battle.Dots
{
    // DOTS-specific world interface. Extends the shared IBattleWorld from abstractions
    // with DOTS-specific methods (system registration, EntityManager access).
    public interface IDotsBattleWorld : Battle.Core.IBattleWorld
    {
        void AddSimulationSystem(Type systemType);
        void AddSimulationSystem(Type systemType, Type targetGroup);
        void AddRenderSystem(Type systemType);
        EntityManager GetEntityManager();
    }
}
