using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;

namespace Battle.Combat.Skill
{
    internal sealed class SkillSnapshotContributor : IDotsSnapshotContributor
    {
        private const string SectionKey = "Skill";

        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            var query = em.CreateEntityQuery(
                ComponentType.ReadOnly<EntityIdentityComponent>(),
                ComponentType.ReadOnly<SkillStateComponent>());

            using var entities = query.ToEntityArray(Allocator.Temp);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            bw.Write(entities.Length);
            foreach (var entity in entities)
            {
                var id    = em.GetComponentData<EntityIdentityComponent>(entity);
                var skill = em.GetComponentData<SkillStateComponent>(entity);

                bw.Write(id.EntityId);
                bw.Write(skill.ActiveSkillId);
                bw.Write((byte)skill.Phase);
                bw.Write(skill.PhaseTimer.RawValue);

                if (em.HasComponent<CooldownBufferElement>(entity))
                {
                    var cds = em.GetBuffer<CooldownBufferElement>(entity, isReadOnly: true);
                    bw.Write(cds.Length);
                    for (int i = 0; i < cds.Length; i++)
                    {
                        bw.Write(cds[i].SkillId);
                        bw.Write(cds[i].Remaining.RawValue);
                    }
                }
                else
                {
                    bw.Write(0);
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
                int entityId     = br.ReadInt32();
                int activeSkill  = br.ReadInt32();
                var phase        = (SkillPhase)br.ReadByte();
                var phaseTimer   = new fp(br.ReadInt64());
                int cdCount      = br.ReadInt32();

                var cooldowns = new (int skillId, fp remaining)[cdCount];
                for (int j = 0; j < cdCount; j++)
                    cooldowns[j] = (br.ReadInt32(), new fp(br.ReadInt64()));

                if (!map.TryGetValue(entityId, out var entity)) continue;

                if (em.HasComponent<SkillStateComponent>(entity))
                    em.SetComponentData(entity, new SkillStateComponent
                    {
                        ActiveSkillId = activeSkill,
                        Phase         = phase,
                        PhaseTimer    = phaseTimer,
                    });

                if (em.HasComponent<CooldownBufferElement>(entity))
                {
                    var buf = em.GetBuffer<CooldownBufferElement>(entity);
                    buf.Clear();
                    foreach (var (skillId, remaining) in cooldowns)
                        buf.Add(new CooldownBufferElement { SkillId = skillId, Remaining = remaining });
                }
            }
        }

        private static Dictionary<int, Entity> BuildEntityMap(EntityManager em) =>
            SnapshotHelper.BuildEntityMap(em);
    }
}
