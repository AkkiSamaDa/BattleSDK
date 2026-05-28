using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Hitbox
{
    public sealed class OopHitboxModule : IBattleModule
    {
        public string ModuleId => "oop.combat.hitbox";
        public IReadOnlyList<string> Dependencies { get; } = new[] { "oop.combat.attribute" };

        public void OnInstall(BattleKernel kernel) { }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx) { }

        public void OnStart() { }
        public void OnStop() { }
        public void OnDispose() { }

        public OopSystemGroup CreateSystemGroup()
        {
            var group = new OopSystemGroup("CombatHitbox");
            group.AddSystem(new OopHitboxLifetimeSystem());
            group.AddSystem(new OopHitDetectSystem());
            return group;
        }
    }
}
