using System;
using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;

namespace Battle.Oop.Movement.Tests
{
    [TestFixture]
    public class OopMoveCommandSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopMoveCommandSystem _system;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            var config = new OopSimulationConfig { TickRate = 20 };
            config.SetExtension(new OopMovementConfig { MoveSpeed = (fp)5 });
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = config,
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 0,
            };
            _system = new OopMoveCommandSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void NoCommands_VelocityResetToZero()
        {
            int id = CreateMovableEntity(1);
            _store.GetComponent<VelocityData>(id).Value = new fp3((fp)3, fp.Zero, fp.Zero);

            _ctx.FrameCommands = Array.Empty<BattleCommand>();
            _system.OnUpdate(_ctx);

            Assert.AreEqual(fp3.Zero, _store.GetComponent<VelocityData>(id).Value);
        }

        [Test]
        public void MoveCommand_SetsVelocity()
        {
            int id = CreateMovableEntity(1);
            var cmd = new BattleCommand
            {
                EntityId = 1,
                Type = BattleCommandType.Move,
                Direction = new fp2(fp.One, fp.Zero),
            };
            _ctx.FrameCommands = new List<BattleCommand> { cmd };
            _system.OnUpdate(_ctx);

            var vel = _store.GetComponent<VelocityData>(id).Value;
            Assert.AreEqual((fp)5, vel.x);
            Assert.AreEqual(fp.Zero, vel.y);
            Assert.AreEqual(fp.Zero, vel.z);
        }

        [Test]
        public void MoveCommand_MatchesEntityId()
        {
            int id1 = CreateMovableEntity(1);
            int id2 = CreateMovableEntity(2);
            var cmd = new BattleCommand
            {
                EntityId = 2,
                Type = BattleCommandType.Move,
                Direction = new fp2(fp.Zero, fp.One),
            };
            _ctx.FrameCommands = new List<BattleCommand> { cmd };
            _system.OnUpdate(_ctx);

            Assert.AreEqual(fp3.Zero, _store.GetComponent<VelocityData>(id1).Value);
            var vel2 = _store.GetComponent<VelocityData>(id2).Value;
            Assert.AreEqual((fp)5, vel2.z);
        }

        [Test]
        public void NonMoveCommand_Ignored()
        {
            int id = CreateMovableEntity(1);
            var cmd = new BattleCommand
            {
                EntityId = 1,
                Type = BattleCommandType.Jump,
                Direction = new fp2(fp.One, fp.One),
            };
            _ctx.FrameCommands = new List<BattleCommand> { cmd };
            _system.OnUpdate(_ctx);

            Assert.AreEqual(fp3.Zero, _store.GetComponent<VelocityData>(id).Value);
        }

        private int CreateMovableEntity(int entityId)
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new EntityIdentityData { EntityId = entityId, CampId = 0 });
            _store.AddComponent(id, new VelocityData());
            _store.AddComponent(id, new TransformData());
            return id;
        }
    }

    [TestFixture]
    public class OopMoveSystem_Tests
    {
        private OopEntityStore _store;
        private OopSystemContext _ctx;
        private OopMoveSystem _system;

        [SetUp]
        public void SetUp()
        {
            _store = new OopEntityStore();
            var config = new OopSimulationConfig { TickRate = 20 };
            _ctx = new OopSystemContext
            {
                Store = _store,
                Config = config,
                FrameCommands = Array.Empty<BattleCommand>(),
                EventQueue = new List<BattleEventData>(),
                CurrentTick = 0,
            };
            _system = new OopMoveSystem();
            _system.OnCreate(_ctx);
        }

        [Test]
        public void SingleFrame_AppliesVelocity()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new TransformData { Position = fp3.Zero });
            _store.AddComponent(id, new VelocityData { Value = new fp3((fp)10, fp.Zero, fp.Zero) });

            _system.OnUpdate(_ctx);

            var t = _store.GetComponent<TransformData>(id);
            // tickInterval = 1/20 = 0.05, velocity.x = 10, displacement = 0.5
            fp expected = (fp)10 * (fp.One / (fp)20);
            Assert.AreEqual(expected, t.Position.x);
        }

        [Test]
        public void ZeroVelocity_NoMovement()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new TransformData { Position = new fp3((fp)5, fp.Zero, fp.Zero) });
            _store.AddComponent(id, new VelocityData { Value = fp3.Zero });

            _system.OnUpdate(_ctx);

            Assert.AreEqual((fp)5, _store.GetComponent<TransformData>(id).Position.x);
        }

        [Test]
        public void PrevPosition_Updated()
        {
            int id = _store.CreateEntity();
            var startPos = new fp3((fp)3, (fp)4, (fp)5);
            _store.AddComponent(id, new TransformData { Position = startPos, PrevPosition = fp3.Zero });
            _store.AddComponent(id, new VelocityData { Value = new fp3(fp.One, fp.Zero, fp.Zero) });

            _system.OnUpdate(_ctx);

            Assert.AreEqual(startPos, _store.GetComponent<TransformData>(id).PrevPosition);
        }

        [Test]
        public void MultipleFrames_Accumulates()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new TransformData { Position = fp3.Zero });
            _store.AddComponent(id, new VelocityData { Value = new fp3((fp)20, fp.Zero, fp.Zero) });

            _system.OnUpdate(_ctx);
            _system.OnUpdate(_ctx);
            _system.OnUpdate(_ctx);

            var t = _store.GetComponent<TransformData>(id);
            fp expected = (fp)20 * (fp.One / (fp)20) * (fp)3;
            Assert.AreEqual(expected, t.Position.x);
        }

        [Test]
        public void NoVelocityComponent_Skipped()
        {
            int id = _store.CreateEntity();
            _store.AddComponent(id, new TransformData { Position = fp3.Zero });

            Assert.DoesNotThrow(() => _system.OnUpdate(_ctx));
            Assert.AreEqual(fp3.Zero, _store.GetComponent<TransformData>(id).Position);
        }
    }

    [TestFixture]
    public class OopMovementSnapshot_Tests
    {
        [Test]
        public void Export_Import_RoundTrip()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            store.AddComponent(id, new TransformData
            {
                Position = new fp3((fp)10, (fp)20, (fp)30),
                PrevPosition = new fp3((fp)9, (fp)19, (fp)29),
            });
            store.AddComponent(id, new VelocityData { Value = new fp3(fp.One, fp.Zero, fp.Zero) });

            var contributor = new OopMovementSnapshotContributor();
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);
            contributor.WriteSnapshot(store, writer);

            // Modify state
            store.GetComponent<TransformData>(id).Position = fp3.Zero;
            store.GetComponent<VelocityData>(id).Value = fp3.Zero;

            // Import
            var snapshot = new BattleSnapshot { Tick = 1, Entities = new EntitySnapshot[0], Sections = sections };
            contributor.ReadSnapshot(snapshot, store);

            var t = store.GetComponent<TransformData>(id);
            Assert.AreEqual((fp)10, t.Position.x);
            Assert.AreEqual((fp)20, t.Position.y);
            Assert.AreEqual((fp)30, t.Position.z);
            Assert.AreEqual(fp.One, store.GetComponent<VelocityData>(id).Value.x);
        }

        [Test]
        public void Export_NoRotation_Safe()
        {
            var store = new OopEntityStore();
            int id = store.CreateEntity();
            store.AddComponent(id, new EntityIdentityData { EntityId = 1 });
            store.AddComponent(id, new TransformData());

            var contributor = new OopMovementSnapshotContributor();
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);

            Assert.DoesNotThrow(() => contributor.WriteSnapshot(store, writer));
            Assert.IsTrue(sections.ContainsKey("OopMovement"));
        }
    }

    [TestFixture]
    public class OopMovement_Integration_Tests
    {
        [Test]
        public void ThreeFrameMotion_CorrectTrajectory()
        {
            var config = new OopSimulationConfig { TickRate = 8 };
            config.SetExtension(new OopMovementConfig { MoveSpeed = (fp)8 });
            var world = new BattleWorldOop(config);

            var module = new OopMovementModule(new OopMovementConfig { MoveSpeed = (fp)8 });
            world.AddGroup(module.CreateSystemGroup());
            world.Initialize();

            int id = world.Store.CreateEntity();
            world.Store.AddComponent(id, new EntityIdentityData { EntityId = 1, CampId = 0 });
            world.Store.AddComponent(id, new TransformData());
            world.Store.AddComponent(id, new VelocityData());

            // Frame 1: send move command right
            var cmd = new BattleCommand
            {
                EntityId = 1,
                Type = BattleCommandType.Move,
                Direction = new fp2(fp.One, fp.Zero),
            };
            world.ApplyFrameInputs(1, new List<BattleCommand> { cmd });
            world.Step(1);

            var t = world.Store.GetComponent<TransformData>(id);
            // dt = 1/8, speed = 8, displacement = 1.0 per tick (exact in binary)
            Assert.AreEqual(fp.One, t.Position.x);

            // Frame 2 and 3: no command → velocity reset to 0
            world.Step(2);
            world.Step(3);

            t = world.Store.GetComponent<TransformData>(id);
            Assert.AreEqual(fp.One, t.Position.x);

            world.Dispose();
        }
    }
}
