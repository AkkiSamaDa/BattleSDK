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
    // W6 验收：快照导入/导出后重播同样指令，事件序列完全一致（确定性验证）
    public class SnapshotDeterminismTest
    {
        // ── helpers ────────────────────────────────────────────────────────────

        private sealed class NullEventBus : IBattleEventBus
        {
            public void Subscribe(BattleEventType t, Action<BattleEvent> h)   { }
            public void Unsubscribe(BattleEventType t, Action<BattleEvent> h) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events)     { }
        }

        private sealed class NullCommandSource : ICommandSource
        {
            public void Dequeue(List<BattleCommand> output) { }
        }

        private static BattleSession BuildSession()
        {
            return BattleBootstrap.Build(new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId      = 1,
                    TickRate   = 20,
                    RandomSeed = 42UL,
                    Players    = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                },
                KernelConfigurator = kernel =>
                {
                    kernel.Register<IBattleEventBus>(new NullEventBus());
                    kernel.Register<ICommandSource>(new NullCommandSource());
                    kernel.AddModule(new LocalSyncModule());
                    kernel.AddModule(new MovementModule());
                    kernel.AddModule(new SkillModule());
                    kernel.AddModule(new HitboxModule());
                    kernel.AddModule(new AttributeModule());
                    kernel.AddModule(new BuffModule());
                },
            });
        }

        private static void Tick(IBattleWorld world, int tick, IReadOnlyList<BattleCommand> cmds)
        {
            world.ApplyFrameInputs(tick, cmds);
            world.Step(tick);
            world.DrainEvents(); // discard during stabilization
        }

        // Run ticks [startTick, endTick]. At startTick, inject a SkillCast command for entity 1.
        private static List<BattleEventData> RunTickRange(IBattleWorld world, int startTick, int endTick)
        {
            var all   = new List<BattleEventData>();
            var empty = Array.Empty<BattleCommand>();
            var skill = new[] { new BattleCommand { EntityId = 1, Type = BattleCommandType.SkillCast, SkillId = 1 } };

            for (int tick = startTick; tick <= endTick; tick++)
            {
                world.ApplyFrameInputs(tick, tick == startTick ? (IReadOnlyList<BattleCommand>)skill : empty);
                world.Step(tick);
                foreach (var ev in world.DrainEvents())
                    all.Add(ev);
            }
            return all;
        }

        // ── test ──────────────────────────────────────────────────────────────

        [Test]
        public void Snapshot_SameEventSequenceAfterImport()
        {
            var session = BuildSession();
            var em      = session.World.GetEntityManager();
            var world   = session.World;

            // Player: can cast skills and take damage.
            var player = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(TransformComponent),
                typeof(SkillStateComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent));
            em.AddBuffer<CooldownBufferElement>(player);
            em.AddBuffer<BuffSlotElement>(player);
            em.SetComponentData(player, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
            em.SetComponentData(player, new TransformComponent { Position = fp3.Zero, PrevPosition = fp3.Zero });
            em.SetComponentData(player, new SkillStateComponent { Phase = SkillPhase.Idle });
            em.SetComponentData(player, new AttributeComponent { MaxHP = (fp)100, HP = (fp)100 });
            em.SetComponentData(player, new LifeStateComponent { Value = LifeState.Alive });

            // Enemy: within the skill's 6-unit half-extent so it takes damage.
            var enemy = em.CreateEntity(
                typeof(EntityIdentityComponent),
                typeof(TransformComponent),
                typeof(AttributeComponent),
                typeof(LifeStateComponent));
            em.AddBuffer<BuffSlotElement>(enemy);
            em.SetComponentData(enemy, new EntityIdentityComponent { EntityId = 2, CampId = 2 });
            em.SetComponentData(enemy, new TransformComponent
            {
                Position     = new fp3(fp.One, fp.Zero, fp.Zero),
                PrevPosition = fp3.Zero,
            });
            em.SetComponentData(enemy, new AttributeComponent { MaxHP = (fp)100, HP = (fp)100 });
            em.SetComponentData(enemy, new LifeStateComponent { Value = LifeState.Alive });

            session.Start();

            // Stabilize two ticks before taking the snapshot.
            var empty = Array.Empty<BattleCommand>();
            Tick(world, 0, empty);
            Tick(world, 1, empty);

            // Export state after tick 1.
            var snapshot = world.ExportSnapshot();
            Assert.AreEqual(1, snapshot.Tick, "Snapshot tick should match last stepped tick");

            // Run A: ticks 2-6, SkillCast at tick 2.
            var eventsA = RunTickRange(world, 2, 6);

            // Restore and run B with identical inputs.
            world.ImportSnapshot(snapshot);
            var eventsB = RunTickRange(world, 2, 6);

            // The skill fires (SkillStarted + SkillEnded) so we expect non-empty sequences.
            Assert.Greater(eventsA.Count, 0, "Expected at least one event in run A");

            Assert.AreEqual(eventsA.Count, eventsB.Count,
                $"Event count: A={eventsA.Count}, B={eventsB.Count}");

            for (int i = 0; i < eventsA.Count; i++)
            {
                var a = eventsA[i];
                var b = eventsB[i];
                Assert.AreEqual(a.Type,     b.Type,     $"[{i}] Type");
                Assert.AreEqual(a.SourceId, b.SourceId, $"[{i}] SourceId");
                Assert.AreEqual(a.TargetId, b.TargetId, $"[{i}] TargetId");
                Assert.AreEqual(a.Tick,     b.Tick,     $"[{i}] Tick");
                Assert.AreEqual(a.Data0,    b.Data0,    $"[{i}] Data0");
                Assert.AreEqual(a.Data1,    b.Data1,    $"[{i}] Data1");
            }

            session.Dispose();
        }
    }
}
