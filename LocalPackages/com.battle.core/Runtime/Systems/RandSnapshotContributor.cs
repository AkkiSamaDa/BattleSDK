using System.IO;
using Unity.Entities;

namespace Battle.Core
{
    // Writes IBattleRandom state into a named Section ("Random") in the snapshot.
    // Registered automatically by BattleWorldImpl.Initialize.
    internal sealed class RandSnapshotContributor : ISnapshotContributor
    {
        private const string SectionKey = "Random";
        private readonly IBattleRandom _rand;

        public RandSnapshotContributor(IBattleRandom rand)
        {
            _rand = rand;
        }

        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            using var ms = new MemoryStream(8);
            using var bw = new BinaryWriter(ms);
            bw.Write(_rand.ExportState());
            writer.WriteSection(SectionKey, ms.ToArray());
        }

        public void ReadSnapshot(BattleSnapshot snapshot, EntityManager em)
        {
            if (!snapshot.Sections.TryGetValue(SectionKey, out var bytes)) return;
            using var ms = new MemoryStream(bytes);
            using var br = new BinaryReader(ms);
            _rand.ImportState(br.ReadUInt64());
        }
    }
}
