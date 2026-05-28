using System.Collections.Generic;

namespace Battle.Core
{
    public interface ICommandSource
    {
        void Dequeue(List<BattleCommand> output);
    }
}
