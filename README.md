# Fixed Data

게임 **고정 데이터**(밸런스·설정·마스터 테이블 등)를 Unity에서 다루기 위한 UPM 패키지(`com.monet5379.fixed-data`) 레포다.

**불변조건**은 이 README, **구조·흐름**은 [Architecture](docs/architecture/README.md)가 정본이다.

## 설치

**Package Manager → Install package from git URL:**

```text
https://github.com/monet5379/unity-fixed-data.git?path=/project/unity-fixed-data/Packages/com.monet5379.fixed-data#main
```

릴리스 태그가 있으면 `#v0.1.0`처럼 pin한다.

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

## 이 패키지가 아닌 것

- 런타임 세이브·프로필 슬롯 레이아웃 ([unity-save-layout](https://github.com/monet5379/unity-save-layout))
- Addressables·리소스 Lookup ([unity-addressable](https://github.com/monet5379/unity-addressable))
- `.meta` 수동 편집

## 문서

| | |
| --- | --- |
| [README.md](README.md) | Install · 불변조건 |
| [Architecture](docs/architecture/README.md) | 구조·경계 |
| [unity-studio-kit](https://github.com/monet5379/unity-studio-kit) | personal 프로필 |

## License

[MIT](LICENSE)
