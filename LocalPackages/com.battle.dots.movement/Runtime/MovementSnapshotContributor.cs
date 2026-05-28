using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;

namespace Battle.ECS.Movement
{
    internal sealed class MovementSnapshotContributor : IDotsSnapshotContributor
    {
        private const string SectionKey = "Movement";

        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            var query = em.CreateEntityQuery(
                ComponentType.ReadOnly<EntityIdentityComponent>(),
                ComponentType.ReadOnly<TransformComponent>());

            using var entities = query.ToEntityArray(Allocator.Temp);

            // Per entity: 4(id)+24(pos)+24(prev)+24(vel)+1(hasRot)+32(rot) = 109 bytes worst case; 112 aligns to 8.
            using var ms = new MemoryStream(entities.Length * 112);
            using var bw = new BinaryWriter(ms);

            bw.Write(entities.Length);
            foreach (var entity in entities)
            {
                var id  = em.GetComponentData<EntityIdentityComponent>(entity);
                var tr  = em.GetComponentData<TransformComponent>(entity);

                fp3 vel = em.HasComponent<VelocityComponent>(entity)
                    ? em.GetComponentData<VelocityComponent>(entity).Value
                    : fp3.Zero;

                bw.Write(id.EntityId);

                bw.Write(tr.Position.x.RawValue);
                bw.Write(tr.Position.y.RawValue);
                bw.Write(tr.Position.z.RawValue);

                bw.Write(tr.PrevPosition.x.RawValue);
                bw.Write(tr.PrevPosition.y.RawValue);
                bw.Write(tr.PrevPosition.z.RawValue);

                bw.Write(vel.x.RawValue);
                bw.Write(vel.y.RawValue);
                bw.Write(vel.z.RawValue);

                if (em.HasComponent<RotationComponent>(entity))
                {
                    var rot = em.GetComponentData<RotationComponent>(entity).Value;
                    bw.Write((byte)1);
                    bw.Write(rot.x.RawValue);
                    bw.Write(rot.y.RawValue);
                    bw.Write(rot.z.RawValue);
                    bw.Write(rot.w.RawValue);
                }
                else
                {
                    bw.Write((byte)0);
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
                int entityId = br.ReadInt32();

                var pos  = new fp3(new fp(br.ReadInt64()), new fp(br.ReadInt64()), new fp(br.ReadInt64()));
                var prev = new fp3(new fp(br.ReadInt64()), new fp(br.ReadInt64()), new fp(br.ReadInt64()));
                var vel  = new fp3(new fp(br.ReadInt64()), new fp(br.ReadInt64()), new fp(br.ReadInt64()));

                bool hasRot = br.ReadByte() == 1;
                fpquat rot  = fpquat.Identity;
                if (hasRot)
                    rot = new fpquat(new fp(br.ReadInt64()), new fp(br.ReadInt64()),
                                     new fp(br.ReadInt64()), new fp(br.ReadInt64()));

                if (!map.TryGetValue(entityId, out var entity)) continue;

                if (em.HasComponent<TransformComponent>(entity))
                    em.SetComponentData(entity, new TransformComponent { Position = pos, PrevPosition = prev });

                if (em.HasComponent<VelocityComponent>(entity))
                    em.SetComponentData(entity, new VelocityComponent { Value = vel });

                if (hasRot && em.HasComponent<RotationComponent>(entity))
                    em.SetComponentData(entity, new RotationComponent { Value = rot });
            }
        }

        private static Dictionary<int, Entity> BuildEntityMap(EntityManager em) =>
            SnapshotHelper.BuildEntityMap(em);
    }
}
