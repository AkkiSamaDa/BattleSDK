using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;
using Battle.Oop.Combat.Attribute;
using Battle.Oop.Combat.Hitbox;

namespace Battle.Oop.Combat.Hitbox.Tests
{
    [TestFixture]
    public class OopHitboxLifetimeSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopHitboxLifetimeSystem _system;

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
                CurrentTick = 2,
            };
            _system = new OopHitboxLifetimeSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void ExpiredHitbox_Destroyed()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new HitboxData { ValidTick = 1 });

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.EntityExists(id));
        }

        [Test]
        public void CurrentTickHitbox_NotDestroyed()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new HitboxData { ValidTick = 2 });

            _system.OnUpdate(_ctx);

            Assert.IsTrue(_store.EntityExists(id));
        }

        [Test]
        public void ClearsHitResultTag_FromPreviousTick()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            _store.AddComponent(id, new TransformData());
            _store.AddComponent(id, new HitboxHitResultTag());

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<HitboxHitResultTag>(id));
        }
    }

    [TestFixture]
    public class OopHitDetectSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopHitDetectSystem _system;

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
            _system = new OopHitDetectSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void AABB_Hit_WritesDamageRequest()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)5, (fp)5, (fp)5), damage: (fp)30);
            int target = CreateTarget(entityId: 2, position: new fp3((fp)3, fp.Zero, fp.Zero));

            _system.OnUpdate(_ctx);

            Assert.IsTrue(_store.HasComponent<DamageRequestData>(target));
            Assert.AreEqual((fp)30, _store.GetComponent<DamageRequestData>(target).RawDamage);
            Assert.AreEqual(1, _store.GetComponent<DamageRequestData>(target).AttackerId);
        }

        [Test]
        public void SelfExcluded()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)10, (fp)10, (fp)10), damage: (fp)50);
            int self = CreateTarget(entityId: 1, position: fp3.Zero);

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<DamageRequestData>(self));
        }

        [Test]
        public void AlreadyTagged_Excluded()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)10, (fp)10, (fp)10), damage: (fp)50);
            int target = CreateTarget(entityId: 2, position: fp3.Zero);
            _store.AddComponent(target, new HitboxHitResultTag());

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<DamageRequestData>(target));
        }

        [Test]
        public void OutOfRange_NoDamage()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)2, (fp)2, (fp)2), damage: (fp)10);
            int target = CreateTarget(entityId: 2, position: new fp3((fp)10, fp.Zero, fp.Zero));

            _system.OnUpdate(_ctx);

            Assert.IsFalse(_store.HasComponent<DamageRequestData>(target));
        }

        [Test]
        public void EmitsHitConfirmedEvent()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)5, (fp)5, (fp)5), damage: (fp)10);
            CreateTarget(entityId: 2, position: fp3.Zero);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.HitConfirmed, _ctx.EventQueue[0].Type);
            Assert.AreEqual(1, _ctx.EventQueue[0].SourceId);
            Assert.AreEqual(2, _ctx.EventQueue[0].TargetId);
        }

        [Test]
        public void AddsHitboxHitResultTag()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)5, (fp)5, (fp)5), damage: (fp)10);
            int target = CreateTarget(entityId: 2, position: fp3.Zero);

            _system.OnUpdate(_ctx);

            Assert.IsTrue(_store.HasComponent<HitboxHitResultTag>(target));
        }

        [Test]
        public void MultipleTargets_AllHit()
        {
            CreateHitbox(ownerId: 1, center: fp3.Zero, halfExtents: new fp3((fp)10, (fp)10, (fp)10), damage: (fp)5);
            int t1 = CreateTarget(entityId: 2, position: new fp3(fp.One, fp.Zero, fp.Zero));
            int t2 = CreateTarget(entityId: 3, position: new fp3(-fp.One, fp.Zero, fp.Zero));

            _system.OnUpdate(_ctx);

            Assert.IsTrue(_store.HasComponent<DamageRequestData>(t1));
            Assert.IsTrue(_store.HasComponent<DamageRequestData>(t2));
            Assert.AreEqual(2, _ctx.EventQueue.Count);
        }

        private void CreateHitbox(int ownerId, fp3 center, fp3 halfExtents, fp damage)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new HitboxData
            {
                OwnerId = ownerId,
                Center = center,
                HalfExtents = halfExtents,
                Damage = damage,
                ValidTick = _ctx.CurrentTick,
            });
        }

        private int CreateTarget(int entityId, fp3 position)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = entityId, CampId = 0 });
            _store.AddComponent(id, new TransformData { Position = position });
            return id;
        }
    }
}
