namespace Battle.Core
{
    // Clean version: parameter changed from EntityManager to IEntityStore.
    public interface ISnapshotContributor
    {
        void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer);
        void ReadSnapshot(BattleSnapshot snapshot, IEntityStore store);
    }
}
