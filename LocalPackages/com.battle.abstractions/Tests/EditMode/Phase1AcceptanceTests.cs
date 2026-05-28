using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Battle.Core;

namespace Battle.Core.Tests
{
    [TestFixture]
    public class Phase1_AcceptanceTests
    {
        [Test]
        public void PackageCompiles_AndAssemblyLoaded()
        {
            var asm = typeof(IEntityStore).Assembly;
            Assert.IsNotNull(asm);
            Assert.AreEqual("Battle.Abstractions", asm.GetName().Name);
        }

        [Test]
        public void NoDots_NoEntities()
        {
            var refs = typeof(IEntityStore).Assembly.GetReferencedAssemblies();
            Assert.IsFalse(refs.Any(r => r.Name.Contains("Unity.Entities")));
        }

        [Test]
        public void NoDots_NoBurst()
        {
            var refs = typeof(IEntityStore).Assembly.GetReferencedAssemblies();
            Assert.IsFalse(refs.Any(r => r.Name.Contains("Unity.Burst")));
        }

        [Test]
        public void NoDots_NoCollections()
        {
            var refs = typeof(IEntityStore).Assembly.GetReferencedAssemblies();
            Assert.IsFalse(refs.Any(r => r.Name.Contains("Unity.Collections")));
        }

        [Test]
        public void AllInterfaces_Exist()
        {
            var expected = new[]
            {
                typeof(IBattleModule), typeof(ISyncModule),
                typeof(ICommandSource), typeof(IBattleEventBus),
                typeof(IBattleRandom), typeof(IBattleViewBridge),
                typeof(ITickObserver), typeof(IBattleWorld),
                typeof(IBattleQuery), typeof(ISnapshotContributor),
                typeof(ISkillEffectExecutor), typeof(IEntityStore)
            };
            foreach (var t in expected)
                Assert.IsTrue(t.IsInterface, $"{t.Name} should be interface");
        }

        [Test]
        public void IBattleWorld_NoGetEntityManager()
        {
            Assert.IsNull(typeof(IBattleWorld).GetMethod("GetEntityManager"));
        }

        [Test]
        public void IBattleWorld_IsDisposable()
        {
            Assert.IsTrue(typeof(IDisposable).IsAssignableFrom(typeof(IBattleWorld)));
        }

        [Test]
        public void IBattleQuery_NoTryGetEntity()
        {
            Assert.IsNull(typeof(IBattleQuery).GetMethod("TryGetEntity"));
        }

        [Test]
        public void BattleSession_World_ReturnsInterface()
        {
            var prop = typeof(BattleSession).GetProperty("World");
            Assert.IsNotNull(prop);
            Assert.AreEqual(typeof(IBattleWorld), prop.PropertyType);
        }

        [Test]
        public void IEntityStore_CreateEntity_ReturnsInt()
        {
            var m = typeof(IEntityStore).GetMethod("CreateEntity");
            Assert.IsNotNull(m);
            Assert.AreEqual(typeof(int), m.ReturnType);
        }

        [Test]
        public void IEntityStore_Query_ReturnsSnapshotList()
        {
            var m = typeof(IEntityStore).GetMethod("Query");
            Assert.IsNotNull(m);
            Assert.IsTrue(m.IsGenericMethod);
            Assert.AreEqual(typeof(IReadOnlyList<int>), m.ReturnType);
        }
    }

    [TestFixture]
    public class EntityStore_FunctionalTests
    {
        private TestEntityStore _store;

        [SetUp]
        public void SetUp() { _store = new TestEntityStore(); }

        [Test]
        public void CreateEntity_UniqueIds()
        {
            int a = _store.CreateEntity();
            int b = _store.CreateEntity();
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void DestroyEntity_RemovesFromAll()
        {
            int e = _store.CreateEntity();
            _store.AddComponent(e, new TagA());
            _store.DestroyEntity(e);
            Assert.IsFalse(_store.EntityExists(e));
            Assert.AreEqual(0, _store.Query<TagA>().Count);
        }

        [Test]
        public void AddGet_Component()
        {
            int e = _store.CreateEntity();
            _store.AddComponent(e, new TagA { X = 7 });
            Assert.IsTrue(_store.HasComponent<TagA>(e));
            Assert.AreEqual(7, _store.GetComponent<TagA>(e).X);
        }

        [Test]
        public void SetComponent_Updates()
        {
            int e = _store.CreateEntity();
            _store.AddComponent(e, new TagA { X = 1 });
            _store.SetComponent(e, new TagA { X = 99 });
            Assert.AreEqual(99, _store.GetComponent<TagA>(e).X);
        }

        [Test]
        public void RemoveComponent_Works()
        {
            int e = _store.CreateEntity();
            _store.AddComponent(e, new TagA());
            _store.RemoveComponent<TagA>(e);
            Assert.IsFalse(_store.HasComponent<TagA>(e));
        }

        [Test]
        public void Query_ReturnsSnapshot_SafeToModifyDuringIteration()
        {
            int e1 = _store.CreateEntity();
            int e2 = _store.CreateEntity();
            _store.AddComponent(e1, new TagA());

            foreach (var id in _store.Query<TagA>())
            {
                _store.AddComponent(e2, new TagA());
            }

            Assert.AreEqual(2, _store.Query<TagA>().Count);
        }

        [Test]
        public void GetAllEntityIds_ReturnsAll()
        {
            _store.CreateEntity();
            _store.CreateEntity();
            _store.CreateEntity();
            Assert.AreEqual(3, _store.GetAllEntityIds().Count);
        }

        private class TagA { public int X; }
    }

    [TestFixture]
    public class BattleKernel_Tests
    {
        [Test]
        public void Register_Resolve()
        {
            var kernel = new BattleKernel();
            var r = new DummyRandom();
            kernel.Register<IBattleRandom>(r);
            Assert.AreSame(r, kernel.Resolve<IBattleRandom>());
        }

        [Test]
        public void Duplicate_Throws()
        {
            var kernel = new BattleKernel();
            kernel.Register<IBattleRandom>(new DummyRandom());
            Assert.Throws<InvalidOperationException>(
                () => kernel.Register<IBattleRandom>(new DummyRandom()));
        }

        [Test]
        public void Resolve_Missing_Throws()
        {
            var kernel = new BattleKernel();
            Assert.Throws<InvalidOperationException>(
                () => kernel.Resolve<IBattleRandom>());
        }

        [Test]
        public void RegisterIfAbsent_KeepsFirst()
        {
            var kernel = new BattleKernel();
            var first = new DummyRandom();
            kernel.RegisterIfAbsent<IBattleRandom>(first);
            kernel.RegisterIfAbsent<IBattleRandom>(new DummyRandom());
            Assert.AreSame(first, kernel.Resolve<IBattleRandom>());
        }

        [Test]
        public void ModuleDependency_CycleDetected()
        {
            var kernel = new BattleKernel();
            kernel.AddModule(new FakeModule("A", "B"));
            kernel.AddModule(new FakeModule("B", "A"));
            kernel.ValidateModuleDependencies();
            Assert.Throws<InvalidOperationException>(
                () => kernel.SortModulesByDependency());
        }

        private class DummyRandom : IBattleRandom
        {
            public void Initialize(ulong seed) { }
            public int NextInt(int min, int max) => 0;
            public fp NextFp() => fp.Zero;
            public ulong ExportState() => 0;
            public void ImportState(ulong s) { }
        }

        private class FakeModule : IBattleModule
        {
            public string ModuleId { get; }
            public IReadOnlyList<string> Dependencies { get; }
            public FakeModule(string id, params string[] deps)
            {
                ModuleId = id;
                Dependencies = deps;
            }
            public void OnInstall(BattleKernel k) { }
            public void OnInitialize(BattleKernel k, BattleStartContext c) { }
            public void OnStart() { }
            public void OnStop() { }
            public void OnDispose() { }
        }
    }

    [TestFixture]
    public class FixedPoint_Tests
    {
        [Test]
        public void Add() { Assert.AreEqual((fp)7, (fp)3 + (fp)4); }

        [Test]
        public void Mul() { Assert.AreEqual((fp)12, (fp)3 * (fp)4); }

        [Test]
        public void Sub() { Assert.AreEqual((fp)1, (fp)4 - (fp)3); }

        [Test]
        public void Neg() { Assert.AreEqual((fp)(-5), -(fp)5); }

        [Test]
        public void Comparison()
        {
            Assert.IsTrue((fp)3 < (fp)4);
            Assert.IsTrue((fp)4 > (fp)3);
            Assert.IsTrue((fp)3 == (fp)3);
        }

        [Test]
        public void Fp3_Dot_Perpendicular()
        {
            Assert.AreEqual(fp.Zero, fp3.Dot(fp3.Right, fp3.Up));
        }

        [Test]
        public void Fp3_Cross_XY_GivesZ()
        {
            var c = fp3.Cross(new fp3(1, 0, 0), new fp3(0, 1, 0));
            Assert.AreEqual(new fp3(0, 0, 1), c);
        }

        [Test]
        public void Fpmath_Abs()
        {
            Assert.AreEqual((fp)5, fpmath.Abs((fp)(-5)));
            Assert.AreEqual((fp)5, fpmath.Abs((fp)5));
        }

        [Test]
        public void Fpmath_Clamp()
        {
            Assert.AreEqual((fp)3, fpmath.Clamp((fp)5, fp.Zero, (fp)3));
            Assert.AreEqual(fp.Zero, fpmath.Clamp((fp)(-1), fp.Zero, (fp)3));
        }

        [Test]
        public void Fp2_Normalize()
        {
            var v = new fp2(3, 0);
            var n = v.Normalized;
            Assert.AreEqual(fp.One, n.x);
            Assert.AreEqual(fp.Zero, n.y);
        }
    }
}
