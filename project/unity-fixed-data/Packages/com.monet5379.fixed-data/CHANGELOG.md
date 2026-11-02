# Changelog

## [0.1.0] — 2026-11-02

### Changed

- `JsonDataManager.Load` · `ScriptableDataManager.Load`가 `bool`을 반환한다. 해당 호출에서 오류 로그(`Debug.LogError`)가 있으면 `false`이다.
- JSON 시트 내용이 빈 배열 `[]`이면 오류 없이 허용한다. JSON `null`은 계속 오류로 처리한다.

### Added

- EditMode 테스트 (`FixedData.Tests.Editor` — `JsonDataManagerTests`, `ScriptableDataManagerTests`)
- 공통 오류 로그 헬퍼 `FixedDataLog` (`Runtime/Core/`)

### Removed

- 쓰이지 않던 내부 멤버 (`IKeyedAssetStore.AssetType`, `ISingleAssetStore.AssetType` 및 구현 프로퍼티)

## [0.0.1] — 2026-11-02

### Added

- UPM 패키지 골격 (`FixedData.Runtime` asmdef)
- `JsonDataManager` — 소비 프로젝트가 등록한 `IData` 시트의 JSON 로드·키 저장
- `ScriptableDataManager` — 소비 프로젝트가 등록한 스크립터블 에셋 카탈로그·키 저장
- 레포 문서·dev 프로젝트 레이아웃
