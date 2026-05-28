using System.Collections.Generic;
using Battle.Core;
using Battle.Dots;

namespace Battle.Combat.Skill
{
    public sealed class SkillModule : IBattleModule
    {
        public string ModuleId => "combat.skill";
        public IReadOnlyList<string> Dependencies { get; } = new[] { "combat.attribute" };

        public void OnInstall(BattleKernel kernel)
        {
            if (!kernel.IsRegistered<IDotsSkillEffectExecutor>())
                kernel.Register<IDotsSkillEffectExecutor>(new DefaultSkillEffectExecutor());

            SkillPhaseSystem.Executor = kernel.Resolve<IDotsSkillEffectExecutor>();

            var world = kernel.Resolve<IDotsBattleWorld>();
            world.AddSimulationSystem(typeof(SkillCastSystem), typeof(CombatSkillGroup));
            world.AddSimulationSystem(typeof(SkillPhaseSystem), typeof(CombatSkillGroup));
            world.AddSimulationSystem(typeof(CooldownSystem), typeof(CombatSkillGroup));
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<IDotsSnapshotContributor>(new SkillSnapshotContributor());
        }

        public void OnStart()   { }
        public void OnStop()    { }
        public void OnDispose() { }
    }
}
