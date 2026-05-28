using System.Collections.Generic;
using Battle.Core;
using Battle.Dots;

namespace Battle.Combat.Buff
{
    // Registers buff systems into BattleWorldGroup after damage systems:
    //   BuffApplySystem → BuffTickSystem → BuffTriggerSystem
    public sealed class BuffModule : IBattleModule
    {
        public string ModuleId => "combat.buff";
        public IReadOnlyList<string> Dependencies { get; } = new[] { "combat.attribute" };

        public void OnInstall(BattleKernel kernel)
        {
            var world = kernel.Resolve<IDotsBattleWorld>();
            world.AddSimulationSystem(typeof(BuffApplySystem), typeof(CombatBuffGroup));
            world.AddSimulationSystem(typeof(BuffTickSystem), typeof(CombatBuffGroup));
            world.AddSimulationSystem(typeof(BuffTriggerSystem), typeof(CombatBuffGroup));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<IDotsSnapshotContributor>(new BuffSnapshotContributor());
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
