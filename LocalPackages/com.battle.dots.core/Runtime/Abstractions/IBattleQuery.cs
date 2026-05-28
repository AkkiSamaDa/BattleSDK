using System.Collections.Generic;
using Unity.Entities;
using Battle.Core;

namespace Battle.Dots
{
    public interface IDotsBattleQuery : IBattleQuery
    {
        bool TryGetEntity(int entityId, out Entity entity);
    }
}
