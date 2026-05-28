using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Buff
{
    public sealed class OopBuffModule : IBattleModule
    {
        public string ModuleId => "oop.combat.buff";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public void OnInstall(BattleKernel kernel) { }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new OopBuffSnapshotContributor());
        }

        public void OnStart() { }
        public void OnStop() { }
        public void OnDispose() { }

        public OopSystemGroup CreateSystemGroup()
        {
            var group = new OopSystemGroup("CombatBuff");
            group.AddSystem(new OopBuffApplySystem());
            group.AddSystem(new OopBuffTickSystem());
            return group;
        }
    }
}
