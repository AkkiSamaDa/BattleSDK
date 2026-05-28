using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Attribute
{
    public sealed class OopAttributeModule : IBattleModule
    {
        public string ModuleId => "oop.combat.attribute";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        public void OnInstall(BattleKernel kernel) { }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new OopAttributeSnapshotContributor());
        }

        public void OnStart() { }
        public void OnStop() { }
        public void OnDispose() { }

        public OopSystemGroup CreateSystemGroup()
        {
            var group = new OopSystemGroup("CombatDamage");
            group.AddSystem(new OopDamageApplySystem());
            group.AddSystem(new OopDeathSystem());
            return group;
        }
    }
}
