using System.Collections.Generic;
using System.IO;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Buff
{
    public sealed class OopBuffSnapshotContributor : ISnapshotContributor
    {
        private const string SectionKey = "OopBuff";

        public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer)
        {
            var entities = store.Query<BuffSlotsData>();
            if (entities.Count == 0) return;

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(entities.Count);
                for (int i = 0; i < entities.Count; i++)
                {
                    int id = entities[i];
                    int entityId = store.HasComponent<EntityIdentityData>(id)
                        ? store.GetComponent<EntityIdentityData>(id).EntityId
                        : id;

                    var data = store.GetComponent<BuffSlotsData>(id);
                    bw.Write(entityId);
                    bw.Write(data.Slots.Count);

                    for (int s = 0; s < data.Slots.Count; s++)
                    {
                        var slot = data.Slots[s];
                        bw.Write(slot.BuffId);
                        bw.Write(slot.StackCount);
                        bw.Write(slot.RemainingTime.RawValue);
                    }
                }
                writer.WriteSection(SectionKey, ms.ToArray());
            }
        }

        public void ReadSnapshot(BattleSnapshot snapshot, IEntityStore store)
        {
            if (!snapshot.Sections.TryGetValue(SectionKey, out var data)) return;

            var entityMap = BuildEntityMap(store);

            using (var ms = new MemoryStream(data))
            using (var br = new BinaryReader(ms))
            {
                int count = br.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    int entityId = br.ReadInt32();
                    int slotCount = br.ReadInt32();

                    List<BuffSlot> slots = new List<BuffSlot>(slotCount);
                    for (int s = 0; s < slotCount; s++)
                    {
                        slots.Add(new BuffSlot
                        {
                            BuffId = br.ReadInt32(),
                            StackCount = br.ReadByte(),
                            RemainingTime = new fp(br.ReadInt64()),
                        });
                    }

                    if (!entityMap.TryGetValue(entityId, out int storeId)) continue;
                    if (!store.HasComponent<BuffSlotsData>(storeId)) continue;

                    var buffData = store.GetComponent<BuffSlotsData>(storeId);
                    buffData.Slots.Clear();
                    buffData.Slots.AddRange(slots);
                }
            }
        }

        private Dictionary<int, int> BuildEntityMap(IEntityStore store)
        {
            var map = new Dictionary<int, int>();
            var ids = store.Query<EntityIdentityData>();
            for (int i = 0; i < ids.Count; i++)
            {
                int storeId = ids[i];
                var identity = store.GetComponent<EntityIdentityData>(storeId);
                map[identity.EntityId] = storeId;
            }
            return map;
        }
    }
}
