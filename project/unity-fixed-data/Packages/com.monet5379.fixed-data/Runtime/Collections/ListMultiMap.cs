using System;
using System.Collections.Generic;

namespace FixedData
{
    [Serializable]
    internal class ListMultiMap<TKey, TValue>
    {
        private readonly Dictionary<TKey, List<TValue>> storage = new();

        public int Count
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<TKey, List<TValue>> kvp in storage)
                {
                    count += kvp.Value.Count;
                }

                return count;
            }
        }

        public void Add(TKey key, TValue value)
        {
            if (!storage.TryGetValue(key, out List<TValue> list))
            {
                list = new List<TValue>();
                storage[key] = list;
            }

            list.Add(value);
        }

        public void Clear()
        {
            storage.Clear();
        }

        public bool TryGetValue(TKey key, out List<TValue> values)
        {
            if (storage.TryGetValue(key, out values))
            {
                return true;
            }

            values = null;
            return false;
        }

        public void ForEach(Action<TValue> action)
        {
            foreach (List<TValue> list in storage.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    action(list[i]);
                }
            }
        }
    }
}
