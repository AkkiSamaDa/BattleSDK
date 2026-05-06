using System.Collections.Generic;

namespace Battle.Core
{
    // Two-tier snapshot write helper passed to ISnapshotContributor.WriteSnapshot.
    // Entity path: writes per-entity structured data into EntitySnapshot fields.
    // Section path: writes arbitrary blittable byte blocks into named sections.
    public class BattleSnapshotWriter
    {
        private readonly Dictionary<int, EntitySnapshot> _entities;
        private readonly Dictionary<string, byte[]> _sections;

        internal BattleSnapshotWriter(
            Dictionary<int, EntitySnapshot> entities,
            Dictionary<string, byte[]> sections)
        {
            _entities = entities;
            _sections = sections;
        }

        // Entity path: write a complete EntitySnapshot for an entity.
        public void WriteEntity(EntitySnapshot snapshot)
        {
            _entities[snapshot.EntityId] = snapshot;
        }

        // Section path: write a named byte block (contributor serializes its own data).
        public void WriteSection(string key, byte[] data)
        {
            _sections[key] = data;
        }

        // Build the final snapshot. Called internally by BattleWorldImpl.ExportSnapshot.
        internal BattleSnapshot Build(int tick)
        {
            var entities = new EntitySnapshot[_entities.Count];
            int i = 0;
            foreach (var kv in _entities)
                entities[i++] = kv.Value;

            return new BattleSnapshot
            {
                Tick     = tick,
                Entities = entities,
                Sections = new Dictionary<string, byte[]>(_sections),
            };
        }
    }
}
