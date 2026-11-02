namespace FixedData.Scriptable
{
    /// <summary>
    /// 키로 조회되는 스크립터블 에셋 계약.
    /// </summary>
    public interface IScriptableAsset<TKey> : IScriptableCatalogAsset
    {
        TKey GetKey();
    }
}
