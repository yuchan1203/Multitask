# 작업 내역서: Phase 7.4 설정 화면 상태 라벨 단일화

- 완료 시각: 2026-08-25 17:10:08 KST
- 작업자: Cursor Claude Opus 4.5
- 요청: "커밋하고 7.4 진행하세요."
- 상태: 완료 (7.5 사용자 승인 대기)

## 요청 처리

1. 7.2~7.3 작업을 커밋했다.
2. Phase 7.4 상태 표시와 라벨 단일화를 구현하고 검증했다.

## 결정

- 라벨 포맷을 `SettingsLabelPresentation` 순수 정적 클래스 하나에 모았다. 문자열이 필요한 곳이 화면 생성(`M3UiFactory`)과 갱신(`GameUiPresenter`) 둘이라, 각자 쓰면 어긋난다.
- `M3UiFactory`가 `internal`이라 EditMode에서 UI 생성을 단언할 수 없다. 포맷만 `public` 순수 함수로 빼서 그 부분은 자동 검증하고, 버튼에 실제로 붙는지는 Play Mode 캡처로 확인했다.
- `RefreshSettingsUi`의 `SettingsSummary == null` 조기 반환 가드를 필드별 가드로 바꿨다. 요약 텍스트 하나가 없다고 버튼 라벨 갱신까지 멈추면 안 된다.
- 볼륨 텍스트도 `RuntimeFontProvider.FormatForDisplay`를 거치게 통일했다. 다른 라벨과 처리가 달랐다.
- 전체 화면 토글은 에디터 게임 뷰를 건드리므로 촬영 대신 토글 왕복으로 라벨만 확인했다.
- 커밋 전 `Docs/Phase4/Evidence/4_3/slot-bias-report.md`를 되돌렸다. EditMode 테스트가 실행될 때마다 생성 시각 한 줄을 덮어쓴다. Phase 4 증거는 역사 스냅샷이라 커밋하지 않는다.

## 변경 파일

### 런타임

- `Assets/Multitask/Runtime/UI/SettingsLabelPresentation.cs` (신규) — `Volume` / `Effects` / `Contrast` / `Fullscreen` / `Resolution` 포맷 함수
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs` — `RefreshSettingsUi`가 버튼 4개 라벨과 볼륨 텍스트를 갱신
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs` — 생성 시점 초기 라벨도 같은 함수를 참조

### 테스트

- `Assets/Multitask/Tests/EditMode/Phase7SettingsLabelEditModeTests.cs` (신규) — 상태 문자열, 볼륨 반올림·클램프, 해상도 폴백, 폰트 치환 후 보존 4건

### 문서

- `Docs/GAME_DESIGN_SPEC.md` §14 `상태 라벨` 절 추가, 항목 이름을 토글로 정정
- `Docs/Phase7/PHASE7_7_4_RESULT.md` (신규)
- `Docs/Phase7/README.md`, `Docs/Phase7/PHASE7_DETAILED_PLAN.md` — 7.4 완료 반영
- `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md` — 7.4 절과 테스트 결과 추가
- `Docs/Evidence/Phase7_2026-08-25/phase7-4-settings-labels.png`, `phase7-4-settings-toggled.png` (신규)

## 검증

- `recompile` 오류 0
- `get_console_logs(types=["error"])` 0건
- EditMode 88건 중 83 통과, 5 실패
  - 신규 `Phase7SettingsLabelEditModeTests` 4건 전부 통과
  - 실패 5건은 착수 이전부터 있던 항목이다: `Catch_InputGainMovesBasketFasterThanDefault`, `GameplayKeys_WasdTwoAxisIncludesAllFourKeys`, `MinigameThemeColors_SpreadHuesAwayFromDamageRed`, `RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy`, `VariantCatalog_HasExactlyThirtyUniqueLegacyIds`
  - 7.3에서 실패했던 `Archery_ChargesReleasesAndResolvesArrowTargetCollision`은 이번에 통과했다. 시드 미고정 플래키라는 기존 판정이 재확인됐다
- Play Mode `capture_game_view source=screen` 2장. 토글 전후로 다섯 라벨이 모두 새 값으로 바뀌는 것을 확인했다
- 촬영에 쓴 설정 값(볼륨, 효과음, 고대비, 전체 화면, 해상도)을 모두 원래대로 되돌렸다. 로컬 세이브 순 변화 없음

## 남은 위험과 다음 작업

- 고대비를 켜면 버튼 채움이 밝아져 버튼 글자와의 대비가 낮아진다. `CaptureAndApplyVisualSettings`의 기존 동작이며 7.4가 만든 문제는 아니다. 고대비 색 규칙은 Phase 7 범위 밖이다
- EditMode 실패 5건 중 두 건(`GameplayKeys_...`, `VariantCatalog_...`)은 테스트가 로컬 `PlayerPrefs` 계정 상태에 의존해서 난다. 테스트 격리 문제다
- 실제 WebGL 빌드에서 화면 제어 미노출 확인은 Phase 8 이월 상태 그대로다
- 다음은 7.5 통합 검증과 사용자 승인이다

## Git

- 브랜치: `main`
- 이번 대화에서 만든 커밋: `e147100` "feat: 설정 화면을 카드 한 장으로 묶고 웹에서 화면 항목을 감춘다" (7.2 + 7.3)
- 7.4 변경은 아직 커밋하지 않았다. 이 작업 내역서를 포함해 사용자 요청 시 커밋한다
