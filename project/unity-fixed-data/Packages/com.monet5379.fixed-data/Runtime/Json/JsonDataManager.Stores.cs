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

            bool OnLoad();

            T[] CopyValues<T>();
        }

        private interface ISheetLoad
        {
            string FileName { get; }

            bool Parse(string json, JsonSerializerSettings settings);
        }

        private sealed class SheetLoad<TKey, TRow> : ISheetLoad where TRow : IData<TKey>
        {
            private readonly Func<TRow, string, bool> _add;

            public SheetLoad(string fileName, Func<TRow, string, bool> add)
            {
                FileName = fileName;
                _add = add;
            }

            public string FileName { get; }

            public bool Parse(string json, JsonSerializerSettings settings)
            {
                List<TRow> dataList;
                try
                {
                    dataList = JsonConvert.DeserializeObject<List<TRow>>(json, settings);
                }
                catch (Exception e)
                {
                    FixedDataLog.RowProcessingError(typeof(TRow), "Json 파일의 역직렬화 작업 중 에러가 나타났습니다.\n" + e);
                    return false;
                }

                if (dataList == null)
                {
                    FixedDataLog.RowProcessingError(typeof(TRow), "Json 파일을 역직렬화할 수 없습니다. 시트: " + FileName);
                    return false;
                }

                if (dataList.Count == 0)
                {
                    return true;
                }

                bool ok = true;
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
                        if (!_add(row, FileName))
                        {
                            ok = false;
                        }
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TRow), "행 처리 중 에러가 나타났습니다. 시트: " + FileName + "\n" + e);
                        ok = false;
                    }
                }

                return ok;
            }
        }

        private sealed class UniqueRowStore<TKey, TRow> : IRowStore where TRow : IData<TKey>
        {
            private readonly Dictionary<TKey, TRow> _rows = new();

            public Type KeyType => typeof(TKey);

            public bool IsMulti => false;

            public int Count => _rows.Count;

            public bool Add(TRow row, string sheetName)
            {
                TKey key = row.GetKey();
                if (key is null)
                {
                    FixedDataLog.ErrorJson($"키가 없습니다. 시트: {sheetName}");
                    return false;
                }

                if (_rows.ContainsKey(key))
                {
                    Debug.LogError(key + ", 같은 키를 가진 데이터가 이미 존재합니다. 시트: " + sheetName);
                    return false;
                }

                _rows.Add(key, row);
                return true;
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

            public bool OnLoad()
            {
                bool ok = true;
                foreach (TRow row in _rows.Values)
                {
                    try
                    {
                        row.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TRow), "OnLoadData 중 에러가 나타났습니다.\n" + e);
                        ok = false;
                    }
                }

                return ok;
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

            public bool Add(TRow row, string sheetName)
            {
                TKey key = row.GetKey();
                if (key is null)
                {
                    FixedDataLog.ErrorJson($"키가 없습니다. 시트: {sheetName}");
                    return false;
                }

                _rows.Add(key, row);
                return true;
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

            public bool OnLoad()
            {
                bool ok = true;
                _rows.ForEach(row =>
                {
                    try
                    {
                        row.OnLoadData();
                    }
                    catch (Exception e)
                    {
                        FixedDataLog.RowProcessingError(typeof(TRow), "OnLoadData 중 에러가 나타났습니다.\n" + e);
                        ok = false;
                    }
                });
                return ok;
            }

            public T[] CopyValues<T>()
            {
                T[] copy = new T[_rows.Count];
                int index = 0;
                _rows.ForEach(row =>
                {
                    copy[index] = (T)(object)row;
                    index++;
                });
                return copy;
            }
        }
    }
}
