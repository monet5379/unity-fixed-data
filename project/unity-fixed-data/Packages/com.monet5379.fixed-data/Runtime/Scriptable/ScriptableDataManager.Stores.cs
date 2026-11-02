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
            Type AssetType { get; }

            Type KeyType { get; }

            bool IsMulti { get; }

            int Count { get; }

            void Clear();

            void OnLoad();

            T[] CopyValues<T>();
        }

        private interface ISingleAssetStore
        {
            Type AssetType { get; }

            void Clear();

            void OnLoad();

            bool TryGet<T>(out T asset) where T : ScriptableObject;
        }

        private interface IAssetLoad
        {
            string GroupName { get; }

            void Load(IScriptableAssetSource source);
        }

        private sealed class AssetLoad<TKey, TAsset> : IAssetLoad where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly Action<TAsset, string> _add;

            public AssetLoad(string groupName, Action<TAsset, string> add)
            {
                GroupName = groupName;
                _add = add;
            }

            public string GroupName { get; }

            public void Load(IScriptableAssetSource source)
            {
                if (!source.TryGetAssets(GroupName, out TAsset[] assets))
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹을 찾지 못했습니다. {GroupName}");
                    return;
                }

                if (assets == null || assets.Length == 0)
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹에 에셋이 없습니다. {GroupName}");
                    return;
                }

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
                        _add(asset, GroupName);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(typeof(TAsset) + ", 에셋 등록 중 에러가 나타났습니다. 그룹: " + GroupName + "\n" + e);
                    }
                }

                if (alive == 0)
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹에 에셋이 없습니다. {GroupName}");
                }
            }
        }

        private sealed class SingleAssetLoad<TAsset> : IAssetLoad where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            private readonly Action<TAsset, string> _set;

            public SingleAssetLoad(string groupName, Action<TAsset, string> set)
            {
                GroupName = groupName;
                _set = set;
            }

            public string GroupName { get; }

            public void Load(IScriptableAssetSource source)
            {
                if (!source.TryGetAssets(GroupName, out TAsset[] assets))
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹을 찾지 못했습니다. {GroupName}");
                    return;
                }

                if (assets == null || assets.Length == 0)
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹에 에셋이 없습니다. {GroupName}");
                    return;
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
                    Debug.LogError($"[ScriptableDataManager] 그룹에 에셋이 없습니다. {GroupName}");
                    return;
                }

                if (alive > 1)
                {
                    Debug.LogError($"[ScriptableDataManager] 단일 에셋 그룹에 여러 에셋이 있습니다. 첫 번째만 사용합니다. {GroupName}");
                }

                try
                {
                    _set(chosen, GroupName);
                }
                catch (Exception e)
                {
                    Debug.LogError(typeof(TAsset) + ", 에셋 등록 중 에러가 나타났습니다. 그룹: " + GroupName + "\n" + e);
                }
            }
        }

        private sealed class UniqueAssetStore<TKey, TAsset> : IKeyedAssetStore where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly Dictionary<TKey, TAsset> _assets = new();

            public Type AssetType => typeof(TAsset);

            public Type KeyType => typeof(TKey);

            public bool IsMulti => false;

            public int Count => CountAlive(_assets.Values);

            public void Add(TAsset asset, string groupName)
            {
                TKey key = asset.GetKey();
                if (key is null)
                {
                    Debug.LogError($"[ScriptableDataManager] 키가 없습니다. 그룹: {groupName}");
                    return;
                }

                if (_assets.ContainsKey(key))
                {
                    Debug.LogError(key + ", 같은 키를 가진 에셋이 이미 존재합니다. 그룹: " + groupName);
                    return;
                }

                _assets.Add(key, asset);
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

            public void OnLoad()
            {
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
                        Debug.LogError(typeof(TAsset) + ", OnLoadData 중 에러가 나타났습니다.\n" + e);
                    }
                }
            }

            public T[] CopyValues<T>()
            {
                List<T> copy = new List<T>(_assets.Count);
                foreach (TAsset asset in _assets.Values)
                {
                    if (asset == null)
                    {
                        continue;
                    }

                    copy.Add((T)(object)asset);
                }

                return copy.ToArray();
            }
        }

        private sealed class MultiAssetStore<TKey, TAsset> : IKeyedAssetStore where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            private readonly ListMultiMap<TKey, TAsset> _assets = new();

            public Type AssetType => typeof(TAsset);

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

            public void Add(TAsset asset, string groupName)
            {
                TKey key = asset.GetKey();
                if (key is null)
                {
                    Debug.LogError($"[ScriptableDataManager] 키가 없습니다. 그룹: {groupName}");
                    return;
                }

                _assets.Add(key, asset);
            }

            public bool TryGetAll(TKey key, out TAsset[] assets)
            {
                assets = null;
                if (key is null || !_assets.TryGetValue(key, out List<TAsset> list))
                {
                    return false;
                }

                List<TAsset> alive = new List<TAsset>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                    {
                        alive.Add(list[i]);
                    }
                }

                if (alive.Count == 0)
                {
                    return false;
                }

                assets = alive.ToArray();
                return true;
            }

            public void Clear()
            {
                _assets.Clear();
            }

            public void OnLoad()
            {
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
                        Debug.LogError(typeof(TAsset) + ", OnLoadData 중 에러가 나타났습니다.\n" + e);
                    }
                });
            }

            public T[] CopyValues<T>()
            {
                List<T> copy = new List<T>();
                _assets.ForEach(asset =>
                {
                    if (asset != null)
                    {
                        copy.Add((T)(object)asset);
                    }
                });
                return copy.ToArray();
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

            public Type AssetType => typeof(TAsset);

            public void Set(TAsset asset, string groupName)
            {
                if (_asset != null)
                {
                    Debug.LogError($"[ScriptableDataManager] 단일 에셋이 이미 등록되어 있습니다. {typeof(TAsset).Name}, 그룹: {groupName}");
                    return;
                }

                _asset = asset;
            }

            public void Clear()
            {
                _asset = null;
            }

            public void OnLoad()
            {
                if (_asset == null)
                {
                    return;
                }

                try
                {
                    _asset.OnLoadData();
                }
                catch (Exception e)
                {
                    Debug.LogError(typeof(TAsset) + ", OnLoadData 중 에러가 나타났습니다.\n" + e);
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
