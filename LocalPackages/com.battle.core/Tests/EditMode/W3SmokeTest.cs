using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using Battle.Core;
using Battle.Sync.Local;
using Battle.ECS.Movement;
using Battle.Combat.Attribute;

namespace Battle.Core.Tests
{
    // W3 验收：移动系统、伤害系统、死亡系统端到端跑通
    public class W3SmokeTest
    {
        // ── test helpers ─────────────────────────────────────────────────────

        private sealed class NullCommandSource : ICommandSource
        {
            public void Dequeue(List<BattleCommand> output) { }
        }

        // Capturing EventBus: registered in Phase 0 so RegisterIfAbsent skips the default.
        private sealed class CapturingEventBus : IBattleEventBus
        {
            public readonly List<BattleEventData> All = new List<BattleEventData>();

            public void Subscribe(BattleEventType type, Action<BattleEvent> handler)   { }
            public void Unsubscribe(BattleEventType type, Action<BattleEvent> handler) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events)
            {
                foreach (var ev in events) All.Add(ev);
            }

            public bool HasEvent(BattleEventType type, int targetId)
            {
                foreach (var ev in All)
                    if (ev.Type == type && ev.TargetId == targetId) return true;
                return false;
            }
        }

        private static (BattleSession session, CapturingEventBus bus) BuildSession()
        {
            var bus = new CapturingEventBus();
            var session = BattleBootstrap.Build(new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId      = 1,
                    TickRate   = 20,
                    RandomSeed = 1UL,
                    Players    = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                },
                KernelConfigurator = kernel =>
                {
                    // Phase 0: register capturing bus BEFORE RegisterIfAbsent runs in Phase 1.
                    kernel.Register<IBattleEventBus>(bus);

                    kernel.AddModule(new LocalSyncModule());
                    kernel.AddModule(new MovementModule());
                    kernel.AddModule(new AttributeModule());
                    kernel.Register<ICommandSource>(new NullCommandSource());
                },
            });
            return (session, bus);
        }

        // ── Movement ──────────────────────────────────────────────────────────

        [Test]
        public void MoveSystem_AdvancesPosition_ByVelocityTimesTickInterval()
        {
            var (session, _) = BuildSession();
            var em = session.World.GetEntityManager();

            var entity = em.CreateEntity(
                typeof(TransformComponent),
                typeof(VelocityComponent));

            em.SetComponentData(entity, new TransformComponent { Position = fp3.Zero, PrevPosition = fp3.Zero });
            em.SetComponentData(entity, new VelocityComponent { Value = fp3.UnitX }); // 1 u/s along X

            session.Start();
            session.Update(0.05f); // one tick, TickRate=20, tickInterval=0.05 s

            var t = em.GetComponentData<TransformComponent>(entity);
            fp expected = fp.One / (fp)20; // 0.05 fp

            Assert.AreEqual(expected, t.Position.x, "X should advance by velocity * tickInterval");
            Assert.AreEqual(fp3.Zero, t.PrevPosition, "PrevPosition should be the pre-tick position");

            session.Dispose();
        }

        // ── Damage ───────────────────────────────────────────────────────────

        [Test]
        public void DamageApplySystem_ReducesHP_AndEmitsDamageAppliedEvent()
        {
            var (session, bus) = BuildSession();
            var em = session.World.GetEntityManager();

            fp startHp = (fp)100;
            fp damage  = (fp)30;

            var entity = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent),
                typeof(DamageRequestComponent));

            em.SetComponentData(entity, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
            em.SetComponentData(entity, new AttributeComponent { MaxHP = startHp, HP = startHp });
            em.SetComponentData(entity, new LifeStateComponent { Value = LifeState.Alive });
            em.SetComponentData(entity, new DamageRequestComponent { AttackerId = 2, RawDamage = damage });

            session.Start();
            session.Update(0.05f);

            var attr = em.GetComponentData<AttributeComponent>(entity);
            Assert.AreEqual(startHp - damage, attr.HP, "HP should be reduced by damage");
            Assert.IsFalse(em.HasComponent<DamageRequestComponent>(entity),
                "DamageRequestComponent should be removed after processing");
            Assert.IsTrue(bus.HasEvent(BattleEventType.DamageApplied, 1),
                "DamageApplied event should be dispatched");

            session.Dispose();
        }

        // ── Death ─────────────────────────────────────────────────────────────

        [Test]
        public void DeathSystem_TransitionsToDead_AndEmitsEntityDiedEvent()
        {
            var (session, bus) = BuildSession();
            var em = session.World.GetEntityManager();

            var entity = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent),
                typeof(DamageRequestComponent));

            em.SetComponentData(entity, new EntityIdentityComponent { EntityId = 3, CampId = 1 });
            em.SetComponentData(entity, new AttributeComponent { MaxHP = (fp)50, HP = (fp)50 });
            em.SetComponentData(entity, new LifeStateComponent { Value = LifeState.Alive });
            em.SetComponentData(entity, new DamageRequestComponent { AttackerId = 0, RawDamage = (fp)50 });

            session.Start();
            session.Update(0.05f);

            var life = em.GetComponentData<LifeStateComponent>(entity);
            Assert.AreEqual(LifeState.Dead, life.Value, "Should transition to Dead when HP hits 0");
            Assert.IsTrue(bus.HasEvent(BattleEventType.EntityDied, 3),
                "EntityDied event should be dispatched");

            session.Dispose();
        }
    }
}
