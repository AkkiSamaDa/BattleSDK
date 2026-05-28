using NUnit.Framework;
using Unity.Entities;
using Battle.Core;
using Battle.Dots.Core;

namespace Battle.Dots.Core.Tests
{
    [TestFixture]
    public class EntityManagerEntityStoreAdapterTests
    {
        private World _world;
        private EntityManagerEntityStoreAdapter _adapter;

        private sealed class FakeComponent
        {
            public int Value;
            public FakeComponent() { }
        }

        private sealed class OtherComponent
        {
            public string Name;
            public OtherComponent() { }
        }

        [SetUp]
        public void SetUp()
        {
            _world = new World("TestWorld");
            _adapter = new EntityManagerEntityStoreAdapter(_world.EntityManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null && _world.IsCreated)
                _world.Dispose();
        }

        [Test]
        public void CreateEntity_ReturnsIncrementingIds()
        {
            int id1 = _adapter.CreateEntity();
            int id2 = _adapter.CreateEntity();
            Assert.AreNotEqual(id1, id2);
            Assert.IsTrue(_adapter.EntityExists(id1));
            Assert.IsTrue(_adapter.EntityExists(id2));
        }

        [Test]
        public void DestroyEntity_RemovesEntityAndComponents()
        {
            int id = _adapter.CreateEntity();
            _adapter.AddComponent(id, new FakeComponent { Value = 42 });

            _adapter.DestroyEntity(id);

            Assert.IsFalse(_adapter.EntityExists(id));
            Assert.IsFalse(_adapter.HasComponent<FakeComponent>(id));
        }

        [Test]
        public void EntityExists_FalseForNonExistent()
        {
            Assert.IsFalse(_adapter.EntityExists(999));
        }

        [Test]
        public void AddComponent_GetComponent_RoundTrip()
        {
            int id = _adapter.CreateEntity();
            var comp = new FakeComponent { Value = 7 };
            _adapter.AddComponent(id, comp);

            Assert.IsTrue(_adapter.HasComponent<FakeComponent>(id));
            var got = _adapter.GetComponent<FakeComponent>(id);
            Assert.AreSame(comp, got);
            Assert.AreEqual(7, got.Value);
        }

        [Test]
        public void AddComponent_ThrowsOnNonExistentEntity()
        {
            Assert.Throws<System.InvalidOperationException>(
                () => _adapter.AddComponent(999, new FakeComponent()));
        }

        [Test]
        public void AddComponent_ThrowsOnDuplicate()
        {
            int id = _adapter.CreateEntity();
            _adapter.AddComponent(id, new FakeComponent());
            Assert.Throws<System.InvalidOperationException>(
                () => _adapter.AddComponent(id, new FakeComponent()));
        }

        [Test]
        public void RemoveComponent_RemovesCorrectly()
        {
            int id = _adapter.CreateEntity();
            _adapter.AddComponent(id, new FakeComponent { Value = 1 });
            _adapter.RemoveComponent<FakeComponent>(id);
            Assert.IsFalse(_adapter.HasComponent<FakeComponent>(id));
        }

        [Test]
        public void SetComponent_UpdatesExisting()
        {
            int id = _adapter.CreateEntity();
            _adapter.AddComponent(id, new FakeComponent { Value = 1 });
            var replacement = new FakeComponent { Value = 99 };
            _adapter.SetComponent(id, replacement);

            var got = _adapter.GetComponent<FakeComponent>(id);
            Assert.AreSame(replacement, got);
            Assert.AreEqual(99, got.Value);
        }

        [Test]
        public void SetComponent_ThrowsWhenNotPresent()
        {
            int id = _adapter.CreateEntity();
            Assert.Throws<System.InvalidOperationException>(
                () => _adapter.SetComponent(id, new FakeComponent()));
        }

        [Test]
        public void GetComponent_ThrowsWhenNotPresent()
        {
            int id = _adapter.CreateEntity();
            Assert.Throws<System.InvalidOperationException>(
                () => _adapter.GetComponent<FakeComponent>(id));
        }

        [Test]
        public void Query_ReturnsEntitiesWithComponent()
        {
            int id1 = _adapter.CreateEntity();
            int id2 = _adapter.CreateEntity();
            int id3 = _adapter.CreateEntity();

            _adapter.AddComponent(id1, new FakeComponent());
            _adapter.AddComponent(id3, new FakeComponent());

            var result = _adapter.Query<FakeComponent>();
            Assert.AreEqual(2, result.Count);
            Assert.IsTrue(result.Contains(id1));
            Assert.IsTrue(result.Contains(id3));
            Assert.IsFalse(result.Contains(id2));
        }

        [Test]
        public void Query_ReturnsEmptyWhenNoEntitiesHaveComponent()
        {
            _adapter.CreateEntity();
            var result = _adapter.Query<FakeComponent>();
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void GetAllEntityIds_ReturnsAllLiveEntities()
        {
            int id1 = _adapter.CreateEntity();
            int id2 = _adapter.CreateEntity();

            var all = _adapter.GetAllEntityIds();
            Assert.AreEqual(2, all.Count);
            Assert.IsTrue(all.Contains(id1));
            Assert.IsTrue(all.Contains(id2));
        }

        [Test]
        public void Query_ReturnsCopy_SafeForIteration()
        {
            int id1 = _adapter.CreateEntity();
            _adapter.AddComponent(id1, new FakeComponent());

            var snapshot = _adapter.Query<FakeComponent>();

            int id2 = _adapter.CreateEntity();
            _adapter.AddComponent(id2, new FakeComponent());

            Assert.AreEqual(1, snapshot.Count);
        }

        [Test]
        public void TryGetDotsEntity_ReturnsTrue_ForCreatedEntity()
        {
            int id = _adapter.CreateEntity();
            Assert.IsTrue(_adapter.TryGetDotsEntity(id, out var entity));
            Assert.IsTrue(_adapter.EntityManager.Exists(entity));
        }

        [Test]
        public void RefreshEntityMap_SyncsWithExternallyCreatedEntities()
        {
            var em = _world.EntityManager;
            var entity = em.CreateEntity();
            em.AddComponentData(entity, new EntityIdentityComponent { EntityId = 500, CampId = 1 });

            _adapter.RefreshEntityMap();

            Assert.IsTrue(_adapter.EntityExists(500));
            Assert.IsTrue(_adapter.TryGetDotsEntity(500, out var found));
            Assert.AreEqual(entity, found);
        }
    }
}
