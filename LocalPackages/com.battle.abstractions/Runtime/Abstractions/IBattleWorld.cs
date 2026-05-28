using System;
using System.Collections.Generic;

namespace Battle.Core
{
    // Clean version: no GetEntityManager(), no DOTS types.
    public interface IBattleWorld : IDisposable
    {
        void Step(int tick);
        void ApplyFrameInputs(int tick, IReadOnlyList<BattleCommand> commands);
        void ImportSnapshot(BattleSnapshot snapshot);
        IReadOnlyList<BattleEventData> DrainEvents();
        BattleSnapshot ExportSnapshot();

        // Set the sub-tick interpolation alpha and drive one render-interpolation pass.
        void UpdateRenderInterpolation(float alpha);
    }
}
