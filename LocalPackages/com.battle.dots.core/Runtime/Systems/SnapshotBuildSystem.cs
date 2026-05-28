using Unity.Entities;
using System.Collections.Generic;
using Battle.Dots;

namespace Battle.Core
{
    [DisableAutoCreation]
    [UpdateInGroup(typeof(PostSimulationGroup), OrderLast = true)]
    public partial class SnapshotBuildSystem : SystemBase
    {
        private BattleWorldImpl _worldImpl;
        private BattleKernel    _kernel;
        private IReadOnlyList<IDotsSnapshotContributor> _contributors;

        internal void Initialize(BattleWorldImpl worldImpl, BattleKernel kernel)
        {
            _worldImpl    = worldImpl;
            _kernel       = kernel;
            _contributors = kernel.ResolveAll<IDotsSnapshotContributor>();
        }

        protected override void OnUpdate()
        {
        }
    }
}
