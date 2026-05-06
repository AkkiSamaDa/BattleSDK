using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using Battle.Core;
using Battle.Sync.Local;
using Battle.ECS.Movement;
using Battle.Combat.Attribute;
using Battle.Combat.Skill;
using Battle.Combat.Buff;
using Battle.Combat.Hitbox;

namespace Battle.Core.Tests
{
    // W4 验收：技能施放、命中伤害链、Buff 生命周期端到端跑通
    public class W4SmokeTest
    {
        // ── test helpers ─────────────────────────────────────────────────────

        private sealed class CapturingEventBus : IBattleEventBus
        {
            public readonly List<BattleEventData> All = new List<BattleEventData>();
            public void Subscribe(BattleEventType t, Action<BattleEvent> h)   { }
            public void Unsubscribe(BattleEventType t, Action<BattleEvent> h) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events)
            {
                foreach (var ev in events) All.Add(ev);
            }
            public bool HasEvent(BattleEventType type) =>
                All.Exists(e => e.Type == type);
            public bool HasEvent(BattleEventType type, int targetId) =>
                All.Exists(e => e.Type == type && e.TargetId == targetId);
            public bool HasEvent(BattleEventType type, int sourceId, int targetId) =>
                All.Exists(e => e.Type == type && e.SourceId == sourceId && e.TargetId == targetId);
        }

        private sealed class InjectCommandSource : ICommandSource
        {
            private readonly List<BattleCommand> _pending = new List<BattleCommand>();
            public void Enqueue(BattleCommand cmd) => _pending.Add(cmd);
            public void Dequeue(List<BattleCommand> output)
            {
                output.AddRange(_pending);
                _pending.Clear();
            }
        }

        private static (BattleSession session, CapturingEventBus bus, InjectCommandSource cmds)
            BuildSession()
        {
            var bus  = new CapturingEventBus();
            var cmds = new InjectCommandSource();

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
                    kernel.Register<IBattleEventBus>(bus);
                    // Module order controls system execution order inside BattleWorldGroup.
                    // Desired: Move → Skill → HitboxDetect → DamageApply → Death → Buff
                    kernel.AddModule(new LocalSyncModule());
                    kernel.AddModule(new MovementModule());
                    kernel.AddModule(new SkillModule());
                    kernel.AddModule(new HitboxModule());
                    kernel.AddModule(new AttributeModule());
                    kernel.AddModule(new BuffModule());
                    kernel.Register<ICommandSource>(cmds);
                },
            });

            return (session, bus, cmds);
        }

        // ── Skill ─────────────────────────────────────────────────────────────

        [Test]
        public void SkillCastSystem_StartsCast_AndEmitsSkillStartedEvent()
        {
            var (session, bus, cmds) = BuildSession();
            var em = session.World.GetEntityManager();

            var caster = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(SkillStateComponent));
            em.AddBuffer<CooldownBufferElement>(caster);

            em.SetComponentData(caster, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
            em.SetComponentData(caster, new SkillStateComponent { Phase = SkillPhase.Idle });

            // Queue a SkillCast command before the first Update.
            cmds.Enqueue(new BattleCommand
            {
                EntityId = 1,
                SkillId  = 42,
                Type     = BattleCommandType.SkillCast,
            });

            session.Start();
            session.Update(0.05f);   // fires tick 0

            var skill = em.GetComponentData<SkillStateComponent>(caster);
            Assert.AreEqual(SkillPhase.Casting, skill.Phase,
                "Phase should be Casting after SkillCast command");
            Assert.AreEqual(42, skill.ActiveSkillId,
                "ActiveSkillId should match command.SkillId");
            Assert.IsTrue(bus.HasEvent(BattleEventType.SkillStarted),
                "SkillStarted event should be dispatched");

            session.Dispose();
        }

        // ── Hitbox → Damage chain ─────────────────────────────────────────────

        [Test]
        public void HitDetectSystem_TriggersHitAndDamage_WhenTargetInside()
        {
            var (session, bus, _) = BuildSession();
            var em = session.World.GetEntityManager();

            // Target: stands at origin with full HP.
            var target = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(TransformComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent));

            em.SetComponentData(target, new EntityIdentityComponent { EntityId = 2, CampId = 2 });
            em.SetComponentData(target, new TransformComponent { Position = fp3.Zero });
            em.SetComponentData(target, new AttributeComponent { MaxHP = (fp)100, HP = (fp)100 });
            em.SetComponentData(target, new LifeStateComponent { Value = LifeState.Alive });

            // Hitbox: centred at origin, 5-unit half-extents, deals 30 damage.
            var hitboxEntity = em.CreateEntity(typeof(HitboxComponent));
            em.SetComponentData(hitboxEntity, new HitboxComponent
            {
                OwnerId     = 1,
                Center      = fp3.Zero,
                HalfExtents = new fp3((fp)5, (fp)5, (fp)5),
                Damage      = (fp)30,
                ValidTick   = 0,
            });

            session.Start();
            session.Update(0.05f);   // tick 0: detect → apply damage

            Assert.IsTrue(bus.HasEvent(BattleEventType.HitConfirmed),
                "HitConfirmed event should be dispatched");
            Assert.IsTrue(bus.HasEvent(BattleEventType.DamageApplied, 2),
                "DamageApplied event should target entity 2");

            var attr = em.GetComponentData<AttributeComponent>(target);
            Assert.AreEqual((fp)70, attr.HP,
                "HP should be 100 - 30 = 70 after hit");

            session.Dispose();
        }

        // ── Buff lifecycle ─────────────────────────────────────────────────────

        [Test]
        public void BuffSystem_AddsAndRemovesBuff_AfterDurationExpires()
        {
            var (session, bus, _) = BuildSession();
            var em = session.World.GetEntityManager();

            var target = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(BuffApplyRequestComponent));
            em.AddBuffer<BuffSlotElement>(target);

            em.SetComponentData(target, new EntityIdentityComponent { EntityId = 5, CampId = 1 });
            fp tickInterval = fp.One / (fp)20;
            em.SetComponentData(target, new BuffApplyRequestComponent
            {
                BuffId         = 7,
                SourceEntityId = 0,
                Stacks         = 1,
                DurationSecs   = tickInterval * (fp)2,  // exactly 2 tick intervals
            });

            session.Start();
            session.Update(0.05f);   // tick 0: apply → BuffAdded; remaining 0.1→0.05

            Assert.IsTrue(bus.HasEvent(BattleEventType.BuffAdded, 5),
                "BuffAdded event should be dispatched after apply");
            var slots = em.GetBuffer<BuffSlotElement>(target);
            Assert.AreEqual(1, slots.Length,
                "One buff slot should be active after apply");

            session.Update(0.05f);   // tick 1: remaining 0.05→0.0 → BuffRemoved

            Assert.IsTrue(bus.HasEvent(BattleEventType.BuffRemoved, 5),
                "BuffRemoved event should be dispatched after expiry");

            session.Dispose();
        }
    }
}
