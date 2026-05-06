using System;
using System.Collections.Generic;

namespace Battle.Core
{
    // The deterministic simulation world. Drives ECS ticks and owns snapshot I/O.
    public interface IBattleWorld
    {
        // Advance the simulation by exactly one tick.
        void Step(int tick);

        // Inject the frame's commands before the next Step.
        void ApplyFrameInputs(int tick, IReadOnlyList<BattleCommand> commands);

        // Replace current world state with the given snapshot.
        void ImportSnapshot(BattleSnapshot snapshot);

        // Collect and return events produced since the last DrainEvents call.
        // Clears the internal event queue.
        IReadOnlyList<BattleEventData> DrainEvents();

        // Produce a snapshot of the current world state.
        BattleSnapshot ExportSnapshot();

        // Register a system into the default simulation group (CombatGroup).
        void AddSimulationSystem(Type systemType);

        // Register a system into a specific simulation sub-group (MovementGroup, CombatGroup, etc.).
        void AddSimulationSystem(Type systemType, Type targetGroup);

        // Register a SystemBase subclass into RenderInterpolationGroup.
        void AddRenderSystem(Type systemType);

        // Set the sub-tick interpolation alpha and drive one render-interpolation pass.
        void UpdateRenderInterpolation(float alpha);

        // Exposed for sandbox and tests. Do not use in production game logic.
        Unity.Entities.EntityManager GetEntityManager();
    }
}
