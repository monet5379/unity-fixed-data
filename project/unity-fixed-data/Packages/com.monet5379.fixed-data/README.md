# Fixed Data

게임 **고정 데이터**를 다루는 UPM 패키지이다.

## 요구 사항

- Unity **6000.3** 이상

## 설치

레포 루트 [README](../../../../README.md)의 Git URL 또는 `Packages/` 임베디드를 따른다.

## API

행 타입(`IData<TKey>` 구현)과 시트 목록은 소비 프로젝트가 둔다. 패키지는 JSON 배열을 읽어 키로 저장한다.

- **`JsonDataManager`** — `Register` / `RegisterMulti` 로 시트를 등록하고 `Load` 한다. 조회는 `TryGet`, `TryGetAll`, `GetValues`.
- **`IJsonSheetSource`** — 시트 파일명(`StringItem.json` 등) → JSON 텍스트 (Addressables·Resources 등에서 구현)
- **`IData<TKey>`** — `GetKey`, `ParseData`, `OnLoadData`

한 행 타입은 단일 키 저장소와 다중 키 저장소 중 하나만 쓴다. 같은 단일 키 타입의 시트는 한 저장소로 합쳐진다. 중복 키는 나중에 읽은 행을 버린다.

```csharp
JsonDataManager data = new JsonDataManager();
data.Register<string, StringData>("String");
data.Register<string, StringData>("StringItem");
data.RegisterMulti<string, DialogueStringData>("StringDialogue");
data.Load(sheetSource);

if (data.TryGet("SomeKey", out StringData row))
{
    string text = row.GetString(currentLanguage);
}
```

`StringData`, `DialogueStringData`, 언어, 퀘스트·인벤토리 필터는 이 패키지에 없다.

## License

레포 [LICENSE](../../../../LICENSE) (MIT).
