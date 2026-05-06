using Unity.Entities;
using System.Collections.Generic;

namespace Battle.Core
{
    // Reserved for v2: per-tick automatic snapshot assembly inside the ECS update loop.
    // Currently unused — BattleWorldImpl.ExportSnapshot() drives snapshot assembly on demand
    // by calling ISnapshotContributor.WriteSnapshot directly (see BattleWorldImpl.cs).
    // Wire this system up in BattleWorldImpl.Initialize() when automatic per-tick snapshots
    // are required (e.g. determinism recording, replay support).
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PostSimulationGroup), OrderLast = true)]
    public partial class SnapshotBuildSystem : SystemBase
    {
        private BattleWorldImpl _worldImpl;
        private BattleKernel    _kernel;
        private IReadOnlyList<ISnapshotContributor> _contributors;

        internal void Initialize(BattleWorldImpl worldImpl, BattleKernel kernel)
        {
            _worldImpl    = worldImpl;
            _kernel       = kernel;
            _contributors = kernel.ResolveAll<ISnapshotContributor>();
        }

        protected override void OnUpdate()
        {
        }
    }
}
