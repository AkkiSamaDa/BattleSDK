using Unity.Entities;
using Battle.Core;

namespace Battle.Dots
{
    public interface IDotsSnapshotContributor
    {
        void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer);
        void ReadSnapshot(BattleSnapshot snapshot, EntityManager em);
    }
}
