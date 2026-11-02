using FixedData.Scriptable;
using UnityEngine;

namespace FixedData.Demo
{
    [CreateAssetMenu(fileName = "DemoItem", menuName = "FixedData/Demo/Item")]
    public sealed class DemoItemAsset : ScriptableObject, IScriptableAsset<int>
    {
        [SerializeField] private int _id;
        [SerializeField] private string _label;

        public int Id => _id;

        public string Label => _label;

        public void Init(int id, string label)
        {
            _id = id;
            _label = label;
        }

        public int GetKey()
        {
            return _id;
        }

        public void OnLoadData()
        {
        }
    }
}
