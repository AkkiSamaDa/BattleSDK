using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Collections;

namespace Battle.Core
{
    // IBattleWorld implementation backed by DOTS World + BattleWorldGroup.
    // BattleWorldGroup is driven manually via Step(); it is not auto-updated by Unity.
    internal sealed class BattleWorldImpl : IBattleWorld
    {
        private readonly BattleKernel      _kernel;
        private readonly BattleStartContext _ctx;

        private World                    _world;
        private BattleWorldGroup         _worldGroup;
        private RenderInterpolationGroup _renderGroup;
        private EventQueueSystem         _eventQueueSystem;

        private PreSimulationGroup       _preSimGroup;
        private MovementGroup            _moveGroup;
        private CombatGroup              _combatGroup;
        private PostSimulationGroup      _postSimGroup;

        private CombatSkillGroup         _combatSkillGroup;
        private CombatHitboxGroup        _combatHitboxGroup;
        private CombatDamageGroup        _combatDamageGroup;
        private CombatBuffGroup          _combatBuffGroup;

        private Entity _singletonEntity;

        private readonly List<BattleEventData> _pendingEvents = new List<BattleEventData>();

        private int _currentTick;

        internal BattleWorldImpl(BattleKernel kernel, BattleStartContext ctx)
        {
            _kernel = kernel;
            _ctx    = ctx;
        }

        internal void Initialize()
        {
            _world = new World("BattleWorld");

            _worldGroup          = _world.CreateSystemManaged<BattleWorldGroup>();
            _renderGroup         = _world.CreateSystemManaged<RenderInterpolationGroup>();
            _eventQueueSystem    = _world.CreateSystemManaged<EventQueueSystem>();

            _preSimGroup  = _world.CreateSystemManaged<PreSimulationGroup>();
            _moveGroup    = _world.CreateSystemManaged<MovementGroup>();
            _combatGroup  = _world.CreateSystemManaged<CombatGroup>();
            _postSimGroup = _world.CreateSystemManaged<PostSimulationGroup>();
            _worldGroup.AddSystemToUpdateList(_preSimGroup);
            _worldGroup.AddSystemToUpdateList(_moveGroup);
            _worldGroup.AddSystemToUpdateList(_combatGroup);
            _worldGroup.AddSystemToUpdateList(_postSimGroup);

            _combatSkillGroup  = _world.CreateSystemManaged<CombatSkillGroup>();
            _combatHitboxGroup = _world.CreateSystemManaged<CombatHitboxGroup>();
            _combatDamageGroup = _world.CreateSystemManaged<CombatDamageGroup>();
            _combatBuffGroup   = _world.CreateSystemManaged<CombatBuffGroup>();
            _combatGroup.AddSystemToUpdateList(_combatSkillGroup);
            _combatGroup.AddSystemToUpdateList(_combatHitboxGroup);
            _combatGroup.AddSystemToUpdateList(_combatDamageGroup);
            _combatGroup.AddSystemToUpdateList(_combatBuffGroup);

            // Singleton entity: simulation config + render time for system queries.
            fp tickInterval = fp.One / (fp)_ctx.TickRate;
            var em = _world.EntityManager;
            _singletonEntity = em.CreateEntity();
            em.AddComponentData(_singletonEntity, new SimulationConfigData
            {
                TickInterval = tickInterval,
                TickRate     = _ctx.TickRate,
            });
            em.AddComponentData(_singletonEntity, new RenderTimeData { Alpha = 0f });

            // DynamicBuffer on singleton for current-frame commands; skill systems read this.
            em.AddBuffer<BattleCommandElement>(_singletonEntity);

            // Event queue singleton: ISystem systems access via SystemAPI.GetSingleton.
            em.AddComponentData(_singletonEntity, new EventQueueSingleton
            {
                Queue = _eventQueueSystem.Queue,
            });

            // Register core snapshot contributors.
            _kernel.RegisterMany<ISnapshotContributor>(new CoreSnapshotContributor());
            _kernel.RegisterMany<ISnapshotContributor>(
                new RandSnapshotContributor(_kernel.Resolve<IBattleRandom>()));
        }

        internal void Dispose()
        {
            // EventQueueSystem.OnDestroy() releases its NativeQueue.
            if (_world != null && _world.IsCreated) _world.Dispose();
        }

        // ── IBattleWorld ──────────────────────────────────────────────────────

        public void ApplyFrameInputs(int tick, IReadOnlyList<BattleCommand> commands)
        {
            // Mirror into ECS buffer so skill/input systems can query via SystemAPI.
            var buf = _world.EntityManager.GetBuffer<BattleCommandElement>(_singletonEntity);
            buf.Clear();
            for (int i = 0; i < commands.Count; i++)
                buf.Add(new BattleCommandElement { Value = commands[i] });
        }

        public void Step(int tick)
        {
            _currentTick = tick;

            // Keep the ECS singleton in sync so systems can read CurrentTick directly.
            var em  = _world.EntityManager;
            var cfg = em.GetComponentData<SimulationConfigData>(_singletonEntity);
            cfg.CurrentTick = tick;
            em.SetComponentData(_singletonEntity, cfg);

            _worldGroup.Update();
            // Complete all scheduled jobs so managed code (DrainEvents, ExportSnapshot)
            // can safely access NativeContainers written by Burst jobs.
            _world.EntityManager.CompleteAllTrackedJobs();
        }

        public IReadOnlyList<BattleEventData> DrainEvents()
        {
            _pendingEvents.Clear();
            var queue = _eventQueueSystem.Queue;
            while (queue.TryDequeue(out var ev))
                _pendingEvents.Add(ev);
            return _pendingEvents;
        }

        public BattleSnapshot ExportSnapshot()
        {
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer   = new BattleSnapshotWriter(entities, sections);

            var contributors = _kernel.ResolveAll<ISnapshotContributor>();
            var em = _world.EntityManager;
            foreach (var c in contributors)
                c.WriteSnapshot(em, writer);

            return writer.Build(_currentTick);
        }

        // ImportSnapshot must be called at a tick boundary (after DrainEvents).
        // Transient ECS components (HitboxComponent, DamageRequestComponent, etc.)
        // that exist mid-tick are not captured in snapshots and will persist after import.
        public void ImportSnapshot(BattleSnapshot snapshot)
        {
            var contributors = _kernel.ResolveAll<ISnapshotContributor>();
            var em = _world.EntityManager;
            foreach (var c in contributors)
                c.ReadSnapshot(snapshot, em);

            _currentTick = snapshot.Tick;
        }

        public void AddSimulationSystem(Type systemType)
        {
            AddSimulationSystem(systemType, typeof(CombatGroup));
        }

        public void AddSimulationSystem(Type systemType, Type targetGroup)
        {
            var group = ResolveGroup(targetGroup);
            AddSystemToGroup(systemType, group);
        }

        public void AddRenderSystem(Type systemType)
        {
            AddSystemToGroup(systemType, _renderGroup);
        }

        private void AddSystemToGroup(Type systemType, ComponentSystemGroup group)
        {
            if (typeof(ISystem).IsAssignableFrom(systemType))
            {
                var handle = _world.GetOrCreateSystem(systemType);
                group.AddUnmanagedSystemToUpdateList(handle);
            }
            else
            {
                var sys = _world.GetOrCreateSystemManaged(systemType);
                group.AddSystemToUpdateList(sys);
            }
        }

        private ComponentSystemGroup ResolveGroup(Type groupType)
        {
            if (groupType == typeof(PreSimulationGroup))  return _preSimGroup;
            if (groupType == typeof(MovementGroup))       return _moveGroup;
            if (groupType == typeof(CombatGroup))         return _combatGroup;
            if (groupType == typeof(CombatSkillGroup))    return _combatSkillGroup;
            if (groupType == typeof(CombatHitboxGroup))   return _combatHitboxGroup;
            if (groupType == typeof(CombatDamageGroup))   return _combatDamageGroup;
            if (groupType == typeof(CombatBuffGroup))     return _combatBuffGroup;
            if (groupType == typeof(PostSimulationGroup)) return _postSimGroup;
            throw new ArgumentException($"Unknown SystemGroup: {groupType.Name}");
        }

        public Unity.Entities.EntityManager GetEntityManager() => _world.EntityManager;

        public void UpdateRenderInterpolation(float alpha)
        {
            _world.EntityManager.SetComponentData(_singletonEntity, new RenderTimeData { Alpha = alpha });
            _renderGroup.Update();
        }

        // ── Internal accessors for systems ────────────────────────────────────

        internal World              DotsWorld  => _world;
        internal int                CurrentTick => _currentTick;
        internal BattleStartContext Context     => _ctx;
        internal EventQueueSystem   EventQueue  => _eventQueueSystem;
    }
}
