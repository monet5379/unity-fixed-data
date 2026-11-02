# Fixed Data

게임 **고정 데이터**를 다루는 UPM 패키지이다.

## 요구 사항

- Unity **6000.3** 이상
- **`com.unity.nuget.newtonsoft-json`** — JSON 시트 역직렬화 (`package.json`에 선언됨. Package Manager가 함께 설치한다)

## 설치

레포 루트 [README](../../../../README.md)의 Git URL 또는 `Packages/` 임베디드를 따른다.

## API

행 타입(`IData<TKey>`)·시트 목록, 스크립터블 에셋 타입·그룹 이름은 소비 프로젝트가 둔다.

### JSON

패키지는 JSON 배열을 읽어 키로 저장한다.

- **`JsonDataManager`** — `Register` / `RegisterMulti` 로 시트를 등록하고 `Load` 한다. `Load`는 오류 로그가 없으면 `true`, 있으면 `false`이다. 조회는 `TryGet`, `TryGetAll`, `GetValues`.
- **`IJsonSheetSource`** — 시트 파일명(`StringItem.json` 등) → JSON 텍스트 (Addressables·Resources 등에서 구현)
- **`IData<TKey>`** — `GetKey`, `ParseData`, `OnLoadData`

한 행 타입은 단일 키 저장소와 다중 키 저장소 중 하나만 쓴다. 같은 단일 키 타입의 시트는 한 저장소로 합쳐진다. 중복 키는 등록을 거부한다. 시트 JSON이 **빈 배열 `[]`** 이면 행이 없는 정상 상태로 본다.

**IL2CPP / 코드 스트리핑:** 역직렬화되는 행 타입은 런타임에 유지되어야 한다. 행 클래스에 `[Preserve]`( `UnityEngine.Scripting` )를 붙이거나, 프로젝트에 `link.xml`로 타입을 보존한다.

```csharp
JsonDataManager data = new JsonDataManager();
data.Register<string, StringData>("String");
data.Register<string, StringData>("StringItem");
data.RegisterMulti<string, DialogueStringData>("StringDialogue");

if (!data.Load(sheetSource))
{
    // Load 중 오류 로그가 있었다
}

if (data.TryGet("SomeKey", out StringData row))
{
    string text = row.GetString(currentLanguage);
}
```

### Scriptable

이미 로드된 `ScriptableObject` 를 그룹 이름으로 모아 키로 저장한다.

- **`ScriptableDataManager`** — `Register` / `RegisterMulti` / `RegisterSingle` 로 그룹을 등록하고 `Load` 한다. `Load`는 오류 로그가 없으면 `true`, 있으면 `false`이다. 조회는 `TryGet`, `TryGetAll`, `GetValues`, `TryGetSingle`.
- **`IScriptableAssetSource`** — 그룹 이름 → 에셋 배열 (Addressables·Resources 등에서 구현)
- **`IScriptableAsset<TKey>`** — `GetKey`, `OnLoadData`
- **`IScriptableCatalogAsset`** — 키 없는 단일 에셋용 `OnLoadData`

한 에셋 타입은 단일 키·다중 키·단일 에셋 중 하나만 쓴다. 같은 단일 키 타입의 그룹은 한 저장소로 합쳐진다. 같은 타입의 `RegisterSingle` 은 한 번만 등록된다. 파괴된 에셋은 조회에서 빠진다.

```csharp
ScriptableDataManager data = new ScriptableDataManager();
data.Register<int, BuffAsset>("Buff");
data.RegisterMulti<int, SkillAnimationAsset>("SkillAnimation");
data.RegisterSingle<GameDefineAsset>("GameDefine");

if (!data.Load(assetSource))
{
    // Load 중 오류 로그가 있었다
}

if (data.TryGet(buffId, out BuffAsset buff))
{
    // ...
}
```

`StringData`, `DialogueStringData`, `BuffAsset`, 언어, 퀘스트·인벤토리 필터는 이 패키지에 없다.

## License

레포 [LICENSE](../../../../LICENSE) (MIT).
