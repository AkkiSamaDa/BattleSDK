using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    // IBattleModule that wires attribute/damage/death systems into the BattleWorld.
    // Register via KernelConfigurator: kernel.AddModule(new AttributeModule())
    public sealed class AttributeModule : IBattleModule
    {
        public string ModuleId => "combat.attribute";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public void OnInstall(BattleKernel kernel)
        {
            var world = kernel.Resolve<IBattleWorld>();
            world.AddSimulationSystem(typeof(DamageApplySystem), typeof(CombatDamageGroup));
            world.AddSimulationSystem(typeof(DeathSystem), typeof(CombatDamageGroup));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new AttributeSnapshotContributor());
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
