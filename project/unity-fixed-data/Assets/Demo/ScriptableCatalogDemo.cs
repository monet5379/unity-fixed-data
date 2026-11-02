using System.Collections.Generic;
using FixedData.Scriptable;
using UnityEngine;

namespace FixedData.Demo
{
    public sealed class ScriptableCatalogDemo : MonoBehaviour
    {
        private void Start()
        {
            DemoDefineAsset define = ScriptableObject.CreateInstance<DemoDefineAsset>();
            DemoItemAsset itemA = ScriptableObject.CreateInstance<DemoItemAsset>();
            DemoItemAsset itemB = ScriptableObject.CreateInstance<DemoItemAsset>();

            itemA.Init(1, "Alpha");
            itemB.Init(2, "Beta");
            define.Init("Scriptable Demo");

            Dictionary<string, ScriptableObject[]> groups = new Dictionary<string, ScriptableObject[]>
            {
                { "DemoDefine", new ScriptableObject[] { define } },
                { "DemoItem", new ScriptableObject[] { itemA, itemB } },
            };

            ScriptableDataManager data = new ScriptableDataManager();
            data.RegisterSingle<DemoDefineAsset>("DemoDefine");
            data.Register<int, DemoItemAsset>("DemoItem");
            data.Load(new InMemoryScriptableAssetSource(groups));

            if (data.TryGetSingle(out DemoDefineAsset loadedDefine))
            {
                Debug.Log($"[ScriptableCatalogDemo] Define title = {loadedDefine.Title}");
            }

            DemoItemAsset[] items = data.GetValues<int, DemoItemAsset>();
            Debug.Log($"[ScriptableCatalogDemo] Items {items.Length}");
            for (int i = 0; i < items.Length; i++)
            {
                Debug.Log($"[ScriptableCatalogDemo] Item {items[i].Id} = {items[i].Label}");
            }

            if (data.TryGet(1, out DemoItemAsset one))
            {
                Debug.Log($"[ScriptableCatalogDemo] TryGet(1) = {one.Label}");
            }

            Destroy(define);
            Destroy(itemA);
            Destroy(itemB);
        }
    }
}
