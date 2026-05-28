using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;
using Battle.Oop.Combat.Attribute;
using Battle.Oop.Combat.Hitbox;
using Battle.Oop.Combat.Skill;

namespace Battle.Oop.Combat.Skill.Tests
{
    [TestFixture]
    public class OopSkillCastSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopSkillCastSystem _system;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            var config = new OopSimulationConfig { TickRate = 20 };
            config.SetExtension(new OopSkillConfig());
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = config,
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 1,
            };
            _system = new OopSkillCastSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void SkillCastCommand_TransitionsToCasting()
        {
            int id = CreateSkillEntity(1);
            _ctx.FrameCommands = new List<BattleCommand>
            {
                new BattleCommand { EntityId = 1, Type = BattleCommandType.SkillCast, SkillId = 10 }
            };

            _system.OnUpdate(_ctx);

            var state = _store.GetComponent<SkillStateData>(id);
            Assert.AreEqual(SkillPhase.Casting, state.Phase);
            Assert.AreEqual(10, state.ActiveSkillId);
        }

        [Test]
        public void NonIdleEntity_IgnoresCommand()
        {
            int id = CreateSkillEntity(1);
            _store.GetComponent<SkillStateData>(id).Phase = SkillPhase.Casting;
            _ctx.FrameCommands = new List<BattleCommand>
            {
                new BattleCommand { EntityId = 1, Type = BattleCommandType.SkillCast, SkillId = 10 }
            };

            _system.OnUpdate(_ctx);

            Assert.AreEqual(0, _ctx.EventQueue.Count);
        }

        [Test]
        public void OnCooldown_IgnoresCommand()
        {
            int id = CreateSkillEntity(1);
            var state = _store.GetComponent<SkillStateData>(id);
            state.Cooldowns.Add(new CooldownEntry { SkillId = 10, Remaining = fp.One });
            _ctx.FrameCommands = new List<BattleCommand>
            {
                new BattleCommand { EntityId = 1, Type = BattleCommandType.SkillCast, SkillId = 10 }
            };

            _system.OnUpdate(_ctx);

            Assert.AreEqual(SkillPhase.Idle, state.Phase);
            Assert.AreEqual(0, _ctx.EventQueue.Count);
        }

        [Test]
        public void EmitsSkillStartedEvent()
        {
            CreateSkillEntity(1);
            _ctx.FrameCommands = new List<BattleCommand>
            {
                new BattleCommand { EntityId = 1, Type = BattleCommandType.SkillCast, SkillId = 5 }
            };

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.SkillStarted, _ctx.EventQueue[0].Type);
            Assert.AreEqual(1, _ctx.EventQueue[0].SourceId);
            Assert.AreEqual(5, (int)_ctx.EventQueue[0].Data0);
        }

        private int CreateSkillEntity(int entityId)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = entityId, CampId = 0 });
            _store.AddComponent(id, new SkillStateData());
            _store.AddComponent(id, new TransformData());
            return id;
        }
    }

    [TestFixture]
    public class OopSkillPhaseSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopSkillPhaseSystem _system;
        private MockExecutor _executor;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            var config = new OopSimulationConfig { TickRate = 20 };
            config.SetExtension(new OopSkillConfig
            {
                CastDuration = fp.One / (fp)20,
                CooldownDuration = fp.One,
            });
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = config,
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 1,
            };
            _executor = new MockExecutor();
            _system = new OopSkillPhaseSystem();
            _system.OnCreate(_ctx);
            _system.SetExecutor(_executor);
        }

        [Test]
        public void TimerCountsDown()
        {
            int id = CreateCastingEntity(1, phaseTimer: (fp)2 * (fp.One / (fp)20));

            _system.OnUpdate(_ctx);

            var state = _store.GetComponent<SkillStateData>(id);
            Assert.AreEqual(SkillPhase.Casting, state.Phase);
        }

        [Test]
        public void CastComplete_TransitionsToIdle()
        {
            int id = CreateCastingEntity(1, phaseTimer: fp.One / (fp)20);

            _system.OnUpdate(_ctx);

            var state = _store.GetComponent<SkillStateData>(id);
            Assert.AreEqual(SkillPhase.Idle, state.Phase);
            Assert.AreEqual(0, state.ActiveSkillId);
        }

        [Test]
        public void CastComplete_AddsCooldown()
        {
            int id = CreateCastingEntity(1, phaseTimer: fp.One / (fp)20);

            _system.OnUpdate(_ctx);

            var state = _store.GetComponent<SkillStateData>(id);
            Assert.AreEqual(1, state.Cooldowns.Count);
            Assert.AreEqual(10, state.Cooldowns[0].SkillId);
            Assert.AreEqual(fp.One, state.Cooldowns[0].Remaining);
        }

        [Test]
        public void CastComplete_CallsExecutor()
        {
            CreateCastingEntity(1, phaseTimer: fp.One / (fp)20);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _executor.CallCount);
            Assert.AreEqual(1, _executor.LastContext.CasterEntityId);
            Assert.AreEqual(10, _executor.LastContext.SkillId);
        }

        [Test]
        public void EmitsSkillEndedEvent()
        {
            CreateCastingEntity(1, phaseTimer: fp.One / (fp)20);

            _system.OnUpdate(_ctx);

            Assert.AreEqual(1, _ctx.EventQueue.Count);
            Assert.AreEqual(BattleEventType.SkillEnded, _ctx.EventQueue[0].Type);
        }

        private int CreateCastingEntity(int entityId, fp phaseTimer)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = entityId, CampId = 0 });
            _store.AddComponent(id, new TransformData { Position = new fp3((fp)5, fp.Zero, fp.Zero) });
            _store.AddComponent(id, new SkillStateData
            {
                ActiveSkillId = 10,
                Phase = SkillPhase.Casting,
                PhaseTimer = phaseTimer,
            });
            return id;
        }

        private class MockExecutor : ISkillEffectExecutor
        {
            public int CallCount;
            public SkillEffectContext LastContext;

            public void Execute(SkillEffectContext ctx, IEntityStore store)
            {
                CallCount++;
                LastContext = ctx;
            }
        }
    }

    [TestFixture]
    public class OopCooldownSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopCooldownSystem _system;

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
            _system = new OopCooldownSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void DecrementsCooldown()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new SkillStateData());
            var state = _store.GetComponent<SkillStateData>(id);
            state.Cooldowns.Add(new CooldownEntry { SkillId = 1, Remaining = fp.One });

            _system.OnUpdate(_ctx);

            fp expected = fp.One - (fp.One / (fp)20);
            Assert.AreEqual(expected, state.Cooldowns[0].Remaining);
        }

        [Test]
        public void ExpiredCooldown_Removed()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new SkillStateData());
            var state = _store.GetComponent<SkillStateData>(id);
            fp tickInterval = fp.One / (fp)20;
            state.Cooldowns.Add(new CooldownEntry { SkillId = 1, Remaining = tickInterval });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(0, state.Cooldowns.Count);
        }
    }

    [TestFixture]
    public class OopSkillSnapshot_Tests
    {
        [Test]
        public void Export_Import_RoundTrip()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            store.AddComponent(id, new SkillStateData
            {
                ActiveSkillId = 5,
                Phase = SkillPhase.Casting,
                PhaseTimer = (fp)3,
            });
            var state = store.GetComponent<SkillStateData>(id);
            state.Cooldowns.Add(new CooldownEntry { SkillId = 7, Remaining = (fp)2 });

            var contributor = new OopSkillSnapshotContributor();
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);
            contributor.WriteSnapshot(store, writer);

            state.ActiveSkillId = 0;
            state.Phase = SkillPhase.Idle;
            state.PhaseTimer = fp.Zero;
            state.Cooldowns.Clear();

            var snapshot = new BattleSnapshot { Tick = 1, Entities = new EntitySnapshot[0], Sections = sections };
            contributor.ReadSnapshot(snapshot, store);

            Assert.AreEqual(5, state.ActiveSkillId);
            Assert.AreEqual(SkillPhase.Casting, state.Phase);
            Assert.AreEqual((fp)3, state.PhaseTimer);
            Assert.AreEqual(1, state.Cooldowns.Count);
            Assert.AreEqual(7, state.Cooldowns[0].SkillId);
        }
    }

    [TestFixture]
    public class OopSkill_Integration_Tests
    {
        [Test]
        public void FullPipeline_SkillCast_Hitbox_Damage_Death()
        {
            var config = new OopSimulationConfig { TickRate = 20 };
            config.SetExtension(new OopSkillConfig
            {
                CastDuration = fp.One / (fp)20,
                CooldownDuration = fp.One,
            });
            var world = new BattleWorldOop(config);

            var executor = new DefaultOopSkillEffectExecutor();
            var skillModule = new OopSkillModule(
                new OopSkillConfig { CastDuration = fp.One / (fp)20, CooldownDuration = fp.One },
                executor);
            world.AddGroup(skillModule.CreateSystemGroup());
            world.AddGroup(new OopHitboxModule().CreateSystemGroup());
            world.AddGroup(new OopAttributeModule().CreateSystemGroup());
            world.Initialize();

            int caster = world.Store.CreateEntity();
            world.Store.AddComponent(caster, new EntityIdentityData { EntityId = 1, CampId = 0 });
            world.Store.AddComponent(caster, new TransformData { Position = fp3.Zero });
            world.Store.AddComponent(caster, new SkillStateData());

            int target = world.Store.CreateEntity();
            world.Store.AddComponent(target, new EntityIdentityData { EntityId = 2, CampId = 1 });
            world.Store.AddComponent(target, new TransformData { Position = new fp3((fp)3, fp.Zero, fp.Zero) });
            world.Store.AddComponent(target, new AttributeData { MaxHP = (fp)100, HP = (fp)15 });
            world.Store.AddComponent(target, new LifeStateData { Value = LifeState.Alive });

            // Tick 1: send SkillCast command
            // CastDuration = 1 tick → cast completes in same tick
            // → hitbox spawned → hit detected → DamageApply → Death all in one tick
            var cmd = new BattleCommand
            {
                EntityId = 1,
                Type = BattleCommandType.SkillCast,
                SkillId = 1,
            };
            world.ApplyFrameInputs(1, new List<BattleCommand> { cmd });
            world.Step(1);

            var skillState = world.Store.GetComponent<SkillStateData>(caster);
            Assert.AreEqual(SkillPhase.Idle, skillState.Phase);
            Assert.AreEqual(1, skillState.Cooldowns.Count);

            Assert.AreEqual(fp.Zero, world.Store.GetComponent<AttributeData>(target).HP);
            Assert.AreEqual(LifeState.Dead, world.Store.GetComponent<LifeStateData>(target).Value);

            world.Dispose();
        }
    }
}
