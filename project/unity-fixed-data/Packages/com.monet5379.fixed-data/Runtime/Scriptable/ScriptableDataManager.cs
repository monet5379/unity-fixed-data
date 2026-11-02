using System;
using System.Collections.Generic;
using UnityEngine;
using FixedData;

namespace FixedData.Scriptable
{
    public sealed partial class ScriptableDataManager
    {
        private readonly List<IAssetLoad> _loads = new();
        private readonly Dictionary<Type, IKeyedAssetStore> _keyedStores = new();
        private readonly Dictionary<Type, ISingleAssetStore> _singleStores = new();
        private readonly HashSet<string> _groupNames = new();
        private readonly HashSet<Type> _loggedTryGetMismatch = new();
        private readonly HashSet<Type> _loggedTryGetAllMismatch = new();
        private readonly HashSet<Type> _loggedTryGetSingleMismatch = new();

        public void Register<TKey, TAsset>(string groupName)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (!TryAcceptGroupName(groupName))
            {
                return;
            }

            if (_singleStores.ContainsKey(typeof(TAsset)))
            {
                FixedDataLog.ErrorScriptable($"{typeof(TAsset).Name} 은 단일 에셋으로 등록되어 있습니다. 그룹: {groupName}");
                RejectGroup(groupName);
                return;
            }

            UniqueAssetStore<TKey, TAsset> store = GetOrCreateUniqueStore<TKey, TAsset>(groupName);
            if (store == null)
            {
                return;
            }

            _loads.Add(new AssetLoad<TKey, TAsset>(groupName, store.Add));
        }

        public void RegisterMulti<TKey, TAsset>(string groupName)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (!TryAcceptGroupName(groupName))
            {
                return;
            }

            if (_singleStores.ContainsKey(typeof(TAsset)))
            {
                FixedDataLog.ErrorScriptable($"{typeof(TAsset).Name} 은 단일 에셋으로 등록되어 있습니다. 그룹: {groupName}");
                RejectGroup(groupName);
                return;
            }

            MultiAssetStore<TKey, TAsset> store = GetOrCreateMultiStore<TKey, TAsset>(groupName);
            if (store == null)
            {
                return;
            }

            _loads.Add(new AssetLoad<TKey, TAsset>(groupName, store.Add));
        }

        public void RegisterSingle<TAsset>(string groupName) where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            if (!TryAcceptGroupName(groupName))
            {
                return;
            }

            if (_keyedStores.ContainsKey(typeof(TAsset)))
            {
                FixedDataLog.ErrorScriptable($"{typeof(TAsset).Name} 은 키 에셋으로 등록되어 있습니다. 그룹: {groupName}");
                RejectGroup(groupName);
                return;
            }

            SingleAssetStore<TAsset> store = GetOrCreateSingleStore<TAsset>(groupName);
            if (store == null)
            {
                return;
            }

            _loads.Add(new SingleAssetLoad<TAsset>(groupName, store.Set));
        }

        public bool Load(IScriptableAssetSource source)
        {
            if (source == null)
            {
                FixedDataLog.ErrorScriptable("IScriptableAssetSource 가 없습니다.");
                return false;
            }

            bool ok = true;
            ClearAssets();

            for (int i = 0; i < _loads.Count; i++)
            {
                IAssetLoad load = _loads[i];
                try
                {
                    if (!load.Load(source))
                    {
                        ok = false;
                    }
                }
                catch (Exception e)
                {
                    FixedDataLog.ErrorScriptable($"그룹을 읽지 못했습니다. {load.GroupName}\n{e}");
                    ok = false;
                }
            }

            foreach (IKeyedAssetStore store in _keyedStores.Values)
            {
                if (!store.OnLoad())
                {
                    ok = false;
                }
            }

            foreach (ISingleAssetStore store in _singleStores.Values)
            {
                if (!store.OnLoad())
                {
                    ok = false;
                }
            }

            return ok;
        }

        public void Clear()
        {
            ClearAssets();
        }

        public bool TryGet<TKey, TAsset>(TKey key, out TAsset asset)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            asset = null;
            if (!_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore store))
            {
                return false;
            }

            if (store is UniqueAssetStore<TKey, TAsset> unique)
            {
                return unique.TryGet(key, out asset);
            }

            FixedDataLog.LogScriptableLookupMismatch(_loggedTryGetMismatch, typeof(TAsset), store.IsMulti, requestMulti: false, store.KeyType);
            return false;
        }

        public bool TryGetAll<TKey, TAsset>(TKey key, out TAsset[] assets)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            assets = null;
            if (!_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore store))
            {
                return false;
            }

            if (store is MultiAssetStore<TKey, TAsset> multi)
            {
                return multi.TryGetAll(key, out assets);
            }

            FixedDataLog.LogScriptableLookupMismatch(_loggedTryGetAllMismatch, typeof(TAsset), store.IsMulti, requestMulti: true, store.KeyType);
            return false;
        }

        public TAsset[] GetValues<TKey, TAsset>()
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (!_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore store))
            {
                return Array.Empty<TAsset>();
            }

            return store.CopyValues<TAsset>();
        }

        public int Count<TKey, TAsset>()
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (!_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore store))
            {
                return 0;
            }

            return store.Count;
        }

        public bool TryGetSingle<TAsset>(out TAsset asset) where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            asset = null;
            if (_singleStores.TryGetValue(typeof(TAsset), out ISingleAssetStore store))
            {
                return store.TryGet(out asset);
            }

            if (_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore keyed))
            {
                FixedDataLog.LogScriptableSingleLookupMismatch(_loggedTryGetSingleMismatch, typeof(TAsset), keyed.IsMulti);
            }

            return false;
        }

        private void ClearAssets()
        {
            foreach (IKeyedAssetStore store in _keyedStores.Values)
            {
                store.Clear();
            }

            foreach (ISingleAssetStore store in _singleStores.Values)
            {
                store.Clear();
            }
        }

        private bool TryAcceptGroupName(string groupName)
        {
            if (string.IsNullOrEmpty(groupName))
            {
                FixedDataLog.ErrorScriptable("그룹 이름이 비어 있습니다.");
                return false;
            }

            if (!_groupNames.Add(groupName))
            {
                FixedDataLog.ErrorScriptable($"그룹({groupName})이 이미 등록되어 있습니다.");
                return false;
            }

            return true;
        }

        private void RejectGroup(string groupName)
        {
            _groupNames.Remove(groupName);
        }

        private UniqueAssetStore<TKey, TAsset> GetOrCreateUniqueStore<TKey, TAsset>(string groupName)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore existing))
            {
                if (existing is UniqueAssetStore<TKey, TAsset> unique)
                {
                    return unique;
                }

                FixedDataLog.LogScriptableStoreConflict(typeof(TAsset), existing.KeyType, typeof(TKey), existing.IsMulti, expectMulti: false, groupName);
                RejectGroup(groupName);
                return null;
            }

            UniqueAssetStore<TKey, TAsset> created = new UniqueAssetStore<TKey, TAsset>();
            _keyedStores.Add(typeof(TAsset), created);
            return created;
        }

        private MultiAssetStore<TKey, TAsset> GetOrCreateMultiStore<TKey, TAsset>(string groupName)
            where TAsset : ScriptableObject, IScriptableAsset<TKey>
        {
            if (_keyedStores.TryGetValue(typeof(TAsset), out IKeyedAssetStore existing))
            {
                if (existing is MultiAssetStore<TKey, TAsset> multi)
                {
                    return multi;
                }

                FixedDataLog.LogScriptableStoreConflict(typeof(TAsset), existing.KeyType, typeof(TKey), existing.IsMulti, expectMulti: true, groupName);
                RejectGroup(groupName);
                return null;
            }

            MultiAssetStore<TKey, TAsset> created = new MultiAssetStore<TKey, TAsset>();
            _keyedStores.Add(typeof(TAsset), created);
            return created;
        }

        private SingleAssetStore<TAsset> GetOrCreateSingleStore<TAsset>(string groupName)
            where TAsset : ScriptableObject, IScriptableCatalogAsset
        {
            if (_singleStores.ContainsKey(typeof(TAsset)))
            {
                FixedDataLog.ErrorScriptable($"{typeof(TAsset).Name} 은 단일 에셋으로 이미 등록되어 있습니다. 그룹: {groupName}");
                RejectGroup(groupName);
                return null;
            }

            SingleAssetStore<TAsset> created = new SingleAssetStore<TAsset>();
            _singleStores.Add(typeof(TAsset), created);
            return created;
        }
    }
}
