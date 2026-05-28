using System.Collections.Generic;
using System.IO;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopSkillSnapshotContributor : ISnapshotContributor
    {
        private const string SectionKey = "OopSkill";

        public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer)
        {
            var entities = store.Query<SkillStateData>();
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

                    var state = store.GetComponent<SkillStateData>(id);
                    bw.Write(entityId);
                    bw.Write(state.ActiveSkillId);
                    bw.Write((byte)state.Phase);
                    bw.Write(state.PhaseTimer.RawValue);
                    bw.Write(state.Cooldowns.Count);
                    for (int c = 0; c < state.Cooldowns.Count; c++)
                    {
                        bw.Write(state.Cooldowns[c].SkillId);
                        bw.Write(state.Cooldowns[c].Remaining.RawValue);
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
                    int activeSkillId = br.ReadInt32();
                    byte phase = br.ReadByte();
                    long timerRaw = br.ReadInt64();
                    int cdCount = br.ReadInt32();

                    var cooldowns = new List<CooldownEntry>(cdCount);
                    for (int c = 0; c < cdCount; c++)
                    {
                        cooldowns.Add(new CooldownEntry
                        {
                            SkillId = br.ReadInt32(),
                            Remaining = new fp(br.ReadInt64()),
                        });
                    }

                    if (!entityMap.TryGetValue(entityId, out int storeId)) continue;
                    if (!store.HasComponent<SkillStateData>(storeId)) continue;

                    var state = store.GetComponent<SkillStateData>(storeId);
                    state.ActiveSkillId = activeSkillId;
                    state.Phase = (SkillPhase)phase;
                    state.PhaseTimer = new fp(timerRaw);
                    state.Cooldowns.Clear();
                    state.Cooldowns.AddRange(cooldowns);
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
