using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Core.Tests
{
    [TestFixture]
    public class OopEntityStore_Tests
    {
        private OopEntityStore _store;

        [SetUp]
        public void SetUp() => _store = new OopEntityStore();

        [Test]
        public void CreateEntity_ReturnsUniqueIds()
        {
            int a = _store.CreateEntity();
            int b = _store.CreateEntity();
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void EntityExists_ReturnsTrueForCreated()
        {
            int id = _store.CreateEntity();
            Assert.IsTrue(_store.EntityExists(id));
        }

        [Test]
        public void DestroyEntity_RemovesEntity()
        {
            int id = _store.CreateEntity();
            _store.DestroyEntity(id);
            Assert.IsFalse(_store.EntityExists(id));
        }

        [Test]
        public void DestroyEntity_RemovesAllComponents()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { CampId = 1 });
            _store.DestroyEntity(id);
            Assert.IsFalse(_store.EntityExists(id));
        }

        [Test]
        public void AddComponent_GetComponent_RoundTrip()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { CampId = 3 });
            var comp = _store.GetComponent<EntityIdentityData>(id);
            Assert.AreEqual(3, comp.CampId);
        }

        [Test]
        public void HasComponent_ReturnsFalseWhenNotAdded()
        {
            int id = _store.CreateEntity();
            Assert.IsFalse(_store.HasComponent<EntityIdentityData>(id));
        }

        [Test]
        public void RemoveComponent_MakesHasReturnFalse()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData());
            _store.RemoveComponent<EntityIdentityData>(id);
            Assert.IsFalse(_store.HasComponent<EntityIdentityData>(id));
        }

        [Test]
        public void SetComponent_OverwritesExisting()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { CampId = 1 });
            _store.SetComponent(id, new EntityIdentityData { CampId = 9 });
            Assert.AreEqual(9, _store.GetComponent<EntityIdentityData>(id).CampId);
        }

        [Test]
        public void Query_ReturnsOnlyEntitiesWithComponent()
        {
            int a = _store.CreateEntity();
            int b = _store.CreateEntity();
            _store.AddComponent(a, new EntityIdentityData());
            var result = _store.Query<EntityIdentityData>();
            Assert.Contains(a, (System.Collections.ICollection)result);
            Assert.IsFalse(((System.Collections.IList)result).Contains(b));
        }

        [Test]
        public void Query_ReturnsSnapshotCopy_SafeToModifyDuringIteration()
        {
            int a = _store.CreateEntity();
            _store.AddComponent(a, new EntityIdentityData());
            var result = _store.Query<EntityIdentityData>();

            // Modify store during iteration — should not throw
            Assert.DoesNotThrow(() =>
            {
                foreach (var id in result)
                {
                    int newId = _store.CreateEntity();
                    _store.AddComponent(newId, new EntityIdentityData());
                }
            });
        }

        [Test]
        public void GetAllEntityIds_ReturnsAllCreated()
        {
            int a = _store.CreateEntity();
            int b = _store.CreateEntity();
            var all = _store.GetAllEntityIds();
            Assert.AreEqual(2, all.Count);
            Assert.Contains(a, (System.Collections.ICollection)all);
            Assert.Contains(b, (System.Collections.ICollection)all);
        }

        [Test]
        public void AddComponent_Duplicate_Throws()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData());
            Assert.Throws<InvalidOperationException>(() =>
                _store.AddComponent(id, new EntityIdentityData()));
        }
    }

    [TestFixture]
    public class OopSystemGroup_Tests
    {
        private class CountingSystem : IOopSystem
        {
            public int CreateCount;
            public int UpdateCount;
            public int DestroyCount;

            public void OnCreate(OopSystemContext ctx) => CreateCount++;
            public void OnUpdate(OopSystemContext ctx) => UpdateCount++;
            public void OnDestroy(OopSystemContext ctx) => DestroyCount++;
        }

        [Test]
        public void Group_CallsOnCreateOnAllSystems()
        {
            var group = new OopSystemGroup("test");
            var s1 = new CountingSystem();
            var s2 = new CountingSystem();
            group.AddSystem(s1);
            group.AddSystem(s2);

            var ctx = CreateContext();
            group.OnCreate(ctx);

            Assert.AreEqual(1, s1.CreateCount);
            Assert.AreEqual(1, s2.CreateCount);
        }

        [Test]
        public void Group_CallsOnUpdateInOrder()
        {
            var order = new List<string>();
            var group = new OopSystemGroup("test");
            group.AddSystem(new OrderTracker("A", order));
            group.AddSystem(new OrderTracker("B", order));

            var ctx = CreateContext();
            group.OnCreate(ctx);
            group.OnUpdate(ctx);

            Assert.AreEqual(new List<string> { "A", "B" }, order);
        }

        [Test]
        public void Group_OnDestroy_ReverseOrder()
        {
            var order = new List<string>();
            var group = new OopSystemGroup("test");
            group.AddSystem(new DestroyTracker("A", order));
            group.AddSystem(new DestroyTracker("B", order));

            var ctx = CreateContext();
            group.OnCreate(ctx);
            group.OnDestroy(ctx);

            Assert.AreEqual(new List<string> { "B", "A" }, order);
        }

        private class OrderTracker : IOopSystem
        {
            private readonly string _name;
            private readonly List<string> _log;
            public OrderTracker(string name, List<string> log) { _name = name; _log = log; }
            public void OnCreate(OopSystemContext ctx) { }
            public void OnUpdate(OopSystemContext ctx) => _log.Add(_name);
            public void OnDestroy(OopSystemContext ctx) { }
        }

        private class DestroyTracker : IOopSystem
        {
            private readonly string _name;
            private readonly List<string> _log;
            public DestroyTracker(string name, List<string> log) { _name = name; _log = log; }
            public void OnCreate(OopSystemContext ctx) { }
            public void OnUpdate(OopSystemContext ctx) { }
            public void OnDestroy(OopSystemContext ctx) => _log.Add(_name);
        }

        private static OopSystemContext CreateContext()
        {
            return new OopSystemContext
            {
                Store = new OopEntityStore(),
                Config = new OopSimulationConfig(),
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 0,
            };
        }
    }

    [TestFixture]
    public class BattleWorldOop_Tests
    {
        private BattleWorldOop _world;

        [SetUp]
        public void SetUp()
        {
            _world = new BattleWorldOop(new OopSimulationConfig { TickRate = 20 });
        }

        [TearDown]
        public void TearDown() => _world.Dispose();

        [Test]
        public void Step_UpdatesCurrentTick()
        {
            _world.Step(5);
            Assert.AreEqual(5, _world.Context.CurrentTick);
        }

        [Test]
        public void Step_InvokesSystemUpdate()
        {
            var counter = new UpdateCounter();
            var group = new OopSystemGroup("main");
            group.AddSystem(counter);
            _world.AddGroup(group);

            _world.Step(1);
            _world.Step(2);

            Assert.AreEqual(2, counter.Count);
        }

        [Test]
        public void ApplyFrameInputs_CommandsVisibleInStep()
        {
            var reader = new CommandReader();
            var group = new OopSystemGroup("main");
            group.AddSystem(reader);
            _world.AddGroup(group);

            var cmds = new List<BattleCommand>
            {
                new BattleCommand { Type = BattleCommandType.Move },
                new BattleCommand { Type = BattleCommandType.SkillCast },
            };
            _world.ApplyFrameInputs(1, cmds);
            _world.Step(1);

            Assert.AreEqual(2, reader.LastCommandCount);
        }

        [Test]
        public void ApplyFrameInputs_ClearedAfterStep()
        {
            var reader = new CommandReader();
            var group = new OopSystemGroup("main");
            group.AddSystem(reader);
            _world.AddGroup(group);

            _world.ApplyFrameInputs(1, new List<BattleCommand> { new BattleCommand() });
            _world.Step(1);
            _world.Step(2);

            Assert.AreEqual(0, reader.LastCommandCount);
        }

        [Test]
        public void DrainEvents_ReturnsEmptyByDefault()
        {
            var events = _world.DrainEvents();
            Assert.AreEqual(0, events.Count);
        }

        [Test]
        public void DrainEvents_ReturnsEventsProducedBySystem()
        {
            var producer = new EventProducer();
            var group = new OopSystemGroup("main");
            group.AddSystem(producer);
            _world.AddGroup(group);

            _world.Step(1);
            var events = _world.DrainEvents();

            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(42, events[0].SourceId);
        }

        [Test]
        public void DrainEvents_ClearsAfterDrain()
        {
            var producer = new EventProducer();
            var group = new OopSystemGroup("main");
            group.AddSystem(producer);
            _world.AddGroup(group);

            _world.Step(1);
            _world.DrainEvents();
            var second = _world.DrainEvents();

            Assert.AreEqual(0, second.Count);
        }

        [Test]
        public void ExportSnapshot_ContainsEntities()
        {
            int id = _world.Store.CreateEntity();
            _world.Store.AddComponent(id, new EntityIdentityData { CampId = 7 });
            _world.Step(3);

            var snap = _world.ExportSnapshot();
            Assert.AreEqual(3, snap.Tick);
            Assert.AreEqual(1, snap.Entities.Length);
            Assert.AreEqual(7, snap.Entities[0].CampId);
        }

        [Test]
        public void Dispose_ThrowsOnSubsequentStep()
        {
            _world.Dispose();
            Assert.Throws<ObjectDisposedException>(() => _world.Step(1));
        }

        [Test]
        public void Dispose_CalledTwice_NoThrow()
        {
            _world.Dispose();
            Assert.DoesNotThrow(() => _world.Dispose());
        }

        private class UpdateCounter : IOopSystem
        {
            public int Count;
            public void OnCreate(OopSystemContext ctx) { }
            public void OnUpdate(OopSystemContext ctx) => Count++;
            public void OnDestroy(OopSystemContext ctx) { }
        }

        private class CommandReader : IOopSystem
        {
            public int LastCommandCount;
            public void OnCreate(OopSystemContext ctx) { }
            public void OnUpdate(OopSystemContext ctx) => LastCommandCount = ctx.FrameCommands.Count;
            public void OnDestroy(OopSystemContext ctx) { }
        }

        private class EventProducer : IOopSystem
        {
            public void OnCreate(OopSystemContext ctx) { }
            public void OnUpdate(OopSystemContext ctx)
            {
                ctx.EventQueue.Add(new BattleEventData { Type = BattleEventType.HitConfirmed, SourceId = 42 });
            }
            public void OnDestroy(OopSystemContext ctx) { }
        }
    }

    [TestFixture]
    public class OopBattleQueryImpl_Tests
    {
        [Test]
        public void CurrentTick_ReflectsContext()
        {
            var ctx = CreateContext();
            var query = new OopBattleQueryImpl(ctx);
            ctx.CurrentTick = 10;
            Assert.AreEqual(10, query.CurrentTick);
        }

        [Test]
        public void GetAllEntityIds_PopulatesOutput()
        {
            var store = new OopEntityStore();
            int a = store.CreateEntity();
            int b = store.CreateEntity();
            var ctx = CreateContext(store);
            var query = new OopBattleQueryImpl(ctx);

            var output = new List<int>();
            query.GetAllEntityIds(output);

            Assert.AreEqual(2, output.Count);
            Assert.Contains(a, output);
            Assert.Contains(b, output);
        }

        [Test]
        public void GetBuffs_ReturnsEmptyInPhase2()
        {
            var ctx = CreateContext();
            var query = new OopBattleQueryImpl(ctx);
            var buffs = query.GetBuffs(1);
            Assert.AreEqual(0, buffs.Count);
        }

        [Test]
        public void GetSkillState_ReturnsNullInPhase2()
        {
            var ctx = CreateContext();
            var query = new OopBattleQueryImpl(ctx);
            Assert.IsNull(query.GetSkillState(1));
        }

        private static OopSystemContext CreateContext(OopEntityStore store = null)
        {
            store = store ?? new OopEntityStore();
            return new OopSystemContext
            {
                Store = store,
                Config = new OopSimulationConfig(),
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 0,
            };
        }
    }

    [TestFixture]
    public class OopBattleBootstrap_Tests
    {
        [Test]
        public void Build_RegistersWorldInKernel()
        {
            var kernel = new BattleKernel();
            var bootstrap = new OopBattleBootstrap(kernel, new OopSimulationConfig());
            var world = bootstrap.Build();

            Assert.AreSame(world, kernel.Resolve<IBattleWorld>());
        }

        [Test]
        public void Build_RegistersStoreInKernel()
        {
            var kernel = new BattleKernel();
            var bootstrap = new OopBattleBootstrap(kernel, new OopSimulationConfig());
            var world = bootstrap.Build();

            var store = kernel.Resolve<IEntityStore>();
            Assert.AreSame(world.Store, store);
        }

        [Test]
        public void Build_RegistersQueryInKernel()
        {
            var kernel = new BattleKernel();
            var bootstrap = new OopBattleBootstrap(kernel, new OopSimulationConfig());
            bootstrap.Build();

            Assert.DoesNotThrow(() => kernel.Resolve<IBattleQuery>());
        }

        [Test]
        public void Build_InvokesConfigurators()
        {
            var kernel = new BattleKernel();
            var bootstrap = new OopBattleBootstrap(kernel, new OopSimulationConfig());
            bool called = false;
            bootstrap.AddWorldConfigurator(w =>
            {
                called = true;
                var group = new OopSystemGroup("test");
                w.AddGroup(group);
            });

            bootstrap.Build();
            Assert.IsTrue(called);
        }
    }

    [TestFixture]
    public class OopSnapshotHelper_Tests
    {
        [Test]
        public void Export_CapturesEntitiesWithIdentity()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { CampId = 5 });

            var snap = OopSnapshotHelper.Export(store, 10, Array.Empty<ISnapshotContributor>());

            Assert.AreEqual(10, snap.Tick);
            Assert.AreEqual(1, snap.Entities.Length);
            Assert.AreEqual(5, snap.Entities[0].CampId);
        }

        [Test]
        public void Export_CallsContributors()
        {
            var store = new OopEntityStore();
            store.CreateEntity();
            var contributor = new FakeContributor();

            OopSnapshotHelper.Export(store, 1, new ISnapshotContributor[] { contributor });

            Assert.IsTrue(contributor.WriteCalled);
        }

        [Test]
        public void Import_CallsContributors()
        {
            var store = new OopEntityStore();
            var snap = new BattleSnapshot { Tick = 1, Entities = new EntitySnapshot[0] };
            var contributor = new FakeContributor();

            OopSnapshotHelper.Import(snap, store, new ISnapshotContributor[] { contributor });

            Assert.IsTrue(contributor.ReadCalled);
        }

        private class FakeContributor : ISnapshotContributor
        {
            public bool WriteCalled;
            public bool ReadCalled;
            public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer) => WriteCalled = true;
            public void ReadSnapshot(BattleSnapshot snapshot, IEntityStore store) => ReadCalled = true;
        }
    }
}
