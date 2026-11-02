using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using FixedData;

namespace FixedData.Json
{
    public sealed partial class JsonDataManager
    {
        private interface IRowStore
        {
            Type KeyType { get; }

            bool IsMulti { get; }

            int Count { get; }

            void Clear();

            void OnLoad();

            T[] CopyValues<T>();
        }

        private interface ISheetLoad
        {
            string FileName { get; }

            void Parse(string json, JsonSerializerSettings settings);
        }

        private sealed class SheetLoad<TKey, TRow> : ISheetLoad where TRow : IData<TKey>
        {
            private readonly Action<TRow, string> _add;

            public SheetLoad(string fileName, Action<TRow, string> add)
            {
                FileName = fileName;
                _add = add;
            }

            public string FileName { get; }

            public void Parse(string json, JsonSerializerSettings settings)
            {
                List<TRow> dataList;
                try
                {
                    dataList = JsonConvert.DeserializeObject<List<TRow>>(json, settings);
                }
                catch (Exception e)
                {
                    Debug.LogError(typeof(TRow) + ", Json 파일의 역직렬화 작업 중 에러가 나타났습니다.\n" + e);
                    return;
                }

                if (dataList == null || dataList.Count == 0)
                {
                    Debug.LogError(typeof(TRow) + ", Json 파일을 역직렬화할 수 없습니다. 시트: " + FileName);
                    return;
                }

                for (int i = 0; i < dataList.Count; i++)
                {
                    TRow row = dataList[i];
                    if (row == null)
                    {
                        continue;
                    }

                    try
                    {
                        row.ParseData();
                        _add(row, FileName);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(typeof(TRow) + ", 행 처리 중 에러가 나타났습니다. 시트: " + FileName + "\n" + e);
                    }
                }
            }
        }

        private sealed class UniqueRowStore<TKey, TRow> : IRowStore where TRow : IData<TKey>
        {
            private readonly Dictionary<TKey, TRow> _rows = new();

            public Type KeyType => typeof(TKey);

            public bool IsMulti => false;

            public int Count => _rows.Count;

            public void Add(TRow row, string sheetName)
            {
                TKey key = row.GetKey();
                if (key is null)
                {
                    Debug.LogError($"[JsonDataManager] 키가 없습니다. 시트: {sheetName}");
                    return;
                }

                if (_rows.ContainsKey(key))
                {
                    Debug.LogError(key + ", 같은 키를 가진 데이터가 이미 존재합니다. 시트: " + sheetName);
                    return;
                }

                _rows.Add(key, row);
            }

            public bool TryGet(TKey key, out TRow row)
            {
                if (key is null)
                {
                    row = default;
                    return false;
                }

                return _rows.TryGetValue(key, out row);
            }

            public void Clear()
            {
                _rows.Clear();
            }

            public void OnLoad()
            {
                foreach (TRow row in _rows.Values)
                {
                    try
                    {
                        row.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(typeof(TRow) + ", OnLoadData 중 에러가 나타났습니다.\n" + e);
                    }
                }
            }

            public T[] CopyValues<T>()
            {
                T[] copy = new T[_rows.Count];
                int index = 0;
                foreach (TRow row in _rows.Values)
                {
                    copy[index] = (T)(object)row;
                    index++;
                }

                return copy;
            }
        }

        private sealed class MultiRowStore<TKey, TRow> : IRowStore where TRow : IData<TKey>
        {
            private readonly ListMultiMap<TKey, TRow> _rows = new();

            public Type KeyType => typeof(TKey);

            public bool IsMulti => true;

            public int Count => _rows.Count;

            public void Add(TRow row, string sheetName)
            {
                TKey key = row.GetKey();
                if (key is null)
                {
                    Debug.LogError($"[JsonDataManager] 키가 없습니다. 시트: {sheetName}");
                    return;
                }

                _rows.Add(key, row);
            }

            public bool TryGetAll(TKey key, out TRow[] rows)
            {
                rows = null;
                if (key is null || !_rows.TryGetValue(key, out List<TRow> list))
                {
                    return false;
                }

                rows = list.ToArray();
                return true;
            }

            public void Clear()
            {
                _rows.Clear();
            }

            public void OnLoad()
            {
                _rows.ForEach(row =>
                {
                    try
                    {
                        row.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(typeof(TRow) + ", OnLoadData 중 에러가 나타났습니다.\n" + e);
                    }
                });
            }

            public T[] CopyValues<T>()
            {
                List<T> copy = new List<T>(_rows.Count);
                _rows.ForEach(row => copy.Add((T)(object)row));
                return copy.ToArray();
            }
        }
    }
}
