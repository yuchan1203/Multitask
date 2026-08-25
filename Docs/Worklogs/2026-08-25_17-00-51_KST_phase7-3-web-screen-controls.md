# 작업 내역서: Phase 7.3 웹 플랫폼 분기

- 완료 시각: 2026-08-25 17:00:51 KST
- 작업자: Cursor agent (Claude Opus 4.5)
- 요청: "7.3 승인합니다." 웹 빌드에서 화면 제어를 감추고 해상도를 적용하지 않게 한다
- 상태: 완료 (실제 WebGL 빌드 확인은 Phase 8 이월)

## 결정

- 플랫폼 판정을 `GameSettingsService.ScreenControlsSupported` 정적 속성 하나로 두고 서비스와 UI 팩토리가 같은 값을 읽게 했다. 두 곳에서 각자 `Application.platform`을 검사하면 어긋날 수 있다.
- 버튼을 감추는 것만으로는 부족하다. `Apply()`는 버튼 클릭 외에 `Awake()` 시작 시점과 계정 코드 로드(`ApplyFrom`)에서도 실행되므로 `Apply()` 자체를 막았다. 볼륨 적용은 모든 플랫폼에서 유지한다.
- 감춘 버튼은 만들되 `SetActive(false)`로 둔다. 뷰 참조와 이벤트 연결이 끊기지 않는다.
- 고대비 행 뒤 간격을 조건부로 바꿨다. 화면 제어가 보이면 묶음 내 간격, 감추면 고대비가 `화면` 묶음의 마지막 행이 되므로 묶음 간격을 쓴다.
- 저장 키와 계정 코드 필드는 건드리지 않는다. 웹에서는 값을 보존하고 적용만 생략한다.

## 변경 내용

- `Assets/Multitask/Runtime/Core/GameSettingsService.cs`
  - `ScreenControlsSupported` 정적 속성 신규
  - `Apply()`의 해상도 블록을 `Application.isBatchMode || !ScreenControlsSupported` 조기 반환으로 가드
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`
  - `using Multitask.Core;` 추가
  - 화면 제어 행을 플랫폼에 따라 `RowStack`에서 건너뛰고, 버튼 2개를 `SetActive(screenControls)`
- `Docs/GAME_DESIGN_SPEC.md`
  - §14 `설정 화면` 신규. 네 묶음 구성과 플랫폼별 화면 항목 표, 계정 코드 필드 보존 규칙
- `Docs/Phase7/PHASE7_7_3_RESULT.md` 신규
- `Docs/Phase7/README.md`, `PHASE7_DETAILED_PLAN.md` 상태 갱신
- `Docs/Evidence/Phase7_2026-08-25/` 스크린샷 2장 추가, `VERIFICATION.md` 갱신

## 검증

- `recompile` 오류 0
- `get_console_logs(types=["error"])` 0건
- 접힘 레이아웃 확인: 에디터는 `WindowsEditor`라 웹 분기가 자동으로 실행되지 않는다. `M3UiFactory`의 플래그를 `false`로 일시 고정해 촬영한 뒤 원래 식으로 되돌렸다. 되돌린 뒤 데스크톱 좌표가 7.2와 동일하게 복귀함을 `eval`로 확인했고, 소스에 임시 표식이 남지 않은 것도 검색으로 확인했다
- 접힘 산술과 측정값이 일치한다. 순 감소 `0.062`

  | 좌표 | 데스크톱 | 웹 시뮬레이션 |
  |---|---:|---:|
  | 카드 바닥 | 0.12 | 0.18 |
  | 동작 키 행 상단 | 0.467 | 0.529 |
  | 피드백 바닥 | 0.144 | 0.206 |
  | 고대비 행 바닥 | 0.589 | 0.589 |

- 데스크톱 회귀: 해상도 순환 3회로 `1920x1080 → 2560x1440 → 1280x720 → 1920x1080`. 시작 값으로 복귀시켜 로컬 세이브 순 변화 없음
- 계정 코드 스키마 무변경. `Phase6AccountCodeEditModeTests` 10건 전부 통과
- EditMode 84건 중 78 통과, 6 실패

### EditMode 실패 6건 분류

7.2에서 기록한 5건은 그대로다. 모두 이번 변경과 무관하다.

`Archery_ChargesReleasesAndResolvesArrowTargetCollision`이 새로 나타났는데 **플래키**다. `ArcheryMinigameModule.SpawnTarget()`이 `Random.Range(0, 3)`으로 세 열 중 하나를 고르는데, 테스트가 `UnityEngine.Random` 시드를 고정하지 않고 `TargetPosition.x < 0`을 단언한다. 코드를 바꾸지 않은 채 같은 테스트를 연속 실행해 실패 → 실패 → 통과를 관측했다.

### 수행하지 않은 검증

- 실제 WebGL 빌드에서의 확인. 빌드는 Phase 8 범위다.

## 남은 위험과 다음 작업

위험

- **웹 분기는 실제 빌드로만 최종 확인된다.** 에디터에서는 `ScreenControlsSupported`가 항상 `true`다. 확인할 항목은 두 가지다. 화면 제어 2개가 보이지 않는가, 시작·설정 변경·계정 코드 로드 어느 경로에서도 캔버스 크기가 바뀌지 않는가. 기획서 §11 Phase 8 인계 메모에 들어 있다.
- **EditMode 플래키 1건과 고정 실패 5건**이 남아 있다. 전부 Phase 7 범위 밖이며 별도 정리가 필요하다. 특히 시드 미고정 플래키는 앞으로도 무작위로 붉게 나올 수 있다.
- 7.2에서 기록한 토글 상태 미표시가 아직 유효하다. 7.4에서 복구된다.

다음 작업

- 7.4: `RefreshSettingsUi`가 토글 버튼 라벨에 현재 상태를 반영. 감춘 화면 제어 버튼의 라벨 갱신도 무해하게 동작하는지 함께 확인

## Git

커밋하지 않았다. 사용자 요청이 없었다.

```text
 M Assets/Multitask/Runtime/Core/GameSettingsService.cs
 M Assets/Multitask/Runtime/UI/M3UiFactory.cs
 M Docs/GAME_DESIGN_SPEC.md
 M Docs/Phase7/README.md
 M Docs/Phase7/PHASE7_DETAILED_PLAN.md
?? Docs/Phase7/PHASE7_7_3_RESULT.md
?? Docs/Evidence/Phase7_2026-08-25/phase7-3-settings-desktop.png
?? Docs/Evidence/Phase7_2026-08-25/phase7-3-settings-web-simulated.png
?? Assets/Temp/pipeline-screenshots/phase7-3-*.png
```

작업 트리에는 이번 작업 이전부터 미커밋 상태인 파일이 다수 있다.
