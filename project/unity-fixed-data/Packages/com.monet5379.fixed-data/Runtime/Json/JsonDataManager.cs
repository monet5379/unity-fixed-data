using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using FixedData;

namespace FixedData.Json
{
    public sealed partial class JsonDataManager
    {
        private readonly List<ISheetLoad> _loads = new();
        private readonly Dictionary<Type, IRowStore> _stores = new();
        private readonly HashSet<string> _sheetFileNames = new();
        private readonly HashSet<Type> _loggedTryGetMismatch = new();
        private readonly HashSet<Type> _loggedTryGetAllMismatch = new();

        public void Register<TKey, TRow>(string sheetName) where TRow : IData<TKey>
        {
            if (!TryAcceptSheetName(sheetName))
            {
                return;
            }

            UniqueRowStore<TKey, TRow> store = GetOrCreateUniqueStore<TKey, TRow>(sheetName);
            if (store == null)
            {
                return;
            }

            _loads.Add(new SheetLoad<TKey, TRow>(ToFileName(sheetName), store.Add));
        }

        public void RegisterMulti<TKey, TRow>(string sheetName) where TRow : IData<TKey>
        {
            if (!TryAcceptSheetName(sheetName))
            {
                return;
            }

            MultiRowStore<TKey, TRow> store = GetOrCreateMultiStore<TKey, TRow>(sheetName);
            if (store == null)
            {
                return;
            }

            _loads.Add(new SheetLoad<TKey, TRow>(ToFileName(sheetName), store.Add));
        }

        public void Load(IJsonSheetSource source)
        {
            if (source == null)
            {
                Debug.LogError("[JsonDataManager] IJsonSheetSource 가 없습니다.");
                return;
            }

            ClearRows();

            JsonSerializerSettings deserializeSettings = new JsonSerializerSettings
            {
                ContractResolver = new PrivateSetterContractResolver(),
            };

            for (int i = 0; i < _loads.Count; i++)
            {
                ISheetLoad load = _loads[i];
                try
                {
                    if (!source.TryGetJson(load.FileName, out string json))
                    {
                        Debug.LogError($"[JsonDataManager] 시트를 찾지 못했습니다. {load.FileName}");
                        continue;
                    }

                    if (string.IsNullOrEmpty(json))
                    {
                        Debug.LogError($"[JsonDataManager] 시트 내용이 비어 있습니다. {load.FileName}");
                        continue;
                    }

                    load.Parse(json, deserializeSettings);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[JsonDataManager] 시트를 읽지 못했습니다. {load.FileName}\n{e}");
                }
            }

            foreach (IRowStore store in _stores.Values)
            {
                store.OnLoad();
            }
        }

        public void Clear()
        {
            ClearRows();
        }

        public bool TryGet<TKey, TRow>(TKey key, out TRow row) where TRow : IData<TKey>
        {
            row = default;
            if (!_stores.TryGetValue(typeof(TRow), out IRowStore store))
            {
                return false;
            }

            if (store is UniqueRowStore<TKey, TRow> unique)
            {
                return unique.TryGet(key, out row);
            }

            LogLookupMismatch(_loggedTryGetMismatch, store, typeof(TRow), multi: false);
            return false;
        }

        public bool TryGetAll<TKey, TRow>(TKey key, out TRow[] rows) where TRow : IData<TKey>
        {
            rows = null;
            if (!_stores.TryGetValue(typeof(TRow), out IRowStore store))
            {
                return false;
            }

            if (store is MultiRowStore<TKey, TRow> multi)
            {
                return multi.TryGetAll(key, out rows);
            }

            LogLookupMismatch(_loggedTryGetAllMismatch, store, typeof(TRow), multi: true);
            return false;
        }

        public TRow[] GetValues<TKey, TRow>() where TRow : IData<TKey>
        {
            if (!_stores.TryGetValue(typeof(TRow), out IRowStore store))
            {
                return Array.Empty<TRow>();
            }

            return store.CopyValues<TRow>();
        }

        public int Count<TKey, TRow>() where TRow : IData<TKey>
        {
            if (!_stores.TryGetValue(typeof(TRow), out IRowStore store))
            {
                return 0;
            }

            return store.Count;
        }

        private void ClearRows()
        {
            foreach (IRowStore store in _stores.Values)
            {
                store.Clear();
            }
        }

        private bool TryAcceptSheetName(string sheetName)
        {
            if (string.IsNullOrEmpty(sheetName))
            {
                Debug.LogError("[JsonDataManager] 시트 이름이 비어 있습니다.");
                return false;
            }

            string fileName = ToFileName(sheetName);
            if (!_sheetFileNames.Add(fileName))
            {
                Debug.LogError($"[JsonDataManager] 시트({fileName})가 이미 등록되어 있습니다.");
                return false;
            }

            return true;
        }

        private void RejectSheet(string sheetName)
        {
            _sheetFileNames.Remove(ToFileName(sheetName));
        }

        private UniqueRowStore<TKey, TRow> GetOrCreateUniqueStore<TKey, TRow>(string sheetName) where TRow : IData<TKey>
        {
            if (_stores.TryGetValue(typeof(TRow), out IRowStore existing))
            {
                if (existing is UniqueRowStore<TKey, TRow> unique)
                {
                    return unique;
                }

                LogStoreConflict(existing, typeof(TRow), typeof(TKey), expectMulti: false, sheetName);
                RejectSheet(sheetName);
                return null;
            }

            UniqueRowStore<TKey, TRow> created = new UniqueRowStore<TKey, TRow>();
            _stores.Add(typeof(TRow), created);
            return created;
        }

        private MultiRowStore<TKey, TRow> GetOrCreateMultiStore<TKey, TRow>(string sheetName) where TRow : IData<TKey>
        {
            if (_stores.TryGetValue(typeof(TRow), out IRowStore existing))
            {
                if (existing is MultiRowStore<TKey, TRow> multi)
                {
                    return multi;
                }

                LogStoreConflict(existing, typeof(TRow), typeof(TKey), expectMulti: true, sheetName);
                RejectSheet(sheetName);
                return null;
            }

            MultiRowStore<TKey, TRow> created = new MultiRowStore<TKey, TRow>();
            _stores.Add(typeof(TRow), created);
            return created;
        }

        private static void LogStoreConflict(IRowStore existing, Type rowType, Type keyType, bool expectMulti, string sheetName)
        {
            if (existing.KeyType != keyType)
            {
                Debug.LogError($"[JsonDataManager] {rowType.Name} 은 키 타입 {existing.KeyType.Name} 으로 등록되어 있습니다. 시트: {sheetName}");
                return;
            }

            if (existing.IsMulti != expectMulti)
            {
                string kind = existing.IsMulti ? "다중 행" : "단일 행";
                Debug.LogError($"[JsonDataManager] {rowType.Name} 은 {kind}으로 등록되어 있습니다. 시트: {sheetName}");
            }
        }

        private static void LogLookupMismatch(HashSet<Type> logged, IRowStore store, Type rowType, bool multi)
        {
            if (!logged.Add(rowType))
            {
                return;
            }

            if (store.IsMulti != multi)
            {
                string message = store.IsMulti
                    ? $"[JsonDataManager] {rowType.Name} 은 다중 행 시트입니다. TryGetAll 을 사용합니다."
                    : $"[JsonDataManager] {rowType.Name} 은 단일 행 시트입니다. TryGet 을 사용합니다.";
                Debug.LogError(message);
                return;
            }

            Debug.LogError($"[JsonDataManager] {rowType.Name} 의 키 타입은 {store.KeyType.Name} 입니다.");
        }

        private static string ToFileName(string sheetName)
        {
            if (sheetName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                return sheetName;
            }

            return sheetName + ".json";
        }
    }
}
