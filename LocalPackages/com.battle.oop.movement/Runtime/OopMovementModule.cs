using System;
using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Movement
{
    public sealed class OopMovementModule : IBattleModule
    {
        public string ModuleId => "oop.movement";
        public IReadOnlyList<string> Dependencies => Array.Empty<string>();

        private readonly OopMovementConfig _config;

        public OopMovementModule(OopMovementConfig config = null)
        {
            _config = config ?? new OopMovementConfig();
        }

        public void OnInstall(BattleKernel kernel)
        {
            kernel.RegisterIfAbsent(_config);
        }

        public void OnInitialize(BattleKernel kernel, BattleStartContext ctx)
        {
            kernel.RegisterMany<ISnapshotContributor>(new OopMovementSnapshotContributor());
        }

        public void OnStart() { }
        public void OnStop() { }
        public void OnDispose() { }

        public OopSystemGroup CreateSystemGroup()
        {
            var group = new OopSystemGroup("Movement");
            group.AddSystem(new OopMoveCommandSystem());
            group.AddSystem(new OopMoveSystem());
            return group;
        }
    }
}
