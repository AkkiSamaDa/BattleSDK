using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Combat.Buff;

namespace Battle.Oop.Combat.Buff.Tests
{
    [TestFixture]
    public class OopBuffApplySystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopBuffApplySystem _system;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = new OopSimulationConfig { TickRate = 20 },
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 1,
            };
            _system = new OopBuffApplySystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void NewBuff_AddedToSlots()
        {
            int id = CreateBuffEntity();
            _store.AddComponent(id, new BuffApplyRequestData
            {
                BuffId = 100,
                SourceEntityId = 5,
                Stacks = 1,
                DurationSecs = fp.One,
            });

            _system.OnUpdate(_ctx);

            var slots = _store.GetComponent<BuffSlotsData>(id);
            Assert.AreEqual(1, slots.Slots.Count);
            Assert.AreEqual(100, slots.Slots[0].BuffId);
            Assert.AreEqual(1, slots.Slots[0].StackCount);
            Assert.AreEqual(fp.One, slots.Slots[0].RemainingTime);
        }

        [Test]
        public void SameBuffId_StacksAndResetsTimer()
        {
            int id = CreateBuffEntity();
            var slots = _store.GetComponent<BuffSlotsData>(id);
            slots.Slots.Add(new BuffSlot { BuffId = 100, StackCount = 2, RemainingTime = (fp)3 });

            _store.AddComponent(id, new BuffApplyRequestData
            {
                BuffId = 100,
                SourceEntityId = 5,
                Stacks = 3,
                DurationSecs = (fp)5,
            });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, slots.Slots.Count);
            Assert.AreEqual(5, slots.Slots[0].StackCount);
            Assert.AreEqual((fp)5, slots.Slots[0].RemainingTime);
        }

        [Test]
        public void ZeroDuration_DefaultsToOneTickInterval()
        {
            int id = CreateBuffEntity();
            _store.AddComponent(id, new BuffApplyRequestData
            {
                BuffId = 50,
                SourceEntityId = 1,
                Stacks = 1,
                DurationSecs = fp.Zero,
            });

            _system.OnUpdate(_ctx);

            var slots = _store.GetComponent<BuffSlotsData>(id);
            fp expectedInterval = fp.One / (fp)20;
            Assert.AreEqual(expectedInterval, slots.Slots[0].RemainingTime);
        }

        [Test]
        public void Request_RemovedAfterProcessing()
        {
            int id = CreateBuffEntity();
            _store.AddComponent(id, new BuffApplyRequestData
            {
                BuffId = 1,
                SourceEntityId = 0,
                Stacks = 1,
                DurationSecs = fp.One,
            });

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<BuffApplyRequestData>(id));
        }

        [Test]
        public void EmitsBuffAddedEvent()
        {
            int id = CreateBuffEntity();
            _store.AddComponent(id, new BuffApplyRequestData
            {
                BuffId = 42,
                SourceEntityId = 7,
                Stacks = 1,
                DurationSecs = fp.One,
            });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.BuffAdded, _ctx.EventQueue[0].Type);
            Assert.AreEqual(7, _ctx.EventQueue[0].SourceId);
        }

        private int CreateBuffEntity()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = id, CampId = 0 });
            _store.AddComponent(id, new BuffSlotsData());
            return id;
        }
    }

    [TestFixture]
    public class OopBuffTickSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopBuffTickSystem _system;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = new OopSimulationConfig { TickRate = 20 },
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 1,
            };
            _system = new OopBuffTickSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void TickDecrementsRemainingTime()
        {
            int id = CreateBuffEntity();
            var slots = _store.GetComponent<BuffSlotsData>(id);
            slots.Slots.Add(new BuffSlot { BuffId = 1, StackCount = 1, RemainingTime = fp.One });

            _system.OnUpdate(_ctx);

            fp expected = fp.One - (fp.One / (fp)20);
            Assert.AreEqual(expected, slots.Slots[0].RemainingTime);
        }

        [Test]
        public void ExpiredBuff_Removed()
        {
            int id = CreateBuffEntity();
            var slots = _store.GetComponent<BuffSlotsData>(id);
            fp tickInterval = fp.One / (fp)20;
            slots.Slots.Add(new BuffSlot { BuffId = 1, StackCount = 1, RemainingTime = tickInterval });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(0, slots.Slots.Count);
        }

        [Test]
        public void ExpiredBuff_EmitsBuffRemovedEvent()
        {
            int id = CreateBuffEntity();
            var slots = _store.GetComponent<BuffSlotsData>(id);
            fp tickInterval = fp.One / (fp)20;
            slots.Slots.Add(new BuffSlot { BuffId = 99, StackCount = 1, RemainingTime = tickInterval });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.BuffRemoved, _ctx.EventQueue[0].Type);
            Assert.AreEqual(99, (int)_ctx.EventQueue[0].Data0);
        }

        [Test]
        public void MultipleBuffs_IndependentCountdown()
        {
            int id = CreateBuffEntity();
            var slots = _store.GetComponent<BuffSlotsData>(id);
            fp tickInterval = fp.One / (fp)20;
            slots.Slots.Add(new BuffSlot { BuffId = 1, StackCount = 1, RemainingTime = tickInterval });
            slots.Slots.Add(new BuffSlot { BuffId = 2, StackCount = 1, RemainingTime = fp.One });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, slots.Slots.Count);
            Assert.AreEqual(2, slots.Slots[0].BuffId);
        }

        private int CreateBuffEntity()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = id, CampId = 0 });
            _store.AddComponent(id, new BuffSlotsData());
            return id;
        }
    }

    [TestFixture]
    public class OopBuffSnapshot_Tests
    {
        [Test]
        public void Export_Import_RoundTrip()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            store.AddComponent(id, new BuffSlotsData());
            var slots = store.GetComponent<BuffSlotsData>(id);
            slots.Slots.Add(new BuffSlot { BuffId = 10, StackCount = 3, RemainingTime = (fp)2 });
            slots.Slots.Add(new BuffSlot { BuffId = 20, StackCount = 1, RemainingTime = fp.One });

            var contributor = new OopBuffSnapshotContributor();
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);
            contributor.WriteSnapshot(store, writer);

            slots.Slots.Clear();

            var snapshot = new BattleSnapshot { Tick = 1, Entities = new EntitySnapshot[0], Sections = sections };
            contributor.ReadSnapshot(snapshot, store);

            Assert.AreEqual(2, slots.Slots.Count);
            Assert.AreEqual(10, slots.Slots[0].BuffId);
            Assert.AreEqual(3, slots.Slots[0].StackCount);
            Assert.AreEqual((fp)2, slots.Slots[0].RemainingTime);
            Assert.AreEqual(20, slots.Slots[1].BuffId);
        }
    }
}
