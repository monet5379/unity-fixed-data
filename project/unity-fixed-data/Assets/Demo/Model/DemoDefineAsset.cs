using FixedData.Scriptable;
using UnityEngine;

namespace FixedData.Demo
{
    [CreateAssetMenu(fileName = "DemoDefine", menuName = "FixedData/Demo/Define")]
    public sealed class DemoDefineAsset : ScriptableObject, IScriptableCatalogAsset
    {
        [SerializeField] private string _title = "Demo";

        public string Title => _title;

        public void Init(string title)
        {
            _title = title;
        }

        public void OnLoadData()
        {
        }
    }
}
