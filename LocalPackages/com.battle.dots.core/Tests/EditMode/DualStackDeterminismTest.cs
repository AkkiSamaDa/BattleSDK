using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;
using Battle.Sync.Local;
using Battle.ECS.Movement;
using Battle.Combat.Attribute;
using Battle.Combat.Skill;
using Battle.Combat.Buff;
using Battle.Combat.Hitbox;
using Battle.Oop.Core;
using Battle.Oop.Movement;
using Battle.Oop.Combat.Attribute;
using Battle.Oop.Combat.Skill;
using Battle.Oop.Combat.Buff;
using Battle.Oop.Combat.Hitbox;

namespace Battle.Core.Tests
{
    [TestFixture]
    public class DualStackDeterminismTest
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

        private sealed class NullEventBus : IBattleEventBus
        {
            public void Subscribe(BattleEventType t, System.Action<BattleEvent> h) { }
            public void Unsubscribe(BattleEventType t, System.Action<BattleEvent> h) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events) { }
        }

        private static BattleSession BuildDotsSession(NullCommandSource cmdSource)
        {
            return BattleBootstrap.Build(new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId = 1,
                    TickRate = 20,
                    RandomSeed = 42UL,
                    Players = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                },
                KernelConfigurator = kernel =>
                {
                    kernel.Register<ICommandSource>(cmdSource);
                    kernel.Register<IBattleEventBus>(new NullEventBus());
                    kernel.AddModule(new LocalSyncModule());
                    kernel.AddModule(new MovementModule());
                    kernel.AddModule(new AttributeModule());
                    kernel.AddModule(new SkillModule());
                    kernel.AddModule(new HitboxModule());
                    kernel.AddModule(new BuffModule());
                },
            });
        }

        private static (BattleWorldOop world, BattleKernel kernel) BuildOopWorld()
        {
            var kernel = new BattleKernel();
            kernel.Register<ICommandSource>(new NullCommandSource());
            kernel.Register<IBattleEventBus>(new NullEventBus());

            var config = new OopSimulationConfig { TickRate = 20 };
            var bootstrap = new OopBattleBootstrap(kernel, config);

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

            var world = bootstrap.Build();

            kernel.AddModule(new LocalSyncModule());
            kernel.AddModule(moveMod);
            kernel.AddModule(attrMod);
            kernel.AddModule(hitboxMod);
            kernel.AddModule(skillMod);
            kernel.AddModule(buffMod);

            var ctx = new BattleStartContext
            {
                MapId = 1, TickRate = 20, RandomSeed = 42UL,
                Players = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
            };

            kernel.ValidateModuleDependencies();
            foreach (var mod in kernel.Modules) mod.OnInstall(kernel);
            kernel.SortModulesByDependency();
            foreach (var mod in kernel.Modules) mod.OnInitialize(kernel, ctx);

            return (world, kernel);
        }

        [Test]
        public void MovementSnapshot_10Ticks_Consistent()
        {
            var dotsCmdSource = new NullCommandSource();
            var dotsSession = BuildDotsSession(dotsCmdSource);
            var (oopWorld, oopKernel) = BuildOopWorld();

            try
            {
                var dotsWorld = (IDotsBattleWorld)dotsSession.World;
                var em = dotsWorld.GetEntityManager();

                var dotsEntity = em.CreateEntity(
                    typeof(EntityIdentityComponent),
                    typeof(TransformComponent),
                    typeof(VelocityComponent));
                em.SetComponentData(dotsEntity, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
                em.SetComponentData(dotsEntity, new TransformComponent { Position = fp3.Zero });
                em.SetComponentData(dotsEntity, new VelocityComponent { Value = new fp3((fp)5, fp.Zero, fp.Zero) });

                var store = oopWorld.Store;
                int oopId = store.CreateEntity();
                store.AddComponent(oopId, new EntityIdentityData { EntityId = 1, CampId = 1 });
                store.AddComponent(oopId, new TransformData { Position = fp3.Zero });
                store.AddComponent(oopId, new VelocityData { Value = new fp3((fp)5, fp.Zero, fp.Zero) });

                for (int tick = 0; tick < 10; tick++)
                {
                    dotsSession.World.Step(tick);
                    oopWorld.Step(tick);
                }

                var dotsPos = em.GetComponentData<TransformComponent>(dotsEntity).Position;
                var oopPos = store.GetComponent<TransformData>(oopId).Position;

                Assert.AreEqual(dotsPos.x.RawValue, oopPos.x.RawValue,
                    $"X mismatch: DOTS={dotsPos.x} OOP={oopPos.x}");
                Assert.AreEqual(dotsPos.y.RawValue, oopPos.y.RawValue,
                    $"Y mismatch: DOTS={dotsPos.y} OOP={oopPos.y}");
                Assert.AreEqual(dotsPos.z.RawValue, oopPos.z.RawValue,
                    $"Z mismatch: DOTS={dotsPos.z} OOP={oopPos.z}");

                dotsSession.Start();
            }
            finally
            {
                dotsSession?.Dispose();
                oopWorld?.Dispose();
            }
        }

        [Test]
        public void ExportSnapshot_EntityCount_Matches()
        {
            var dotsCmdSource = new NullCommandSource();
            var dotsSession = BuildDotsSession(dotsCmdSource);
            var (oopWorld, oopKernel) = BuildOopWorld();

            try
            {
                var dotsWorld = (IDotsBattleWorld)dotsSession.World;
                var em = dotsWorld.GetEntityManager();

                em.CreateEntity(typeof(EntityIdentityComponent));
                em.SetComponentData(em.CreateEntityQuery(typeof(EntityIdentityComponent))
                    .GetSingletonEntity(), new EntityIdentityComponent { EntityId = 1, CampId = 1 });

                var store = oopWorld.Store;
                int oopId = store.CreateEntity();
                store.AddComponent(oopId, new EntityIdentityData { EntityId = 1, CampId = 1 });

                dotsSession.World.Step(0);
                oopWorld.Step(0);

                var dotsSnap = dotsSession.World.ExportSnapshot();
                var oopSnap = oopWorld.ExportSnapshot();

                Assert.AreEqual(dotsSnap.Entities.Length, oopSnap.Entities.Length,
                    "Entity count should match between DOTS and OOP snapshots");
            }
            finally
            {
                dotsSession?.Dispose();
                oopWorld?.Dispose();
            }
        }

        [Test]
        public void DamageChain_BothStacks_EntityDies()
        {
            var dotsCmdSource = new NullCommandSource();
            var dotsSession = BuildDotsSession(dotsCmdSource);
            var (oopWorld, oopKernel) = BuildOopWorld();

            try
            {
                var dotsWorld = (IDotsBattleWorld)dotsSession.World;
                var em = dotsWorld.GetEntityManager();

                var dotsTarget = em.CreateEntity(
                    typeof(EntityIdentityComponent),
                    typeof(TransformComponent),
                    typeof(VelocityComponent),
                    typeof(AttributeComponent),
                    typeof(LifeStateComponent));
                em.SetComponentData(dotsTarget, new EntityIdentityComponent { EntityId = 1, CampId = 1 });
                em.SetComponentData(dotsTarget, new AttributeComponent { MaxHP = (fp)10, HP = (fp)10 });
                em.SetComponentData(dotsTarget, new LifeStateComponent { Value = Battle.Combat.Attribute.LifeState.Alive });
                em.AddComponentData(dotsTarget, new DamageRequestComponent
                {
                    AttackerId = 99, RawDamage = (fp)100,
                });

                var store = oopWorld.Store;
                int oopId = store.CreateEntity();
                store.AddComponent(oopId, new EntityIdentityData { EntityId = 1, CampId = 1 });
                store.AddComponent(oopId, new TransformData { Position = fp3.Zero });
                store.AddComponent(oopId, new VelocityData());
                store.AddComponent(oopId, new AttributeData { MaxHP = (fp)10, HP = (fp)10 });
                store.AddComponent(oopId, new LifeStateData { Value = Battle.Oop.Combat.Attribute.LifeState.Alive });
                store.AddComponent(oopId, new DamageRequestData { AttackerId = 99, RawDamage = (fp)100 });

                dotsSession.World.Step(0);
                oopWorld.Step(0);

                var dotsLife = em.GetComponentData<LifeStateComponent>(dotsTarget).Value;
                var oopLife = store.GetComponent<LifeStateData>(oopId).Value;

                Assert.AreEqual((byte)Battle.Combat.Attribute.LifeState.Dead, (byte)dotsLife,
                    "DOTS entity should be dead");
                Assert.AreEqual(Battle.Oop.Combat.Attribute.LifeState.Dead, oopLife,
                    "OOP entity should be dead");
            }
            finally
            {
                dotsSession?.Dispose();
                oopWorld?.Dispose();
            }
        }
    }
}
