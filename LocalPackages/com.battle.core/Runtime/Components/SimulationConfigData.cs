using Unity.Entities;

namespace Battle.Core
{
    // Singleton component. Created by BattleWorldImpl.Initialize().
    // Updated each Step() so simulation systems can read CurrentTick without
    // needing a reference to BattleWorldImpl.
    public struct SimulationConfigData : IComponentData
    {
        public fp  TickInterval;  // seconds per tick = 1 / TickRate
        public int TickRate;
        public int CurrentTick;   // set by BattleWorldImpl.Step() before BattleWorldGroup.Update()
    }
}
