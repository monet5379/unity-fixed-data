using System;
using System.Collections.Generic;
using UnityEngine;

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
                Debug.LogError($"[ScriptableDataManager] {typeof(TAsset).Name} 은 단일 에셋으로 등록되어 있습니다. 그룹: {groupName}");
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
                Debug.LogError($"[ScriptableDataManager] {typeof(TAsset).Name} 은 단일 에셋으로 등록되어 있습니다. 그룹: {groupName}");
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
                Debug.LogError($"[ScriptableDataManager] {typeof(TAsset).Name} 은 키 에셋으로 등록되어 있습니다. 그룹: {groupName}");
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

        public void Load(IScriptableAssetSource source)
        {
            if (source == null)
            {
                Debug.LogError("[ScriptableDataManager] IScriptableAssetSource 가 없습니다.");
                return;
            }

            ClearAssets();

            for (int i = 0; i < _loads.Count; i++)
            {
                IAssetLoad load = _loads[i];
                try
                {
                    load.Load(source);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ScriptableDataManager] 그룹을 읽지 못했습니다. {load.GroupName}\n{e}");
                }
            }

            foreach (IKeyedAssetStore store in _keyedStores.Values)
            {
                store.OnLoad();
            }

            foreach (ISingleAssetStore store in _singleStores.Values)
            {
                store.OnLoad();
            }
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

            LogLookupMismatch(_loggedTryGetMismatch, store, typeof(TAsset), multi: false);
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

            LogLookupMismatch(_loggedTryGetAllMismatch, store, typeof(TAsset), multi: true);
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
                LogSingleLookupMismatch(_loggedTryGetSingleMismatch, keyed, typeof(TAsset));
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
                Debug.LogError("[ScriptableDataManager] 그룹 이름이 비어 있습니다.");
                return false;
            }

            if (!_groupNames.Add(groupName))
            {
                Debug.LogError($"[ScriptableDataManager] 그룹({groupName})이 이미 등록되어 있습니다.");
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

                LogStoreConflict(existing, typeof(TAsset), typeof(TKey), expectMulti: false, groupName);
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

                LogStoreConflict(existing, typeof(TAsset), typeof(TKey), expectMulti: true, groupName);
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
                Debug.LogError($"[ScriptableDataManager] {typeof(TAsset).Name} 은 단일 에셋으로 이미 등록되어 있습니다. 그룹: {groupName}");
                RejectGroup(groupName);
                return null;
            }

            SingleAssetStore<TAsset> created = new SingleAssetStore<TAsset>();
            _singleStores.Add(typeof(TAsset), created);
            return created;
        }

        private static void LogStoreConflict(IKeyedAssetStore existing, Type assetType, Type keyType, bool expectMulti, string groupName)
        {
            if (existing.KeyType != keyType)
            {
                Debug.LogError($"[ScriptableDataManager] {assetType.Name} 은 키 타입 {existing.KeyType.Name} 으로 등록되어 있습니다. 그룹: {groupName}");
                return;
            }

            if (existing.IsMulti != expectMulti)
            {
                string kind = existing.IsMulti ? "다중 키" : "단일 키";
                Debug.LogError($"[ScriptableDataManager] {assetType.Name} 은 {kind}으로 등록되어 있습니다. 그룹: {groupName}");
            }
        }

        private static void LogLookupMismatch(HashSet<Type> logged, IKeyedAssetStore store, Type assetType, bool multi)
        {
            if (!logged.Add(assetType))
            {
                return;
            }

            if (store.IsMulti != multi)
            {
                string message = store.IsMulti
                    ? $"[ScriptableDataManager] {assetType.Name} 은 다중 키 그룹입니다. TryGetAll 을 사용합니다."
                    : $"[ScriptableDataManager] {assetType.Name} 은 단일 키 그룹입니다. TryGet 을 사용합니다.";
                Debug.LogError(message);
                return;
            }

            Debug.LogError($"[ScriptableDataManager] {assetType.Name} 의 키 타입은 {store.KeyType.Name} 입니다.");
        }

        private static void LogSingleLookupMismatch(HashSet<Type> logged, IKeyedAssetStore store, Type assetType)
        {
            if (!logged.Add(assetType))
            {
                return;
            }

            string message = store.IsMulti
                ? $"[ScriptableDataManager] {assetType.Name} 은 다중 키 그룹입니다. TryGetAll 을 사용합니다."
                : $"[ScriptableDataManager] {assetType.Name} 은 단일 키 그룹입니다. TryGet 을 사용합니다.";
            Debug.LogError(message);
        }
    }
}
