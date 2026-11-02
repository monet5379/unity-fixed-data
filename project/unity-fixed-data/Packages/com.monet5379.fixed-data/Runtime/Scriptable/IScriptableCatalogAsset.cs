namespace FixedData.Scriptable
{
    /// <summary>
    /// 카탈로그 로드 후 호출되는 스크립터블 에셋 계약.
    /// </summary>
    public interface IScriptableCatalogAsset
    {
        void OnLoadData();
    }
}
