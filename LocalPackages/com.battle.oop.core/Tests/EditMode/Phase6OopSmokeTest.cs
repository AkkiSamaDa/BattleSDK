using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;
using Battle.Oop.Combat.Attribute;
using Battle.Oop.Combat.Skill;
using Battle.Oop.Combat.Buff;
using Battle.Oop.Combat.Hitbox;
using Battle.Sync.Local;

namespace Battle.Oop.Core.Tests
{
    [TestFixture]
    public class Phase6OopSmokeTest
    {
        private sealed class NullCommandSource : ICommandSource
        {
            private readonly Queue<BattleCommand> _queue = new Queue<BattleCommand>();
            public void Enqueue(BattleCommand cmd) => _queue.Enqueue(cmd);
            public void Dequeue(List<BattleCommand> output)
            {
                while (_queue.Count > 0) output.Add(_queue.Dequeue());
            }
        }

        private sealed class CapturingEventBus : IBattleEventBus
        {
            public readonly List<BattleEventData> AllEvents = new List<BattleEventData>();
            public void Subscribe(BattleEventType t, Action<BattleEvent> h) { }
            public void Unsubscribe(BattleEventType t, Action<BattleEvent> h) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events)
            {
                for (int i = 0; i < events.Count; i++)
                    AllEvents.Add(events[i]);
            }
        }

        private BattleKernel _kernel;
        private BattleWorldOop _world;
        private NullCommandSource _cmdSource;
        private CapturingEventBus _eventBus;

        [SetUp]
        public void SetUp()
        {
            _kernel = new BattleKernel();
            _cmdSource = new NullCommandSource();
            _eventBus = new CapturingEventBus();

            _kernel.Register<ICommandSource>(_cmdSource);
            _kernel.Register<IBattleEventBus>(_eventBus);

            var config = new OopSimulationConfig { TickRate = 20 };
            var bootstrap = new OopBattleBootstrap(_kernel, config);

            var moveMod = new OopMovementModule();
            var attrMod = new OopAttributeModule();
            var hitboxMod = new OopHitboxModule();
            var skillMod = new OopSkillModule();
            var buffMod = new OopBuffModule();

            bootstrap.AddWorldConfigurator(world =>
            {
                world.AddGroup(moveMod.CreateSystemGroup());
                world.AddGroup(skillMod.CreateSystemGroup());
                world.AddGroup(hitboxMod.CreateSystemGroup());
                world.AddGroup(attrMod.CreateSystemGroup());
                world.AddGroup(buffMod.CreateSystemGroup());
            });

            _world = bootstrap.Build();

            _kernel.AddModule(new LocalSyncModule());
            _kernel.AddModule(moveMod);
            _kernel.AddModule(attrMod);
            _kernel.AddModule(hitboxMod);
            _kernel.AddModule(skillMod);
            _kernel.AddModule(buffMod);

            var ctx = new BattleStartContext
            {
                MapId = 1,
                TickRate = 20,
                RandomSeed = 42UL,
                Players = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
            };

            _kernel.ValidateModuleDependencies();
            foreach (var mod in _kernel.Modules)
                mod.OnInstall(_kernel);
            _kernel.SortModulesByDependency();
            foreach (var mod in _kernel.Modules)
                mod.OnInitialize(_kernel, ctx);
        }

        [TearDown]
        public void TearDown()
        {
            _world?.Dispose();
        }

        private int SpawnEntity(int entityId, int campId, fp3 position, fp hp)
        {
            var store = _world.Store;
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = entityId, CampId = campId });
            store.AddComponent(id, new TransformData { Position = position });
            store.AddComponent(id, new VelocityData { Value = fp3.Zero });
            store.AddComponent(id, new AttributeData { MaxHP = hp, HP = hp });
            store.AddComponent(id, new LifeStateData { Value = LifeState.Alive });
            store.AddComponent(id, new SkillStateData());
            return id;
        }

        [Test]
        public void Movement_AppliesVelocity()
        {
            int id = SpawnEntity(1, 1, fp3.Zero, (fp)100);
            _world.Store.GetComponent<VelocityData>(id).Value = new fp3((fp)10, fp.Zero, fp.Zero);

            _world.Step(0);

            var t = _world.Store.GetComponent<TransformData>(id);
            Assert.IsTrue(t.Position.x > fp.Zero, "Entity should have moved in X direction");
        }

        [Test]
        public void MoveCommand_SetsVelocity()
        {
            int id = SpawnEntity(1, 1, fp3.Zero, (fp)100);
            var identity = _world.Store.GetComponent<EntityIdentityData>(id);

            _world.ApplyFrameInputs(0, new List<BattleCommand>
            {
                new BattleCommand
                {
                    EntityId = identity.EntityId,
                    Type = BattleCommandType.Move,
                    Direction = new fp2(fp.One, fp.Zero),
                }
            });
            _world.Step(0);

            var vel = _world.Store.GetComponent<VelocityData>(id);
            Assert.IsTrue(vel.Value.x > fp.Zero || _world.Store.GetComponent<TransformData>(id).Position.x > fp.Zero,
                "Move command should result in movement");
        }

        [Test]
        public void Skill_Cast_SpawnsHitbox_DealsDamage()
        {
            int playerId = SpawnEntity(1, 1, fp3.Zero, (fp)100);
            int enemyId = SpawnEntity(2, 2, new fp3((fp)3, fp.Zero, fp.Zero), (fp)50);

            var playerIdentity = _world.Store.GetComponent<EntityIdentityData>(playerId);

            _world.ApplyFrameInputs(0, new List<BattleCommand>
            {
                new BattleCommand
                {
                    EntityId = playerIdentity.EntityId,
                    Type = BattleCommandType.SkillCast,
                    SkillId = 1,
                }
            });

            for (int tick = 0; tick < 30; tick++)
                _world.Step(tick);

            var enemyAttr = _world.Store.GetComponent<AttributeData>(enemyId);
            Assert.IsTrue(enemyAttr.HP < (fp)50, $"Enemy should have taken damage, HP={enemyAttr.HP}");
        }

        [Test]
        public void Death_TriggersWhenHPReachesZero()
        {
            int id = SpawnEntity(1, 1, fp3.Zero, (fp)10);

            _world.Store.AddComponent(id, new DamageRequestData
            {
                AttackerId = 99,
                RawDamage = (fp)100,
            });

            _world.Step(0);

            var life = _world.Store.GetComponent<LifeStateData>(id);
            Assert.AreEqual(LifeState.Dead, life.Value);
        }

        [Test]
        public void DrainEvents_ReturnsEvents()
        {
            int id = SpawnEntity(1, 1, fp3.Zero, (fp)10);
            _world.Store.AddComponent(id, new DamageRequestData
            {
                AttackerId = 99,
                RawDamage = (fp)100,
            });

            _world.Step(0);
            var events = _world.DrainEvents();

            Assert.IsTrue(events.Count > 0, "Should have emitted at least one event");

            bool hasDamage = false;
            bool hasDeath = false;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == BattleEventType.DamageApplied) hasDamage = true;
                if (events[i].Type == BattleEventType.EntityDied) hasDeath = true;
            }
            Assert.IsTrue(hasDamage, "Should have DamageApplied event");
            Assert.IsTrue(hasDeath, "Should have EntityDied event");
        }

        [Test]
        public void ExportSnapshot_ReturnsValidSnapshot()
        {
            SpawnEntity(1, 1, fp3.Zero, (fp)100);
            SpawnEntity(2, 2, new fp3((fp)5, fp.Zero, fp.Zero), (fp)50);

            _world.Step(0);
            var snap = _world.ExportSnapshot();

            Assert.AreEqual(0, snap.Tick);
            Assert.IsNotNull(snap.Entities);
            Assert.AreEqual(2, snap.Entities.Length);
        }

        [Test]
        public void LocalSyncModule_DrivesOopWorld()
        {
            SpawnEntity(1, 1, fp3.Zero, (fp)100);
            _world.Store.GetComponent<VelocityData>(1).Value = new fp3(fp.One, fp.Zero, fp.Zero);

            var sync = _kernel.Resolve<ISyncModule>();
            sync.Update(0.1f);

            var t = _world.Store.GetComponent<TransformData>(1);
            Assert.IsTrue(t.Position.x > fp.Zero, "Sync module should have driven at least one tick");
        }

        [Test]
        public void LocalSyncModule_DispatchesEventsToEventBus()
        {
            int id = SpawnEntity(1, 1, fp3.Zero, (fp)10);
            _world.Store.AddComponent(id, new DamageRequestData
            {
                AttackerId = 99,
                RawDamage = (fp)100,
            });

            var sync = _kernel.Resolve<ISyncModule>();
            sync.Update(0.1f);

            Assert.IsTrue(_eventBus.AllEvents.Count > 0,
                "Events should be dispatched via sync module");
        }

        [Test]
        public void IBattleQuery_IsRegisteredAndWorking()
        {
            SpawnEntity(1, 1, fp3.Zero, (fp)100);
            SpawnEntity(2, 2, new fp3(fp.One, fp.Zero, fp.Zero), (fp)50);

            var query = _kernel.Resolve<IBattleQuery>();
            Assert.IsNotNull(query);

            var ids = new List<int>();
            query.GetAllEntityIds(ids);
            Assert.AreEqual(2, ids.Count);
        }

        [Test]
        public void MultipleUpdates_AccumulatesTicks()
        {
            SpawnEntity(1, 1, fp3.Zero, (fp)100);
            _world.Store.GetComponent<VelocityData>(1).Value = new fp3((fp)10, fp.Zero, fp.Zero);

            var sync = _kernel.Resolve<ISyncModule>();
            sync.Update(0.05f);
            sync.Update(0.05f);
            sync.Update(0.05f);

            var t = _world.Store.GetComponent<TransformData>(1);
            Assert.IsTrue(t.Position.x > fp.Zero, "Multiple updates should advance simulation");
        }
    }
}
