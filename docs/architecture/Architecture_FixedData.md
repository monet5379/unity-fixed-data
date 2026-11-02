# Architecture: FixedData

## 개요 (Overview)

*고정 데이터 도메인을 UPM(`com.monet5379.fixed-data`)으로 분리하고, 레포 dev 프로젝트와 소비 프로젝트 설치 경계를 명확히 한다.*

패키지는 JSON 시트 로더와 스크립터블 카탈로그다. 행·에셋 타입은 소비 프로젝트가 둔다. **계약(불변조건) 정본**은 [루트 README](../../README.md)이다.

## 책임과 경계 (Responsibilities & Boundaries)

*패키지 Runtime(·Editor) asmdef와 `Assets/Demo` dev 경계를 구분한다.*

### 포함 범위 (In Scope)

- `Packages/com.monet5379.fixed-data/` — UPM 소스 (Git `path=` 설치 대상)
- 레포 `project/unity-fixed-data/` — Unity **6000.3** dev 프로젝트

### 제외 범위 (Out of Scope)

- `Assets/Demo` — 놀이터·검증용 (UPM·출시 복사 대상 아님)
- Unity 템플릿 기본 `Assets/Scenes` · URP 설정 — dev 프로젝트 부트스트랩만

**향후 검토(현재 공개 API 없음):** 할당 없이 조회하는 API(`IReadOnlyList` 반환 등), `GetValues`에서 키 타입 인자 생략 — 새 API 설계가 필요하므로 v0.1.0 범위 밖이다.

## 주요 타입과 관계 (Key Types & Relationships)

| 트리 | asmdef | 역할 |
| --- | --- | --- |
| `Runtime/Core/IData.cs` | `FixedData.Runtime` | JSON 행 계약 (`GetKey`, `ParseData`, `OnLoadData`) |
| `Runtime/Core/FixedDataLog.cs` | `FixedData.Runtime` | 매니저 공통 오류 로그 (internal) |
| `Runtime/Json/` | `FixedData.Runtime` | `JsonDataManager`, `IJsonSheetSource` |
| `Runtime/Scriptable/` | `FixedData.Runtime` | `ScriptableDataManager`, `IScriptableAsset`, `IScriptableAssetSource` |
| `Tests/Editor/` | `FixedData.Tests.Editor` | EditMode 단위 테스트 (Test Runner) |
| `Assets/Demo/Model/` | `FixedData.Demo` | 놀이터 행·에셋 샘플 (설치 대상 아님) |
| `Assets/Demo/JsonSheetDemo.cs` | `FixedData.Demo` | 라벨 `JSON` Addressables 를 로드해 시트를 로그 |
| `Assets/Demo/ScriptableCatalogDemo.cs` | `FixedData.Demo` | `CreateInstance` 로 등록·조회를 로그 |

## 흐름 (Runtime)

### JSON

1. 소비 프로젝트가 `Register` / `RegisterMulti` 로 시트 이름과 행 타입을 등록한다.
2. `Load(IJsonSheetSource)` 가 `{시트}.json` 텍스트를 받아 `List<TRow>` 로 역직렬화한다. **반환값:** 이번 `Load` 호출에서 `Debug.LogError`를 한 번이라도 남기면 `false`, 그렇지 않으면 `true`이다. 소스가 `null`이면 기존 행을 유지하고 `false`이다. 시트가 없거나 한 행이 실패하면 로그를 남기고 다음 시트·행을 계속한다. JSON 내용이 **`[]`(빈 배열)** 이면 오류 없이 허용한다. JSON **`null`** 은 오류이다.
3. 각 행의 `ParseData` 후 `GetKey` 로 저장한다. `RegisterMulti` 는 같은 키에 여러 행을 둔다. 시트 중복 등록은 거부한다.
4. 로드가 끝나면 저장된 행의 `OnLoadData` 를 호출한다. **재로드·Domain Reload 끔** 등으로 같은 행에 여러 번 호출될 수 있으므로 구현은 idempotent 하게 둔다.
5. 조회는 `TryGet` / `TryGetAll` / `GetValues`. 언어 선택과 퀘스트 조건은 행 타입·호출 쪽에 둔다.

### Scriptable

1. 소비 프로젝트가 `Register` / `RegisterMulti` / `RegisterSingle` 로 그룹 이름과 에셋 타입을 등록한다.
2. `Load(IScriptableAssetSource)` 가 그룹별 에셋 배열을 받는다. **반환값:** 이번 `Load` 호출에서 `Debug.LogError`를 한 번이라도 남기면 `false`, 그렇지 않으면 `true`이다. 소스가 `null`이면 기존 에셋을 유지하고 `false`이다. 그룹이 없거나 한 에셋이 실패하면 로그를 남기고 계속한다. 등록된 그룹에 에셋이 하나도 없으면 오류로 본다(JSON의 빈 배열과 다름).
3. 키 있는 에셋은 `GetKey` 로 저장한다. `RegisterMulti` 는 같은 키에 여러 에셋을 둔다. `RegisterSingle` 은 타입당 한 번만 등록된다. 파괴된 에셋은 조회·`OnLoadData` 에서 빠진다.
4. 로드가 끝나면 `OnLoadData` 를 호출한다. JSON과 같이 **여러 번 호출돼도 안전**해야 한다.
5. 조회는 `TryGet` / `TryGetAll` / `GetValues` / `TryGetSingle`. 경로 필터·Clone·게임 검증은 소스·호출 쪽에 둔다.

## 불변조건 (Invariants)

- README [불변조건](../../README.md)과 동일하게 유지한다.
- **확인 필요:** 도메인별 데이터 정본(에셋 vs JSON vs 코드 생성)과 버전 호환 규칙.

## 변경 가이드 (Change Guide)

- 공개 API·스키마·불변조건 변경 → README 먼저, 이 문서 해당 절 갱신.
- asmdef·폴더 추가 → 이 문서 「주요 타입」 표와 [architecture README](README.md) 코드 위치 표.

## 관련 문서 (Related)

- [패키지 README](../../project/unity-fixed-data/Packages/com.monet5379.fixed-data/README.md)
- [Kit PackageLayout](https://github.com/monet5379/unity-studio-kit/blob/main/docs/personal/PackageLayout.md)
