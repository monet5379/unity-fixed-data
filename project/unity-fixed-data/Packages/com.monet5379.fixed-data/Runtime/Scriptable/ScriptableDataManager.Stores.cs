using System;
using System.Collections.Generic;
using UnityEngine;
using FixedData;

namespace FixedData.Scriptable
{
    public sealed partial class ScriptableDataManager
    {
        private interface IKeyedAssetStore
        {
            Type KeyType { get; }

            bool IsMulti { get; }

            int Count { get; }

            void Clear();

            bool OnLoad();

            T[] CopyValues<T>();
        }

        private interface ISingleAssetStore
        {
            void Clear();

            bool OnLoad();

            bool TryGet<T>(out T asset) where T : ScriptableObject;
        }

        private interface IAssetLoad
        {
            string GroupName { get; }

            bool Load(IScriptableAssetSource source);
        }

        private sealed class AssetLoad<TKey, TAsset> : IAssetLoad where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly Func<TAsset, string, bool> _add;

            public AssetLoad(string groupName, Func<TAsset, string, bool> add)
            {
                GroupName = groupName;
                _add = add;
            }

            public string GroupName { get; }

            public bool Load(IScriptableAssetSource source)
            {
                if (!source.TryGetAssets(GroupName, out TAsset[] assets))
                {
                    FixedDataLog.ErrorScriptable($"그룹을 찾지 못했습니다. {GroupName}");
                    return false;
                }

                if (assets == null || assets.Length == 0)
                {
                    FixedDataLog.ErrorScriptable($"그룹에 에셋이 없습니다. {GroupName}");
                    return false;
                }

                bool ok = true;
                int alive = 0;
                for (int i = 0; i < assets.Length; i++)
                {
                    TAsset asset = assets[i];
                    if (asset == null)
                    {
                        continue;
                    }

                    alive++;
                    try
                    {
                        if (!_add(asset, GroupName))
                        {
                            ok = false;
                        }
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TAsset), "에셋 등록 중 에러가 나타났습니다. 그룹: " + GroupName + "\n" + e);
                        ok = false;
                    }
                }

                if (alive == 0)
                {
                    FixedDataLog.ErrorScriptable($"그룹에 에셋이 없습니다. {GroupName}");
                    return false;
                }

                return ok;
            }
        }

        private sealed class SingleAssetLoad<TAsset> : IAssetLoad where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            private readonly Func<TAsset, string, bool> _set;

            public SingleAssetLoad(string groupName, Func<TAsset, string, bool> set)
            {
                GroupName = groupName;
                _set = set;
            }

            public string GroupName { get; }

            public bool Load(IScriptableAssetSource source)
            {
                if (!source.TryGetAssets(GroupName, out TAsset[] assets))
                {
                    FixedDataLog.ErrorScriptable($"그룹을 찾지 못했습니다. {GroupName}");
                    return false;
                }

                if (assets == null || assets.Length == 0)
                {
                    FixedDataLog.ErrorScriptable($"그룹에 에셋이 없습니다. {GroupName}");
                    return false;
                }

                TAsset chosen = null;
                int alive = 0;
                for (int i = 0; i < assets.Length; i++)
                {
                    TAsset asset = assets[i];
                    if (asset == null)
                    {
                        continue;
                    }

                    alive++;
                    if (chosen == null)
                    {
                        chosen = asset;
                    }
                }

                if (chosen == null)
                {
                    FixedDataLog.ErrorScriptable($"그룹에 에셋이 없습니다. {GroupName}");
                    return false;
                }

                bool ok = true;
                if (alive > 1)
                {
                    FixedDataLog.ErrorScriptable($"단일 에셋 그룹에 여러 에셋이 있습니다. 첫 번째만 사용합니다. {GroupName}");
                    ok = false;
                }

                try
                {
                    if (!_set(chosen, GroupName))
                    {
                        ok = false;
                    }
                }
                catch (Exception e)
                {
                    FixedDataLog.RowProcessingError(typeof(TAsset), "에셋 등록 중 에러가 나타났습니다. 그룹: " + GroupName + "\n" + e);
                    ok = false;
                }

                return ok;
            }
        }

        private sealed class UniqueAssetStore<TKey, TAsset> : IKeyedAssetStore where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly Dictionary<TKey, TAsset> _assets = new();

            public Type KeyType => typeof(TKey);

            public bool IsMulti => false;

            public int Count => CountAlive(_assets.Values);

            public bool Add(TAsset asset, string groupName)
            {
                TKey key = asset.GetKey();
                if (key is null)
                {
                    FixedDataLog.ErrorScriptable($"키가 없습니다. 그룹: {groupName}");
                    return false;
                }

                if (_assets.ContainsKey(key))
                {
                    Debug.LogError(key + ", 같은 키를 가진 에셋이 이미 존재합니다. 그룹: " + groupName);
                    return false;
                }

                _assets.Add(key, asset);
                return true;
            }

            public bool TryGet(TKey key, out TAsset asset)
            {
                if (key is null || !_assets.TryGetValue(key, out asset) || asset == null)
                {
                    asset = null;
                    return false;
                }

                return true;
            }

            public void Clear()
            {
                _assets.Clear();
            }

            public bool OnLoad()
            {
                bool ok = true;
                foreach (TAsset asset in _assets.Values)
                {
                    if (asset == null)
                    {
                        continue;
                    }

                    try
                    {
                        asset.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TAsset), "OnLoadData 중 에러가 나타났습니다.\n" + e);
                        ok = false;
                    }
                }

                return ok;
            }

            public T[] CopyValues<T>()
            {
                int alive = CountAlive(_assets.Values);
                T[] copy = new T[alive];
                int index = 0;
                foreach (TAsset asset in _assets.Values)
                {
                    if (asset == null)
                    {
                        continue;
                    }

                    copy[index] = (T)(object)asset;
                    index++;
                }

                return copy;
            }
        }

        private sealed class MultiAssetStore<TKey, TAsset> : IKeyedAssetStore where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly ListMultiMap<TKey, TAsset> _assets = new();

            public Type KeyType => typeof(TKey);

            public bool IsMulti => true;

            public int Count
            {
                get
                {
                    int count = 0;
                    _assets.ForEach(asset =>
                    {
                        if (asset != null)
                        {
                            count++;
                        }
                    });
                    return count;
                }
            }

            public bool Add(TAsset asset, string groupName)
            {
                TKey key = asset.GetKey();
                if (key is null)
                {
                    FixedDataLog.ErrorScriptable($"키가 없습니다. 그룹: {groupName}");
                    return false;
                }

                _assets.Add(key, asset);
                return true;
            }

            public bool TryGetAll(TKey key, out TAsset[] assets)
            {
                assets = null;
                if (key is null || !_assets.TryGetValue(key, out List<TAsset> list))
                {
                    return false;
                }

                int aliveCount = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                    {
                        aliveCount++;
                    }
                }

                if (aliveCount == 0)
                {
                    return false;
                }

                assets = new TAsset[aliveCount];
                int index = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                    {
                        assets[index] = list[i];
                        index++;
                    }
                }

                return true;
            }

            public void Clear()
            {
                _assets.Clear();
            }

            public bool OnLoad()
            {
                bool ok = true;
                _assets.ForEach(asset =>
                {
                    if (asset == null)
                    {
                        return;
                    }

                    try
                    {
                        asset.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TAsset), "OnLoadData 중 에러가 나타났습니다.\n" + e);
                        ok = false;
                    }
                });
                return ok;
            }

            public T[] CopyValues<T>()
            {
                int alive = Count;
                T[] copy = new T[alive];
                int index = 0;
                _assets.ForEach(asset =>
                {
                    if (asset == null)
                    {
                        return;
                    }

                    copy[index] = (T)(object)asset;
                    index++;
                });
                return copy;
            }
        }

        private static int CountAlive<TAliveKey, TAliveAsset>(Dictionary<TAliveKey, TAliveAsset>.ValueCollection assets)
            where TAliveAsset : UnityEngine.Object
        {
            int count = 0;
            foreach (TAliveAsset asset in assets)
            {
                if (asset != null)
                {
                    count++;
                }
            }

            return count;
        }

        private sealed class SingleAssetStore<TAsset> : ISingleAssetStore where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            private TAsset _asset;

            public bool Set(TAsset asset, string groupName)
            {
                if (_asset != null)
                {
                    FixedDataLog.ErrorScriptable($"단일 에셋이 이미 등록되어 있습니다. {typeof(TAsset).Name}, 그룹: {groupName}");
                    return false;
                }

                _asset = asset;
                return true;
            }

            public void Clear()
            {
                _asset = null;
            }

            public bool OnLoad()
            {
                if (_asset == null)
                {
                    return true;
                }

                try
                {
                    _asset.OnLoadData();
                    return true;
                }
                catch (Exception e)
                {
                    FixedDataLog.RowProcessingError(typeof(TAsset), "OnLoadData 중 에러가 나타났습니다.\n" + e);
                    return false;
                }
            }

            public bool TryGet<T>(out T asset) where T : ScriptableObject
            {
                asset = _asset as T;
                return asset != null;
            }
        }
    }
}
