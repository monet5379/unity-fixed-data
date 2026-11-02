using System.Collections.Generic;
using FixedData.Scriptable;
using UnityEngine;

namespace FixedData.Demo
{
    internal sealed class InMemoryScriptableAssetSource : IScriptableAssetSource
    {
        private readonly Dictionary<string, ScriptableObject[]> _groups;

        public InMemoryScriptableAssetSource(Dictionary<string, ScriptableObject[]> groups)
        {
            _groups = groups;
        }

        public bool TryGetAssets<TAsset>(string groupName, out TAsset[] assets) where TAsset : ScriptableObject
        {
            assets = null;
            if (_groups == null || !_groups.TryGetValue(groupName, out ScriptableObject[] raw) || raw == null)
            {
                return false;
            }

            List<TAsset> typed = new List<TAsset>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                ScriptableObject item = raw[i];
                if (item == null)
                {
                    continue;
                }

                if (item is TAsset match)
                {
                    typed.Add(match);
                    continue;
                }

                Debug.LogError($"[InMemoryScriptableAssetSource] 그룹({groupName})에 {typeof(TAsset).Name} 이 아닌 에셋이 있습니다. {item.GetType().Name}");
                return false;
            }

            assets = typed.ToArray();
            return true;
        }
    }
}
