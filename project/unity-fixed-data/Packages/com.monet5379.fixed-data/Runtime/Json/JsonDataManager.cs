using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using FixedData;

namespace FixedData.Json
{
    public sealed partial class JsonDataManager
    {
        private static readonly JsonSerializerSettings DeserializeSettings = new JsonSerializerSettings
        {
            ContractResolver = new PrivateSetterContractResolver(),
        };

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

        public bool Load(IJsonSheetSource source)
        {
            if (source == null)
            {
                FixedDataLog.ErrorJson("IJsonSheetSource 가 없습니다.");
                return false;
            }

            bool ok = true;
            ClearRows();

            for (int i = 0; i < _loads.Count; i++)
            {
                ISheetLoad load = _loads[i];
                try
                {
                    if (!source.TryGetJson(load.FileName, out string json))
                    {
                        FixedDataLog.ErrorJson($"시트를 찾지 못했습니다. {load.FileName}");
                        ok = false;
                        continue;
                    }

                    if (string.IsNullOrEmpty(json))
                    {
                        FixedDataLog.ErrorJson($"시트 내용이 비어 있습니다. {load.FileName}");
                        ok = false;
                        continue;
                    }

                    if (!load.Parse(json, DeserializeSettings))
                    {
                        ok = false;
                    }
                }
                catch (Exception e)
                {
                    FixedDataLog.ErrorJson($"시트를 읽지 못했습니다. {load.FileName}\n{e}");
                    ok = false;
                }
            }

            foreach (IRowStore store in _stores.Values)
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

            FixedDataLog.LogJsonLookupMismatch(_loggedTryGetMismatch, typeof(TRow), store.IsMulti, requestMulti: false, store.KeyType);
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

            FixedDataLog.LogJsonLookupMismatch(_loggedTryGetAllMismatch, typeof(TRow), store.IsMulti, requestMulti: true, store.KeyType);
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
                FixedDataLog.ErrorJson("시트 이름이 비어 있습니다.");
                return false;
            }

            string fileName = ToFileName(sheetName);
            if (!_sheetFileNames.Add(fileName))
            {
                FixedDataLog.ErrorJson($"시트({fileName})가 이미 등록되어 있습니다.");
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

                FixedDataLog.LogJsonStoreConflict(typeof(TRow), existing.KeyType, typeof(TKey), existing.IsMulti, expectMulti: false, sheetName);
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

                FixedDataLog.LogJsonStoreConflict(typeof(TRow), existing.KeyType, typeof(TKey), existing.IsMulti, expectMulti: true, sheetName);
                RejectSheet(sheetName);
                return null;
            }

            MultiRowStore<TKey, TRow> created = new MultiRowStore<TKey, TRow>();
            _stores.Add(typeof(TRow), created);
            return created;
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
