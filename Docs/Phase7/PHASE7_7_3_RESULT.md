# Phase 7.3 결과: 웹 플랫폼 분기

- 완료일: 2026-08-25 KST
- 선행: 7.2 설정 화면 골격 재구성
- 다음: 7.4 상태 표시와 라벨 단일화

## 범위

- 웹 빌드에서 `창 / 전체 화면`과 `해상도 변경`을 노출하지 않는다.
- 웹에서 게임이 `Screen.SetResolution`을 호출하지 않는다.
- 감춘 행이 빈칸으로 남지 않는다.
- 데스크톱 동작과 계정 코드 스키마는 그대로 둔다.

## 플랫폼 규칙의 단일 소스

플랫폼 판정을 두 곳에 두면 어긋날 수 있으므로 `GameSettingsService`에 정적 속성을 하나 두고 서비스와 UI 팩토리가 같은 값을 읽는다.

```csharp
public static bool ScreenControlsSupported => Application.platform != RuntimePlatform.WebGLPlayer;
```

## 버튼만 감추면 부족한 이유

`Apply()`는 버튼 클릭뿐 아니라 **`Awake()` 시작 시점**과 **계정 코드 로드(`ApplyFrom`)** 에서도 실행된다. 버튼을 감춰도 이 두 경로가 남아 웹에서 시작하자마자 저장된 해상도가 캔버스에 적용된다. 그래서 `Apply()` 자체를 막았다.

```csharp
AudioListener.volume = EffectsEnabled ? EffectsVolume : 0f;
if (Application.isBatchMode || !ScreenControlsSupported)
{
    return;
}
```

볼륨 적용은 모든 플랫폼에서 그대로 실행된다.

## 행 접힘

버튼은 만들되 `SetActive(false)`로 감춘다. 뷰 참조와 이벤트 연결이 끊기지 않는다. 감출 때는 `RowStack`에서 행을 아예 가져오지 않으므로 세로 자리를 소비하지 않는다.

고대비 행 뒤 간격도 함께 바뀐다. 화면 제어가 보이면 같은 묶음 안 간격(`0.010`), 감추면 고대비가 `화면` 묶음의 마지막 행이 되므로 묶음 간격(`0.020`)을 쓴다.

```csharp
UiRow contrastRow = rows.Take(SettingsRowHeight, screenControls ? SettingsRowGap : SettingsSectionGap);
UiRow displayRow = screenControls ? rows.Take(SettingsRowHeight, SettingsSectionGap) : contrastRow;
```

순 감소는 `0.062`다. 측정값이 정확히 일치한다.

| 좌표 | 데스크톱 | 웹 |
|---|---:|---:|
| 카드 바닥 | 0.12 | 0.18 |
| 동작 키 행 상단 | 0.467 | 0.529 |
| 피드백 바닥 | 0.144 | 0.206 |
| 고대비 행 바닥 | 0.589 | 0.589 |

## 산출물

- `Assets/Multitask/Runtime/Core/GameSettingsService.cs`
  - `ScreenControlsSupported` 정적 속성 신규
  - `Apply()`의 해상도 블록에 웹 가드
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`
  - `using Multitask.Core;` 추가
  - 화면 제어 행을 플랫폼에 따라 건너뛰고 버튼 2개를 `SetActive(screenControls)`
- `Docs/GAME_DESIGN_SPEC.md` §14 신규 (설정 화면 구성과 플랫폼별 화면 항목)
- `Docs/Evidence/Phase7_2026-08-25/phase7-3-*.png`

## 검증

- `recompile` 오류 0, `get_console_logs(types=["error"])` 0건
- 접힘 레이아웃은 팩토리 플래그를 `false`로 일시 고정해 촬영한 뒤 원래 식으로 되돌렸다. 되돌린 뒤 데스크톱 좌표가 7.2와 동일하게 복귀함을 확인했다
- 해상도 순환 3회로 시작 값 복귀 확인. 로컬 세이브 순 변화 없음
- 계정 코드 스키마 무변경. `Phase6AccountCodeEditModeTests` 10건 전부 통과
- EditMode 84건 중 78 통과, 6 실패. 5건은 7.2와 동일한 기존 실패, 1건(`Archery_...`)은 시드 미고정 플래키다. 상세는 `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md`

## 완료 조건 대조

- [x] 웹에서 화면 제어가 보이지 않고 아래 섹션이 위로 붙는다 (시뮬레이션으로 확인)
- [x] 웹에서 시작·설정 변경·계정 코드 로드 어느 경로도 해상도를 적용하지 않는다 (코드 경로 단일화로 보장)
- [x] 데스크톱 동작 불변, 계정 코드 스키마 불변
- [ ] 실제 WebGL 빌드 확인 — Phase 8 착수 조건으로 이월

## 이월

`ScreenControlsSupported`는 런타임 플랫폼 검사라 에디터에서 항상 `true`다. 실제 WebGL 플레이어에서 화면 제어 미노출과 캔버스 크기 유지를 확인하는 일은 Phase 8 빌드와 함께 처리한다. 기획서 §11 인계 메모에 이미 들어 있다.
