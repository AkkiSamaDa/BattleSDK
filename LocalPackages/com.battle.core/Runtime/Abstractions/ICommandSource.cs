using System.Collections.Generic;

namespace Battle.Core
{
    // Provides commands to the simulation for a given frame.
    // The implementation (e.g. UnityCommandSource) is written by the input layer;
    // ISyncModule calls Dequeue once per tick.
    public interface ICommandSource
    {
        // Appends all queued commands into output (does not clear output first).
        // Commands are consumed and removed from the source queue.
        void Dequeue(List<BattleCommand> output);
    }
}
