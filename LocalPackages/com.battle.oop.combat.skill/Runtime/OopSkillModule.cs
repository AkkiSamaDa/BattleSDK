using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopSkillModule : IBattleModule
    {
        public string ModuleId => "oop.combat.skill";
        public IReadOnlyList<string> Dependencies { get; } = new[] { "oop.combat.hitbox" };

        private readonly OopSkillConfig _config;
        private readonly ISkillEffectExecutor _executor;

        public OopSkillModule(OopSkillConfig config = null, ISkillEffectExecutor executor = null)
        {
            _config = config ?? new OopSkillConfig();
            _executor = executor;
        }

        public void OnInstall(BattleKernel kernel)
        {
            kernel.RegisterIfAbsent(_config);
            kernel.RegisterIfAbsent<ISkillEffectExecutor>(
                _executor ?? new DefaultOopSkillEffectExecutor());
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new OopSkillSnapshotContributor());
        }

        public void OnStart() { }
        public void OnStop() { }
        public void OnDispose() { }

        public OopSystemGroup CreateSystemGroup()
        {
            var phaseSystem = new OopSkillPhaseSystem();
            phaseSystem.SetExecutor(_executor ?? new DefaultOopSkillEffectExecutor());

            var group = new OopSystemGroup("CombatSkill");
            group.AddSystem(new OopSkillCastSystem());
            group.AddSystem(phaseSystem);
            group.AddSystem(new OopCooldownSystem());
            return group;
        }
    }
}
