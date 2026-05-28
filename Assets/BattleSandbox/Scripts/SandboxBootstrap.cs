using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;
using Battle.Sync.Local;
using Battle.ECS.Movement;
using Battle.Combat.Attribute;
using Battle.Combat.Skill;
using Battle.Combat.Buff;
using Battle.Combat.Hitbox;
using Battle.Input.UnityInput;
using Battle.Presentation.ViewBridge;
using Battle.Tools.Debugger;

namespace BattleSandbox
{
    // Entry point MonoBehaviour for the sandbox scene.
    // Bootstraps a full BattleSession, spawns a test entity, then drives
    // input polling and simulation update each frame.
    public sealed class SandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private SandboxViewBridge _view;
        [SerializeField] private BattleDebugPanel  _debugPanel;

        // Optional: assign a GameObject here to have it driven by RenderTransformComponent.
        [SerializeField] private Transform _playerTransform;

        private BattleSession    _session;
        private UnityInputModule _inputModule;
        private ViewBridgeModule _viewBridgeModule;

        private Entity _playerEntity;
        private Entity _enemyEntity;

        // ── MonoBehaviour ─────────────────────────────────────────────────────

        private void Start()
        {
            var cmdSource        = new UnityCommandSource();
            _viewBridgeModule    = new ViewBridgeModule();
            _inputModule         = new UnityInputModule(cmdSource, localEntityId: 1);

            // Module order = system execution order inside BattleWorldGroup.
            _session = BattleBootstrap.Build(new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId      = 1,
                    TickRate   = 60,
                    RandomSeed = 42UL,
                    Players    = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                },
                KernelConfigurator = kernel =>
                {
                    kernel.AddModule(new LocalSyncModule());
                    kernel.AddModule(new MovementModule());
                    kernel.AddModule(new SkillModule());
                    kernel.AddModule(new HitboxModule());
                    kernel.AddModule(new AttributeModule());
                    kernel.AddModule(new BuffModule());
                    kernel.AddModule(_viewBridgeModule);
                    kernel.AddModule(new DebuggerModule(_debugPanel));
                    // UnityInputModule registers ICommandSource; must come after LocalSyncModule.
                    kernel.AddModule(_inputModule);
                },
            });

            _viewBridgeModule.Impl.OnEventsReceived += _view.OnBattleEvents;
            _viewBridgeModule.Impl.OnEventsReceived += LogKeyEvents;

            SpawnTestEntity();

            _session.Start();
        }

        private void Update()
        {
            if (_session == null) return;

            _inputModule.PollInput();
            _session.Update(Time.deltaTime);

            RefreshView();
        }

        private void OnDestroy()
        {
            _viewBridgeModule.Impl.OnEventsReceived -= _view.OnBattleEvents;
            _viewBridgeModule.Impl.OnEventsReceived -= LogKeyEvents;
            _session?.Dispose();
            _session = null;
        }

        private static void LogKeyEvents(System.Collections.Generic.IReadOnlyList<BattleEvent> events)
        {
            foreach (var ev in events)
            {
                if (ev.Type == BattleEventType.EntityDied)
                    Debug.Log($"[Sandbox] EntityDied  entity={ev.TargetId} tick={ev.Tick}");
                else if (ev.Type == BattleEventType.DamageApplied)
                    Debug.Log($"[Sandbox] DamageApplied  tgt={ev.TargetId} dmg={ev.Raw.Data0} tick={ev.Tick}");
            }
        }

        // ── Private ───────────────────────────────────────────────────────────

        // Creates player + enemy entities with all standard components.
        private void SpawnTestEntity()
        {
            var em = ((IDotsBattleWorld)_session.World).GetEntityManager();

            _playerEntity = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(TransformComponent),
                typeof(RotationComponent),
                typeof(VelocityComponent),
                typeof(RenderTransformComponent),
                typeof(PredictedOffsetComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent),
                typeof(SkillStateComponent));

            em.AddBuffer<CooldownBufferElement>(_playerEntity);
            em.AddBuffer<BuffSlotElement>(_playerEntity);

            em.SetComponentData(_playerEntity, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
            em.SetComponentData(_playerEntity, new TransformComponent { Position = fp3.Zero });
            em.SetComponentData(_playerEntity, new AttributeComponent { MaxHP = (fp)100, HP = (fp)100 });
            em.SetComponentData(_playerEntity, new LifeStateComponent { Value = LifeState.Alive });
            em.SetComponentData(_playerEntity, new SkillStateComponent { Phase = SkillPhase.Idle });

            // Enemy dummy: stationary target at (3, 0, 0), within skill range (HalfExtent=6).
            _enemyEntity = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(TransformComponent),
                typeof(VelocityComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent));

            em.SetComponentData(_enemyEntity, new EntityIdentityComponent { EntityId = 2, CampId = 2 });
            em.SetComponentData(_enemyEntity, new TransformComponent { Position = new fp3((fp)3, fp.Zero, fp.Zero) });
            em.SetComponentData(_enemyEntity, new AttributeComponent { MaxHP = (fp)50, HP = (fp)50 });
            em.SetComponentData(_enemyEntity, new LifeStateComponent { Value = LifeState.Alive });
        }

        // Reads entity state from ECS and forwards to SandboxViewBridge for OnGUI.
        private void RefreshView()
        {
            var em = ((IDotsBattleWorld)_session.World).GetEntityManager();

            if (em.Exists(_playerEntity))
            {
                var attr   = em.GetComponentData<AttributeComponent>(_playerEntity);
                var life   = em.GetComponentData<LifeStateComponent>(_playerEntity);
                var skill  = em.GetComponentData<SkillStateComponent>(_playerEntity);
                var trans  = em.GetComponentData<TransformComponent>(_playerEntity);
                var render = em.GetComponentData<RenderTransformComponent>(_playerEntity);

                _view.SetPlayerState(new SandboxViewBridge.EntityState
                {
                    EntityId   = 1,
                    Hp         = (float)attr.HP,
                    MaxHp      = (float)attr.MaxHP,
                    LifeState  = life.Value.ToString(),
                    SkillPhase = skill.Phase.ToString(),
                    PosX       = (float)trans.Position.x,
                    PosZ       = (float)trans.Position.z,
                });

                // Drive the optional player GameObject via interpolated position.
                if (_playerTransform != null)
                    _playerTransform.position = new Vector3(render.Position.x, render.Position.y, render.Position.z);
            }

            if (em.Exists(_enemyEntity))
            {
                var attr  = em.GetComponentData<AttributeComponent>(_enemyEntity);
                var life  = em.GetComponentData<LifeStateComponent>(_enemyEntity);
                var trans = em.GetComponentData<TransformComponent>(_enemyEntity);

                _view.SetEnemyState(new SandboxViewBridge.EntityState
                {
                    EntityId  = 2,
                    Hp        = (float)attr.HP,
                    MaxHp     = (float)attr.MaxHP,
                    LifeState = life.Value.ToString(),
                    PosX      = (float)trans.Position.x,
                    PosZ      = (float)trans.Position.z,
                });
            }
        }
    }
}
