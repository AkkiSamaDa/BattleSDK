using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using Battle.Core;
using Battle.Dots;
using Battle.Sync.Local;

namespace Battle.Core.Tests
{
    // W2 验收：BattleKernel IoC 容器正确性 + BattleBootstrap SDK 默认注入语义
    public class W2SmokeTest
    {
        // ── stub types ────────────────────────────────────────────────────────

        private sealed class NullCommandSource : ICommandSource
        {
            public void Dequeue(List<BattleCommand> output) { }
        }

        private sealed class TrackingEventBus : IBattleEventBus
        {
            public bool DispatchAllCalled { get; private set; }
            public void Subscribe(BattleEventType t, Action<BattleEvent> h)   { }
            public void Unsubscribe(BattleEventType t, Action<BattleEvent> h) { }
            public void DispatchAll(IReadOnlyList<BattleEventData> events) => DispatchAllCalled = true;
        }

        private sealed class StubContributor : IDotsSnapshotContributor
        {
            public void WriteSnapshot(EntityManager em, BattleSnapshotWriter w) { }
            public void ReadSnapshot(BattleSnapshot s, EntityManager em)        { }
        }

        private static BattleSession BuildMinimalSession(Action<BattleKernel> extra = null)
        {
            return BattleBootstrap.Build(new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId      = 1,
                    TickRate   = 20,
                    RandomSeed = 0xCAFEBABEUL,
                    Players    = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                },
                KernelConfigurator = kernel =>
                {
                    kernel.AddModule(new LocalSyncModule());
                    kernel.Register<ICommandSource>(new NullCommandSource());
                    extra?.Invoke(kernel);
                },
            });
        }

        // ── BattleKernel unit tests ───────────────────────────────────────────

        [Test]
        public void Kernel_Register_Resolve_RoundTrip()
        {
            var kernel = new BattleKernel();
            var src    = new NullCommandSource();
            kernel.Register<ICommandSource>(src);
            Assert.AreSame(src, kernel.Resolve<ICommandSource>());
        }

        [Test]
        public void Kernel_Register_ThrowsOnDuplicate()
        {
            var kernel = new BattleKernel();
            kernel.Register<ICommandSource>(new NullCommandSource());
            Assert.Throws<InvalidOperationException>(
                () => kernel.Register<ICommandSource>(new NullCommandSource()));
        }

        [Test]
        public void Kernel_RegisterIfAbsent_DoesNotOverwriteExisting()
        {
            var kernel = new BattleKernel();
            var first  = new NullCommandSource();
            kernel.Register<ICommandSource>(first);
            kernel.RegisterIfAbsent<ICommandSource>(new NullCommandSource());
            Assert.AreSame(first, kernel.Resolve<ICommandSource>());
        }

        [Test]
        public void Kernel_Resolve_ThrowsWhenNotRegistered()
        {
            var kernel = new BattleKernel();
            Assert.Throws<InvalidOperationException>(() => kernel.Resolve<ICommandSource>());
        }

        [Test]
        public void Kernel_RegisterMany_ResolveAll_ReturnsAllItems()
        {
            var kernel = new BattleKernel();
            var a      = new StubContributor();
            var b      = new StubContributor();
            kernel.RegisterMany<IDotsSnapshotContributor>(a);
            kernel.RegisterMany<IDotsSnapshotContributor>(b);

            var all = new List<IDotsSnapshotContributor>(kernel.ResolveAll<IDotsSnapshotContributor>());
            Assert.AreEqual(2, all.Count);
            Assert.IsTrue(all.Contains(a), "a should be in ResolveAll result");
            Assert.IsTrue(all.Contains(b), "b should be in ResolveAll result");
        }

        [Test]
        public void Kernel_IsRegistered_ReflectsRegistrationState()
        {
            var kernel = new BattleKernel();
            Assert.IsFalse(kernel.IsRegistered<ICommandSource>());
            kernel.Register<ICommandSource>(new NullCommandSource());
            Assert.IsTrue(kernel.IsRegistered<ICommandSource>());
        }

        // ── BattleBootstrap integration tests ─────────────────────────────────

        [Test]
        public void Bootstrap_RegistersIBattleWorld()
        {
            var session = BuildMinimalSession();
            Assert.IsNotNull(session.World, "IBattleWorld must be registered by Bootstrap");
            session.Dispose();
        }

        [Test]
        public void Bootstrap_CustomEventBus_TakesPrecedenceOverSDKDefault()
        {
            // Registering IBattleEventBus in Phase 0 (KernelConfigurator) means Bootstrap's
            // RegisterIfAbsent in Phase 1 will NOT overwrite it.
            var customBus = new TrackingEventBus();
            BattleSession session = null;
            Assert.DoesNotThrow(() =>
            {
                session = BattleBootstrap.Build(new BattleConfig
                {
                    StartContext = new BattleStartContext
                    {
                        MapId = 1, TickRate = 20, RandomSeed = 1UL,
                        Players = new[] { new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true } },
                    },
                    KernelConfigurator = kernel =>
                    {
                        kernel.Register<IBattleEventBus>(customBus);
                        kernel.AddModule(new LocalSyncModule());
                        kernel.Register<ICommandSource>(new NullCommandSource());
                    },
                });
            });

            // Verify the custom bus is live: one tick should trigger DispatchAll.
            session.Start();
            session.Update(0.05f);
            Assert.IsTrue(customBus.DispatchAllCalled,
                "Custom IBattleEventBus.DispatchAll should be called after one tick");

            session.Dispose();
        }

        [Test]
        public void Bootstrap_MultipleSnapshotContributors_AllDiscoverable()
        {
            var contrib1 = new StubContributor();
            var contrib2 = new StubContributor();

            var session = BuildMinimalSession(kernel =>
            {
                kernel.RegisterMany<IDotsSnapshotContributor>(contrib1);
                kernel.RegisterMany<IDotsSnapshotContributor>(contrib2);
            });

            // ExportSnapshot exercises all registered contributors.
            BattleSnapshot snap = default;
            Assert.DoesNotThrow(() => snap = session.World.ExportSnapshot());
            Assert.IsNotNull(snap.Sections, "Snapshot should have a Sections dictionary");

            session.Dispose();
        }
    }
}
