using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Dots;

namespace Battle.ECS.Movement
{
    // IBattleModule that wires movement systems into the BattleWorld.
    // Register via KernelConfigurator: kernel.AddModule(new MovementModule())
    public sealed class MovementModule : IBattleModule
    {
        public string ModuleId => "ecs.movement";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public void OnInstall(BattleKernel kernel)
        {
            var world = kernel.Resolve<IDotsBattleWorld>();
            world.AddSimulationSystem(typeof(MoveCommandSystem), typeof(MovementGroup));
            world.AddSimulationSystem(typeof(MoveSystem), typeof(MovementGroup));
            world.AddRenderSystem(typeof(RenderInterpolationSystem));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<IDotsSnapshotContributor>(new MovementSnapshotContributor());
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
