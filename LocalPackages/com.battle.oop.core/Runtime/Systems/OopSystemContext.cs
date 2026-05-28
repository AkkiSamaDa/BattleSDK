using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopSystemContext
    {
        public IEntityStore Store { get; internal set; }
        public OopSimulationConfig Config { get; internal set; }
        public IReadOnlyList<BattleCommand> FrameCommands { get; internal set; }
        public List<BattleEventData> EventQueue { get; internal set; }
        public int CurrentTick { get; internal set; }
    }
}
