using System.Collections.Generic;
using System.IO;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Movement
{
    public sealed class OopMovementSnapshotContributor : ISnapshotContributor
    {
        private const string SectionKey = "OopMovement";

        public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer)
        {
            var ids = store.Query<TransformData>();
            if (ids.Count == 0) return;

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(ids.Count);
                for (int i = 0; i < ids.Count; i++)
                {
                    int id = ids[i];
                    var identity = store.HasComponent<EntityIdentityData>(id)
                        ? store.GetComponent<EntityIdentityData>(id)
                        : null;
                    int entityId = identity?.EntityId ?? id;

                    var t = store.GetComponent<TransformData>(id);
                    bw.Write(entityId);
                    WriteFp3(bw, t.Position);
                    WriteFp3(bw, t.PrevPosition);

                    bool hasVel = store.HasComponent<VelocityData>(id);
                    bw.Write(hasVel);
                    if (hasVel)
                        WriteFp3(bw, store.GetComponent<VelocityData>(id).Value);

                    bool hasRot = store.HasComponent<RotationData>(id);
                    bw.Write(hasRot);
                    if (hasRot)
                    {
                        var r = store.GetComponent<RotationData>(id).Value;
                        bw.Write(r.x.RawValue);
                        bw.Write(r.y.RawValue);
                        bw.Write(r.z.RawValue);
                        bw.Write(r.w.RawValue);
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
                    var pos = ReadFp3(br);
                    var prev = ReadFp3(br);

                    bool hasVel = br.ReadBoolean();
                    fp3 vel = hasVel ? ReadFp3(br) : fp3.Zero;

                    bool hasRot = br.ReadBoolean();
                    fpquat rot = fpquat.Identity;
                    if (hasRot)
                    {
                        rot = new fpquat(
                            new fp(br.ReadInt64()),
                            new fp(br.ReadInt64()),
                            new fp(br.ReadInt64()),
                            new fp(br.ReadInt64()));
                    }

                    if (!entityMap.TryGetValue(entityId, out int storeId)) continue;

                    if (store.HasComponent<TransformData>(storeId))
                    {
                        var t = store.GetComponent<TransformData>(storeId);
                        t.Position = pos;
                        t.PrevPosition = prev;
                    }

                    if (hasVel && store.HasComponent<VelocityData>(storeId))
                        store.GetComponent<VelocityData>(storeId).Value = vel;

                    if (hasRot && store.HasComponent<RotationData>(storeId))
                        store.GetComponent<RotationData>(storeId).Value = rot;
                }
            }
        }

        private static Dictionary<int, int> BuildEntityMap(IEntityStore store)
        {
            var map = new Dictionary<int, int>();
            var allIds = store.GetAllEntityIds();
            for (int i = 0; i < allIds.Count; i++)
            {
                int id = allIds[i];
                if (store.HasComponent<EntityIdentityData>(id))
                    map[store.GetComponent<EntityIdentityData>(id).EntityId] = id;
            }
            return map;
        }

        private static void WriteFp3(BinaryWriter bw, fp3 v)
        {
            bw.Write(v.x.RawValue);
            bw.Write(v.y.RawValue);
            bw.Write(v.z.RawValue);
        }

        private static fp3 ReadFp3(BinaryReader br)
        {
            return new fp3(
                new fp(br.ReadInt64()),
                new fp(br.ReadInt64()),
                new fp(br.ReadInt64()));
        }
    }
}
