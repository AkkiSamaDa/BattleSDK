using Unity.Entities;

namespace Battle.Core
{
    // Registered with BattleKernel; SnapshotBuildSystem calls ResolveAll<ISnapshotContributor>
    // at the end of each tick to assemble the full BattleSnapshot.
    public interface ISnapshotContributor
    {
        // Write this contributor's data into the snapshot writer.
        // Called on the main thread inside PostSimulationGroup.
        void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer);

        // Restore this contributor's data from a snapshot.
        // Called on the main thread before the next Step.
        void ReadSnapshot(BattleSnapshot snapshot, EntityManager em);
    }
}
