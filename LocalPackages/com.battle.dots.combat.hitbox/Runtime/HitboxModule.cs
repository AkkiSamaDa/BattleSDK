using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Dots;

namespace Battle.Combat.Hitbox
{
    // Registers hitbox systems into BattleWorldGroup:
    //   HitboxLifetimeSystem → HitDetectSystem
    // HitDetectSystem adds DamageRequestComponent, which DamageApplySystem (AttributeModule)
    // consumes in the same tick — AttributeModule must be installed before HitboxModule.
    public sealed class HitboxModule : IBattleModule
    {
        public string ModuleId => "combat.hitbox";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public void OnInstall(BattleKernel kernel)
        {
            var world = kernel.Resolve<IDotsBattleWorld>();
            world.AddSimulationSystem(typeof(HitboxLifetimeSystem), typeof(CombatHitboxGroup));
            world.AddSimulationSystem(typeof(HitDetectSystem), typeof(CombatHitboxGroup));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx) { }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
