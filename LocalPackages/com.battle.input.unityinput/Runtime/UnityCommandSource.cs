using System.Collections.Generic;
using Battle.Core;

namespace Battle.Input.UnityInput
{
    // Single-threaded command queue: written by UnityInputModule on the main thread,
    // read by LocalSyncModule on the same thread — no locking required.
    public sealed class UnityCommandSource : ICommandSource
    {
        private readonly List<BattleCommand> _pending = new List<BattleCommand>();

        public void Enqueue(BattleCommand cmd) => _pending.Add(cmd);

        public void Dequeue(List<BattleCommand> output)
        {
            output.AddRange(_pending);
            _pending.Clear();
        }
    }
}
