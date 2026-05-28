using System.Collections.Generic;

namespace Battle.Core
{
    public class BattleSnapshotWriter
    {
        private readonly Dictionary<int, EntitySnapshot> _entities;
        private readonly Dictionary<string, byte[]> _sections;

        public BattleSnapshotWriter(
            Dictionary<int, EntitySnapshot> entities,
            Dictionary<string, byte[]> sections)
        {
            _entities = entities;
            _sections = sections;
        }

        public void WriteEntity(EntitySnapshot snapshot)
        {
            _entities[snapshot.EntityId] = snapshot;
        }

        public void WriteSection(string key, byte[] data)
        {
            _sections[key] = data;
        }

        public BattleSnapshot Build(int tick)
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
