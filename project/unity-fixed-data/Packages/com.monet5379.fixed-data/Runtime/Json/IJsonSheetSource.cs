namespace FixedData.Json
{
    /// <summary>
    /// JSON 시트 파일명(예: <c>StringItem.json</c>)으로 텍스트를 제공한다. 소비 프로젝트(Addressables 등)가 구현한다.
    /// </summary>
    public interface IJsonSheetSource
    {
        bool TryGetJson(string sheetFileName, out string jsonText);
    }
}
