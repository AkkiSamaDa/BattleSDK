using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;

namespace Battle.Combat.Buff
{
    internal sealed class BuffSnapshotContributor : IDotsSnapshotContributor
    {
        private const string SectionKey = "Buff";

        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            var query = em.CreateEntityQuery(
                ComponentType.ReadOnly<EntityIdentityComponent>(),
                ComponentType.ReadOnly<BuffSlotElement>());

            using var entities = query.ToEntityArray(Allocator.Temp);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            bw.Write(entities.Length);
            foreach (var entity in entities)
            {
                var id   = em.GetComponentData<EntityIdentityComponent>(entity);
                var buf  = em.GetBuffer<BuffSlotElement>(entity, isReadOnly: true);

                bw.Write(id.EntityId);
                bw.Write(buf.Length);
                for (int i = 0; i < buf.Length; i++)
                {
                    bw.Write(buf[i].BuffId);
                    bw.Write(buf[i].StackCount);
                    bw.Write(buf[i].RemainingTime.RawValue);
                }
            }

            query.Dispose();
            writer.WriteSection(SectionKey, ms.ToArray());
        }

        public void ReadSnapshot(BattleSnapshot snapshot, EntityManager em)
        {
            if (!snapshot.Sections.TryGetValue(SectionKey, out var bytes)) return;

            var map = BuildEntityMap(em);

            using var ms = new MemoryStream(bytes);
            using var br = new BinaryReader(ms);

            int count = br.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                int entityId  = br.ReadInt32();
                int buffCount = br.ReadInt32();

                var slots = new BuffSlotElement[buffCount];
                for (int j = 0; j < buffCount; j++)
                    slots[j] = new BuffSlotElement
                    {
                        BuffId        = br.ReadInt32(),
                        StackCount    = br.ReadByte(),
                        RemainingTime = new fp(br.ReadInt64()),
                    };

                if (!map.TryGetValue(entityId, out var entity)) continue;

                if (em.HasComponent<BuffSlotElement>(entity))
                {
                    var buf = em.GetBuffer<BuffSlotElement>(entity);
                    buf.Clear();
                    foreach (var slot in slots)
                        buf.Add(slot);
                }
            }
        }

        private static Dictionary<int, Entity> BuildEntityMap(EntityManager em) =>
            SnapshotHelper.BuildEntityMap(em);
    }
}
