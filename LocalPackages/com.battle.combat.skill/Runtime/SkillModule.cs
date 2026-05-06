using System.Collections.Generic;
using Battle.Core;

namespace Battle.Combat.Skill
{
    // Registers skill systems into BattleWorldGroup in dependency order:
    //   SkillCastSystem → SkillPhaseSystem → CooldownSystem
    public sealed class SkillModule : IBattleModule
    {
        public string ModuleId => "combat.skill";
        public IReadOnlyList<string> Dependencies { get; } = new[] { "combat.attribute" };

        public void OnInstall(BattleKernel kernel)
        {
            if (!kernel.IsRegistered<ISkillEffectExecutor>())
                kernel.Register<ISkillEffectExecutor>(new DefaultSkillEffectExecutor());

            SkillPhaseSystem.Executor = kernel.Resolve<ISkillEffectExecutor>();

            var world = kernel.Resolve<IBattleWorld>();
            world.AddSimulationSystem(typeof(SkillCastSystem), typeof(CombatSkillGroup));
            world.AddSimulationSystem(typeof(SkillPhaseSystem), typeof(CombatSkillGroup));
            world.AddSimulationSystem(typeof(CooldownSystem), typeof(CombatSkillGroup));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new SkillSnapshotContributor());
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
