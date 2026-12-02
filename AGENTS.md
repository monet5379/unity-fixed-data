# Fixed Data — Agent Guide

```text
profile: personal
```

공개 UPM 패키지(`com.monet5379.fixed-data`) repo다. Cursor는 **이 repo + unity-studio-kit** 멀티 루트로 연다 (`unity-fixed-data.code-workspace`).

| Kit | 경로 |
|-----|------|
| 공통 | `unity-studio-kit/docs/common/` · `unity-studio-kit/.cursor/rules/common/` |
| 글쓰기 | `unity-studio-kit/docs/common/WritingGuide.md` |
| 프로필 | `unity-studio-kit/docs/personal/` · `unity-studio-kit/.cursor/rules/personal/` |

## 프로젝트 개요

- **목적:** 게임 **고정 데이터**(밸런스·설정 등)를 다루는 Unity UPM 패키지 — API·스키마는 README에서 확정한다
- **Git 루트:** 이 저장소 최상단
- **Unity:** `project/unity-fixed-data/` (개발용 프로젝트·Test Runner·놀이터)

## 레이아웃

```text
unity-fixed-data/
├── AGENTS.md
├── README.md
└── project/unity-fixed-data/
    ├── Packages/com.monet5379.fixed-data/   ← 패키지 소스 (정본)
    └── Assets/Demo/                         ← 놀이터. 비설치
```

패키지 구현은 **`Packages/com.monet5379.fixed-data/`** 만이 정본이다. studio-kit [`PackageLayout.md`](https://github.com/monet5379/unity-studio-kit/blob/main/docs/personal/PackageLayout.md)의 `Assets/<PackageName>` 복사 설치와 달리, **이 repo는 UPM Git path 설치**를 전제로 한다.

## 에이전트가 지킬 것

- Kit **common** + **personal**. Plan·Optimization은 요청 시만.
- **문서는 README와 AGENTS.md만** 둔다 (패키지 README · CHANGELOG 포함). Architecture·Overview 문서는 만들지 않는다 (Kit personal 대비 override). 용어집·ADR은 사용자가 요청할 때만.
- 외부 사이트 링크와 회사·타이틀 이름을 문서에 쓰지 않는다.
- 공개 API · 스키마 · 불변조건이 바뀌면 README «불변조건» · «동작»을 먼저 고친다. asmdef · 폴더를 추가하면 README «동작» 표도 고친다.
- `.meta` 생성·수정·삭제 금지. `ThirdParty/` · `Plugins/` 직접 수정 금지.
- `Assets/Demo`는 출시·설치 필수 경로로 취급하지 않는다.
- C# 변경 후 관련 **asmdef 컴파일** 확인 (Unity batch는 Shell에서 실행하지 않음).
- 커밋은 사용자 **명시 요청** 시에만. Kit CommitMessages — `type(scope): 한글 제목` + **본문(why) 필수**

## 이 repo override (선택)

| 항목 | 값 |
|------|-----|
| Unity CLI 진입점 | — (추가 시 `scripts/` + README에 기록) |
| Unity CLI 정본 문서 | — |

## 이 repo만의 메모

- 네임스페이스: `FixedData`
- 의존: Unity 기본 모듈 + `com.unity.nuget.newtonsoft-json` (`package.json` · README와 맞출 것)
- 불변조건·Out of scope: [README.md](README.md)

### 커밋 (이 repo)

| 항목 | 값 |
|------|-----|
| 언어 | 한글 |
| scope (정본) | `package`, `demo`, `docs`, `project` |
