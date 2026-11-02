using UnityEngine;

namespace FixedData.Scriptable
{
    /// <summary>
    /// 그룹 이름(예: <c>Buff</c>)으로 이미 로드된 스크립터블 에셋 목록을 제공한다. 소비 프로젝트(Addressables·Resources 등)가 구현한다.
    /// </summary>
    public interface IScriptableAssetSource
    {
        bool TryGetAssets<TAsset>(string groupName, out TAsset[] assets) where TAsset : ScriptableObject;
    }
}
