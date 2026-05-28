using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Combat.Attribute;

namespace Battle.Oop.Combat.Attribute.Tests
{
    [TestFixture]
    public class OopDamageApplySystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopDamageApplySystem _system;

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
            _system = new OopDamageApplySystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void NormalDamage_SubtractsHP()
        {
            int id = CreateCombatEntity(100);
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = (fp)30 });

            _system.OnUpdate(_ctx);

            Assert.AreEqual((fp)70, _store.GetComponent<AttributeData>(id).HP);
        }

        [Test]
        public void HP_ClampsToZero()
        {
            int id = CreateCombatEntity(50);
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = (fp)80 });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(fp.Zero, _store.GetComponent<AttributeData>(id).HP);
        }

        [Test]
        public void DeadEntity_Skipped()
        {
            int id = CreateCombatEntity(100);
            _store.GetComponent<LifeStateData>(id).Value = LifeState.Dead;
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = (fp)50 });

            _system.OnUpdate(_ctx);

            // HP unchanged
            Assert.AreEqual((fp)100, _store.GetComponent<AttributeData>(id).HP);
        }

        [Test]
        public void DamageRequest_RemovedAfterProcessing()
        {
            int id = CreateCombatEntity(100);
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = (fp)10 });

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<DamageRequestData>(id));
        }

        [Test]
        public void DamageRequest_RemovedEvenForDeadEntity()
        {
            int id = CreateCombatEntity(100);
            _store.GetComponent<LifeStateData>(id).Value = LifeState.Dead;
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = (fp)10 });

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<DamageRequestData>(id));
        }

        [Test]
        public void EmitsDamageAppliedEvent()
        {
            int id = CreateCombatEntity(100);
            _store.AddComponent(id, new DamageRequestData { AttackerId = 5, RawDamage = (fp)25 });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.DamageApplied, _ctx.EventQueue[0].Type);
            Assert.AreEqual(5, _ctx.EventQueue[0].SourceId);
        }

        [Test]
        public void NegativeDamage_ClampedToZero()
        {
            int id = CreateCombatEntity(100);
            _store.AddComponent(id, new DamageRequestData { AttackerId = 99, RawDamage = -(fp)10 });

            _system.OnUpdate(_ctx);

            // Negative damage → 0 actual damage → HP unchanged
            Assert.AreEqual((fp)100, _store.GetComponent<AttributeData>(id).HP);
        }

        private int CreateCombatEntity(int hp)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = id, CampId = 0 });
            _store.AddComponent(id, new AttributeData { MaxHP = (fp)hp, HP = (fp)hp });
            _store.AddComponent(id, new LifeStateData { Value = LifeState.Alive });
            return id;
        }
    }

    [TestFixture]
    public class OopDeathSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopDeathSystem _system;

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
            _system = new OopDeathSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void HPZero_TransitionsToDead()
        {
            int id = CreateCombatEntity(0);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(LifeState.Dead, _store.GetComponent<LifeStateData>(id).Value);
        }

        [Test]
        public void HPPositive_StaysAlive()
        {
            int id = CreateCombatEntity(50);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(LifeState.Alive, _store.GetComponent<LifeStateData>(id).Value);
        }

        [Test]
        public void AlreadyDead_NoDoubleTransition()
        {
            int id = CreateCombatEntity(0);
            _store.GetComponent<LifeStateData>(id).Value = LifeState.Dead;

            _system.OnUpdate(_ctx);

            // No event emitted for already-dead
            Assert.AreEqual(0, _ctx.EventQueue.Count);
        }

        [Test]
        public void Respawning_NotKilled()
        {
            int id = CreateCombatEntity(0);
            _store.GetComponent<LifeStateData>(id).Value = LifeState.Respawning;

            _system.OnUpdate(_ctx);

            Assert.AreEqual(LifeState.Respawning, _store.GetComponent<LifeStateData>(id).Value);
            Assert.AreEqual(0, _ctx.EventQueue.Count);
        }

        [Test]
        public void EmitsEntityDiedEvent()
        {
            int id = CreateCombatEntity(0);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.EntityDied, _ctx.EventQueue[0].Type);
        }

        private int CreateCombatEntity(int hp)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = id, CampId = 0 });
            _store.AddComponent(id, new AttributeData { MaxHP = (fp)100, HP = (fp)hp });
            _store.AddComponent(id, new LifeStateData { Value = LifeState.Alive });
            return id;
        }
    }

    [TestFixture]
    public class OopAttributeSnapshot_Tests
    {
        [Test]
        public void Export_Import_RoundTrip()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            store.AddComponent(id, new AttributeData { MaxHP = (fp)100, HP = (fp)75, Shield = (fp)20 });
            store.AddComponent(id, new LifeStateData { Value = LifeState.Alive });
            store.AddComponent(id, new StatTagsData { Bitmask = (uint)StatTag.Stunned });

            var contributor = new OopAttributeSnapshotContributor();
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);
            contributor.WriteSnapshot(store, writer);

            // Modify state
            store.GetComponent<AttributeData>(id).HP = fp.Zero;
            store.GetComponent<LifeStateData>(id).Value = LifeState.Dead;
            store.GetComponent<StatTagsData>(id).Bitmask = 0;

            // Import
            var snapshot = new BattleSnapshot { Tick = 1, Entities = new EntitySnapshot[0], Sections = sections };
            contributor.ReadSnapshot(snapshot, store);

            Assert.AreEqual((fp)75, store.GetComponent<AttributeData>(id).HP);
            Assert.AreEqual((fp)20, store.GetComponent<AttributeData>(id).Shield);
            Assert.AreEqual(LifeState.Alive, store.GetComponent<LifeStateData>(id).Value);
            Assert.AreEqual((uint)StatTag.Stunned, store.GetComponent<StatTagsData>(id).Bitmask);
        }
    }

    [TestFixture]
    public class OopAttribute_Integration_Tests
    {
        [Test]
        public void DamageThenDeath_FullChain()
        {
            var store = new OopEntityStore();
            var config = new OopSimulationConfig { TickRate = 20 };
            var ctx = new OopSystemContext
            {
                Store = store,
                Config = config,
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 1,
            };

            var group = new OopSystemGroup("CombatDamage");
            group.AddSystem(new OopDamageApplySystem());
            group.AddSystem(new OopDeathSystem());
            group.OnCreate(ctx);

            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1, CampId = 0 });
            store.AddComponent(id, new AttributeData { MaxHP = (fp)100, HP = (fp)100 });
            store.AddComponent(id, new LifeStateData());

            // Apply lethal damage
            store.AddComponent(id, new DamageRequestData { AttackerId = 2, RawDamage = (fp)100 });
            group.OnUpdate(ctx);

            Assert.AreEqual(fp.Zero, store.GetComponent<AttributeData>(id).HP);
            Assert.AreEqual(LifeState.Dead, store.GetComponent<LifeStateData>(id).Value);
            Assert.AreEqual(2, ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.DamageApplied, ctx.EventQueue[0].Type);
            Assert.AreEqual(BattleEventType.EntityDied, ctx.EventQueue[1].Type);
        }
    }
}
