# Fixed Data

게임 **고정 데이터**(밸런스·설정·마스터 테이블 등)를 Unity에서 다루기 위한 UPM 패키지(`com.monet5379.fixed-data`) 레포다.

패키지는 **JSON 시트 로더**와 **ScriptableObject 카탈로그**다. 행 · 에셋 타입은 소비 프로젝트가 정의한다. 아래 **불변조건**이 이 패키지의 계약이다.

## 설치

**Package Manager → Install package from git URL:**

```text
https://github.com/monet5379/unity-fixed-data.git?path=/project/unity-fixed-data/Packages/com.monet5379.fixed-data#v0.1.0
```

릴리스 태그로 버전을 고정한다. 개발 중인 최신 코드가 필요하면 `#main`을 쓴다.

### 로컬 임베디드

`project/unity-fixed-data/Packages/com.monet5379.fixed-data` 폴더를 소비 프로젝트 `Packages/` 아래에 두면 Package Manager **In Project**에 표시된다.

**이 repo 개발:** Unity 프로젝트는 `project/unity-fixed-data`, 패키지 소스는 `project/unity-fixed-data/Packages/com.monet5379.fixed-data`이다.

> [!NOTE]
> **`Assets/Demo`** 는 레포 내부 놀이터다. 게임 프로젝트에 복사·설치하지 않는다.

패키지 README: [`Packages/com.monet5379.fixed-data/README.md`](project/unity-fixed-data/Packages/com.monet5379.fixed-data/README.md).

## 불변조건

- **설치 단위는 UPM 패키지 하나** — `com.monet5379.fixed-data` (`Packages/` 임베디드 또는 Git URL `path=`).
- **Demo는 계약 밖** — `Assets/Demo`는 개발·재생용이며 소비 프로젝트 필수 경로가 아니다.
- **행·에셋 타입은 소비 프로젝트 소유** — 패키지는 `IData<TKey>` JSON 시트와 `IScriptableAsset<TKey>` 스크립터블 카탈로그를 키로 저장한다. `StringData`·`BuffAsset` 같은 스키마·게임 조건은 패키지에 두지 않는다.
- **`Load`는 오류를 기록하면 `false`를 반환한다** — 해당 `Load` 호출에서 `Debug.LogError`를 한 번이라도 남기면 `false`이다. 성공·허용된 빈 시트만이면 `true`이다.
- **`OnLoadData`는 여러 번 호출돼도 안전해야 한다** — 재로드, Domain Reload 끔 등으로 같은 행·에셋에 대해 반복 호출될 수 있다.

## 동작

| 트리 | asmdef | 역할 |
| --- | --- | --- |
| `Runtime/Core/` | `FixedData.Runtime` | JSON 행 계약 `IData<TKey>` (`GetKey` · `ParseData` · `OnLoadData`) |
| `Runtime/Json/` | `FixedData.Runtime` | `JsonDataManager` · `IJsonSheetSource` |
| `Runtime/Scriptable/` | `FixedData.Runtime` | `ScriptableDataManager` · `IScriptableAsset` · `IScriptableAssetSource` |
| `Tests/Editor/` | `FixedData.Tests.Editor` | EditMode 단위 테스트 |

### JSON 시트

1. `Register` / `RegisterMulti`로 시트 이름과 행 타입을 등록한다. 같은 시트를 두 번 등록하면 거부한다.
2. `Load(IJsonSheetSource)`가 `{시트}.json`을 `List<TRow>`로 역직렬화한다. 시트가 없거나 한 행이 실패하면 로그를 남기고 다음 시트 · 행으로 넘어간다. 소스가 `null`이면 기존 행을 유지하고 `false`.
3. **`[]`(빈 배열)은 허용**하고, JSON `null`은 오류로 본다.
4. 행마다 `ParseData` 후 `GetKey`로 저장한다. `RegisterMulti`는 같은 키에 여러 행을 둔다.
5. 로드가 끝나면 `OnLoadData`를 호출한다. 조회는 `TryGet` / `TryGetAll` / `GetValues`.

### Scriptable 카탈로그

1. `Register` / `RegisterMulti` / `RegisterSingle`로 그룹 이름과 에셋 타입을 등록한다. `RegisterSingle`은 타입당 한 번.
2. `Load(IScriptableAssetSource)`가 그룹별 에셋 배열을 받는다. **등록된 그룹에 에셋이 하나도 없으면 오류**로 본다 (JSON의 빈 배열과 다르다). 파괴된 에셋은 조회 · `OnLoadData`에서 빠진다.
3. 조회는 `TryGet` / `TryGetAll` / `GetValues` / `TryGetSingle`. 경로 필터 · Clone · 게임 검증은 소스와 호출 쪽 몫이다.

할당 없이 조회하는 API(`IReadOnlyList` 반환 등)는 아직 없다.

## 이 패키지가 아닌 것

- 런타임 세이브·프로필 슬롯 레이아웃 ([unity-save-layout](https://github.com/monet5379/unity-save-layout))
- Addressables·리소스 Lookup ([unity-addressable](https://github.com/monet5379/unity-addressable))
- `.meta` 수동 편집

## 문서

| | |
| --- | --- |
| [README.md](README.md) | Install · 불변조건 |

## License

[MIT](LICENSE)
