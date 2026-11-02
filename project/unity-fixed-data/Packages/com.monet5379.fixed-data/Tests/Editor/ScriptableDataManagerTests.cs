using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FixedData.Scriptable;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FixedData.Tests
{
    public sealed class ScriptableDataManagerTests
    {
        private ScriptableDataManager _manager;
        private readonly List<ScriptableObject> _created = new();

        [SetUp]
        public void SetUp()
        {
            _manager = new ScriptableDataManager();
            _created.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [Test]
        public void Load_ReturnsTrue_WhenUniqueAssetsLoad()
        {
            _manager.Register<int, TestKeyedAsset>("Group");
            TestKeyedAsset a = CreateKeyedAsset(1);
            TestKeyedAsset b = CreateKeyedAsset(2);
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Group", new ScriptableObject[] { a, b } },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.Count<int, TestKeyedAsset>(), Is.EqualTo(2));
            Assert.That(_manager.TryGet(1, out TestKeyedAsset found), Is.True);
            Assert.That(found, Is.SameAs(a));
        }

        [Test]
        public void Load_ReturnsFalse_WhenSourceIsNull()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[ScriptableDataManager\] IScriptableAssetSource 가 없습니다\."));
            Assert.That(_manager.Load(null), Is.False);
        }

        [Test]
        public void Load_ReturnsFalse_WhenGroupEmpty()
        {
            _manager.Register<int, TestKeyedAsset>("Empty");
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Empty", Array.Empty<ScriptableObject>() },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"\[ScriptableDataManager\] 그룹에 에셋이 없습니다\. Empty"));
            Assert.That(_manager.Load(source), Is.False);
        }

        [Test]
        public void Load_ReturnsFalse_OnDuplicateKey()
        {
            _manager.Register<int, TestKeyedAsset>("Dup");
            TestKeyedAsset a = CreateKeyedAsset(1);
            TestKeyedAsset b = CreateKeyedAsset(1);
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Dup", new ScriptableObject[] { a, b } },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"1, 같은 키를 가진 에셋이 이미 존재합니다\. 그룹: Dup"));
            Assert.That(_manager.Load(source), Is.False);
            Assert.That(_manager.Count<int, TestKeyedAsset>(), Is.EqualTo(1));
        }

        [Test]
        public void RegisterSingle_LogsError_WhenSameTypeRegisteredTwice()
        {
            _manager.RegisterSingle<TestCatalogAsset>("First");
            LogAssert.Expect(LogType.Error, new Regex(@"\[ScriptableDataManager\] TestCatalogAsset 은 단일 에셋으로 이미 등록되어 있습니다\. 그룹: Second"));
            _manager.RegisterSingle<TestCatalogAsset>("Second");
        }

        [Test]
        public void RegisterSingle_ConflictsWithKeyedRegistration()
        {
            _manager.Register<int, TestKeyedAsset>("KeyedGroup");
            LogAssert.Expect(LogType.Error, new Regex(@"\[ScriptableDataManager\] TestKeyedAsset 은 키 에셋으로 등록되어 있습니다\. 그룹: SingleGroup"));
            _manager.RegisterSingle<TestKeyedAsset>("SingleGroup");
        }

        [Test]
        public void DestroyedAsset_IsExcludedFromTryGetCountAndGetValues()
        {
            _manager.Register<int, TestKeyedAsset>("Live");
            TestKeyedAsset alive = CreateKeyedAsset(1);
            TestKeyedAsset doomed = CreateKeyedAsset(2);
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Live", new ScriptableObject[] { alive, doomed } },
            });

            Assert.That(_manager.Load(source), Is.True);
            UnityEngine.Object.DestroyImmediate(doomed);
            _created.Remove(doomed);

            Assert.That(_manager.TryGet(2, out TestKeyedAsset _), Is.False);
            Assert.That(_manager.Count<int, TestKeyedAsset>(), Is.EqualTo(1));
            TestKeyedAsset[] values = _manager.GetValues<int, TestKeyedAsset>();
            Assert.That(values, Has.Length.EqualTo(1));
            Assert.That(values[0], Is.SameAs(alive));
        }

        [Test]
        public void RegisterMulti_TryGetAll_SkipsDestroyedAssets()
        {
            _manager.RegisterMulti<int, TestKeyedAsset>("Multi");
            TestKeyedAsset first = CreateKeyedAsset(1);
            TestKeyedAsset second = CreateKeyedAsset(1);
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Multi", new ScriptableObject[] { first, second } },
            });

            Assert.That(_manager.Load(source), Is.True);
            UnityEngine.Object.DestroyImmediate(first);
            _created.Remove(first);

            Assert.That(_manager.TryGetAll(1, out TestKeyedAsset[] assets), Is.True);
            Assert.That(assets, Has.Length.EqualTo(1));
            Assert.That(assets[0], Is.SameAs(second));
        }

        [Test]
        public void RegisterSingle_Load_ReturnsFalse_WhenMultipleAssetsInGroup()
        {
            _manager.RegisterSingle<TestCatalogAsset>("Many");
            TestCatalogAsset a = CreateAsset<TestCatalogAsset>();
            TestCatalogAsset b = CreateAsset<TestCatalogAsset>();
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "Many", new ScriptableObject[] { a, b } },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"\[ScriptableDataManager\] 단일 에셋 그룹에 여러 에셋이 있습니다\. 첫 번째만 사용합니다\. Many"));
            Assert.That(_manager.Load(source), Is.False);
            Assert.That(_manager.TryGetSingle(out TestCatalogAsset chosen), Is.True);
            Assert.That(chosen, Is.SameAs(a));
        }

        [Test]
        public void Load_CallsOnLoadData()
        {
            _manager.Register<int, TestKeyedAsset>("OnLoad");
            TestKeyedAsset asset = CreateKeyedAsset(1);
            var source = new MemoryScriptableAssetSource(new Dictionary<string, ScriptableObject[]>
            {
                { "OnLoad", new ScriptableObject[] { asset } },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(asset.OnLoadCallCount, Is.EqualTo(1));
        }

        private TestKeyedAsset CreateKeyedAsset(int key)
        {
            TestKeyedAsset asset = ScriptableObject.CreateInstance<TestKeyedAsset>();
            asset.Initialize(key);
            _created.Add(asset);
            return asset;
        }

        private T CreateAsset<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private sealed class MemoryScriptableAssetSource : IScriptableAssetSource
        {
            private readonly Dictionary<string, ScriptableObject[]> _groups;

            public MemoryScriptableAssetSource(Dictionary<string, ScriptableObject[]> groups)
            {
                _groups = groups;
            }

            public bool TryGetAssets<TAsset>(string groupName, out TAsset[] assets) where TAsset : ScriptableObject
            {
                if (_groups.TryGetValue(groupName, out ScriptableObject[] raw))
                {
                    assets = new TAsset[raw.Length];
                    for (int i = 0; i < raw.Length; i++)
                    {
                        assets[i] = raw[i] as TAsset;
                    }

                    return true;
                }

                assets = null;
                return false;
            }
        }

        private sealed class TestKeyedAsset : ScriptableObject, IScriptableAsset<int>
        {
            [SerializeField]
            private int id;

            public int OnLoadCallCount { get; private set; }

            public void Initialize(int key)
            {
                id = key;
            }

            public int GetKey() => id;

            public void OnLoadData()
            {
                OnLoadCallCount++;
            }
        }

        private sealed class TestCatalogAsset : ScriptableObject, IScriptableCatalogAsset
        {
            public void OnLoadData()
            {
            }
        }
    }
}
