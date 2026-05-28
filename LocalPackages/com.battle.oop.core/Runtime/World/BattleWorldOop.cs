using System;
using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class BattleWorldOop : IBattleWorld
    {
        private readonly OopEntityStore _store;
        private readonly OopSystemContext _ctx;
        private readonly List<OopSystemGroup> _groups = new List<OopSystemGroup>();
        private readonly List<BattleEventData> _eventQueue = new List<BattleEventData>();
        private List<BattleCommand> _pendingCommands = new List<BattleCommand>();
        private bool _created;
        private bool _disposed;

        public OopEntityStore Store => _store;
        public OopSystemContext Context => _ctx;

        public BattleWorldOop(OopSimulationConfig config)
        {
            _store = new OopEntityStore();
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = config,
                FrameCommands = _pendingCommands,
                EventQueue = _eventQueue,
                CurrentTick = 0,
            };
        }

        public void AddGroup(OopSystemGroup group)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BattleWorldOop));
            _groups.Add(group);
        }

        public void Initialize()
        {
            if (_created) return;
            _created = true;
            for (int i = 0; i < _groups.Count; i++)
                _groups[i].OnCreate(_ctx);
        }

        public void Step(int tick)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BattleWorldOop));
            if (!_created) Initialize();

            _ctx.CurrentTick = tick;
            _ctx.FrameCommands = _pendingCommands;

            for (int i = 0; i < _groups.Count; i++)
                _groups[i].OnUpdate(_ctx);

            _pendingCommands.Clear();
        }

        public void ApplyFrameInputs(int tick, IReadOnlyList<BattleCommand> commands)
        {
            if (commands == null) return;
            for (int i = 0; i < commands.Count; i++)
                _pendingCommands.Add(commands[i]);
        }

        public IReadOnlyList<BattleEventData> DrainEvents()
        {
            if (_eventQueue.Count == 0) return Array.Empty<BattleEventData>();
            var copy = new List<BattleEventData>(_eventQueue);
            _eventQueue.Clear();
            return copy;
        }

        public BattleSnapshot ExportSnapshot()
        {
            var entities = _store.GetAllEntityIds();
            var snapshots = new EntitySnapshot[entities.Count];
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                snapshots[i] = new EntitySnapshot { EntityId = id };
                if (_store.HasComponent<EntityIdentityData>(id))
                    snapshots[i].CampId = _store.GetComponent<EntityIdentityData>(id).CampId;
            }
            return new BattleSnapshot
            {
                Tick = _ctx.CurrentTick,
                Entities = snapshots,
            };
        }

        public void ImportSnapshot(BattleSnapshot snapshot)
        {
            // Phase 2: minimal implementation, full restore in Phase 5
        }

        public void UpdateRenderInterpolation(float alpha)
        {
            // OOP render interpolation: no-op for now, render systems not yet implemented.
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = _groups.Count - 1; i >= 0; i--)
                _groups[i].OnDestroy(_ctx);
        }
    }
}
