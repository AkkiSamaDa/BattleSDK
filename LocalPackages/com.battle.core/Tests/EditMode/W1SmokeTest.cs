using System.Collections.Generic;
using NUnit.Framework;
using Battle.Core;
using Battle.Sync.Local;

namespace Battle.Core.Tests
{
    // W1 验收：Build / Start / Update / Dispose 全链路不抛异常，无 NativeContainer 泄露
    public class W1SmokeTest
    {
        private sealed class NullCommandSource : ICommandSource
        {
            public void Dequeue(List<BattleCommand> output) { }
        }

        private sealed class TickCounter : ITickObserver
        {
            public int Count { get; private set; }
            public void OnAfterTick(int tick, IBattleQuery query) => Count++;
        }

        private static BattleConfig MakeConfig(System.Action<BattleKernel> extra = null)
        {
            return new BattleConfig
            {
                StartContext = new BattleStartContext
                {
                    MapId      = 1,
                    TickRate   = 20,        // tickInterval = 0.05 s
                    RandomSeed = 0xDEADBEEFUL,
                    Players    = new[]
                    {
                        new PlayerEntry { EntityId = 1, CampId = 1, IsLocalPlayer = true },
                        new PlayerEntry { EntityId = 2, CampId = 2 },
                    },
                },
                KernelConfigurator = kernel =>
                {
                    kernel.AddModule(new LocalSyncModule());
                    kernel.Register<ICommandSource>(new NullCommandSource());
                    extra?.Invoke(kernel);
                },
            };
        }

        [Test]
        public void Build_DoesNotThrow()
        {
            BattleSession session = null;
            Assert.DoesNotThrow(() => session = BattleBootstrap.Build(MakeConfig()));
            session?.Dispose();
        }

        [Test]
        public void Update_FiresAtLeastOneTick()
        {
            // TickRate=20 → tickInterval=0.05 s; one Update(0.05f) fires exactly 1 tick.
            var counter = new TickCounter();
            var session = BattleBootstrap.Build(MakeConfig(k => k.RegisterMany<ITickObserver>(counter)));

            session.Start();
            session.Update(0.05f);
            session.Dispose();

            Assert.GreaterOrEqual(counter.Count, 1);
        }

        [Test]
        public void Update_MultipleDeltas_AccumulatesCorrectly()
        {
            // 3 × 0.05 s = 3 ticks at TickRate 20.
            var counter = new TickCounter();
            var session = BattleBootstrap.Build(MakeConfig(k => k.RegisterMany<ITickObserver>(counter)));

            session.Start();
            session.Update(0.05f);
            session.Update(0.05f);
            session.Update(0.05f);
            session.Dispose();

            Assert.AreEqual(3, counter.Count);
        }

        [Test]
        public void Dispose_IsIdempotent()
        {
            var session = BattleBootstrap.Build(MakeConfig());
            session.Start();
            session.Dispose();
            Assert.DoesNotThrow(() => session.Dispose());
        }
    }
}
