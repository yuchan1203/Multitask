# 작업 내역서: Phase 7.1 설정 UI 개선 기획

- 완료 시각: 2026-08-25 16:33:23 KST
- 작업자: Cursor agent (Claude Opus 4.5)
- 요청: 이번 작업을 Phase 7으로 칭하고, 기존처럼 기획서 작성을 7.1로 두고 작업을 7.2, 7.3 등으로 나눈다. Phase 7의 목표는 설정 UI 개선이다.
- 상태: 완료 (7.1 산출물 작성. 런타임 코드 변경 없음)

## 결정

기획 착수 전에 사용자에게 물어 확정한 항목이다.

1. 웹 빌드에서 `창 / 전체 화면`과 `해상도 변경`을 **모두 숨긴다.** 브라우저 전체 화면 기능에 맡긴다.
2. 설정 화면을 **카드 패널 위 4개 묶음**(소리 / 화면 / 조작 / 계정 코드)으로 재배치한다. 색은 기본 1종 + 강조 1종으로 통일하고, 토글 버튼이 현재 상태를 표시한다.
3. **웹 배포와 버전 1 마무리는 Phase 7에 넣지 않는다.** Phase 8로 분리한다.
4. 결과 화면 성공 문구 검정은 **7.2의 색 정리에 부수 항목**으로 포함한다. 실패 문구는 기존 분홍을 유지한다.

패키지 분할은 의존 관계를 따라 정했다. 웹에서 화면 제어 행을 숨기면 빈칸이 남으므로, 행 커서 배치가 들어가는 골격 재구성(7.2)을 웹 분기(7.3)보다 앞에 뒀다. 상태 라벨(7.4)도 붙일 버튼 배치가 먼저 필요하므로 7.2에 의존한다.

| 단계 | 성격 | 내용 |
|---|---|---|
| 7.1 | 기획 | 범위·성공 조건·플랫폼 규칙·패키지 경계 확정 |
| 7.2 | 개발 | 카드 + 4섹션 골격, 색 2종, 결과 성공 문구 검정 |
| 7.3 | 개발 | 웹에서 화면 제어 숨김과 해상도 미적용, SPEC 병합 |
| 7.4 | 개발 | 토글 버튼이 현재 상태를 표시 |
| 7.5 | 검증·승인 | EditMode 회귀, MCP Play Mode 캡처, 사용자 승인 |

게이트는 Gate P7-A(기획 인정), P7-B(7.2~7.3), P7-C(7.4~7.5) 셋이다.

## 조사에서 확인한 사실

기획 근거로 확인한 현재 코드 상태다.

- `Assets/Multitask/Runtime/UI/M3UiFactory.cs` 256~293행: 설정 화면 컨트롤 10개가 정규화 앵커로 하나씩 배치돼 있고 묶음이 없다. 강조색이 `ButtonSecondary`, `Magenta`, `Orange`, `Cyan`, `Lime` 5가지다.
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs` 116~134행: 상태가 `SettingsSummary` 3줄 텍스트에만 있고 버튼 라벨은 동작 이름 고정이다.
- `Assets/Multitask/Runtime/Core/GameSettingsService.cs` 112~121행: `Apply()`가 `Screen.SetResolution`을 무조건 호출한다. 이 경로는 버튼 클릭뿐 아니라 `Awake()` 시작 시점과 계정 코드 로드(`ApplyFrom`)에서도 실행된다. 따라서 **버튼만 숨기는 것으로는 부족**하고 `Apply()` 자체를 막아야 한다는 점을 기획서 §2에 남겼다.
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs` 226행: 결과 화면은 `menuBackdrop: true`(밝은 지그재그)라 검정 문구의 대비가 확보된다.
- `Docs/Phase3/GATE_D_REVALIDATION_RESULT.md`: Gate D를 막았던 웹 한글 폰트 문제는 해결됐다. Phase 8 배포의 선행 장애물이 아니다.

## 변경 내용

신규 파일

- `Docs/Phase7/PHASE7_DETAILED_PLAN.md` — 상세 기획서. 사용자 확정 결정, 기준선, 목표/비목표, 성공 정의 체크리스트, 제품 규칙 초안(화면 구조·색 규칙·상태 라벨·플랫폼별 화면 제어·결과 문구 색), 패키지 분할, 검증 행렬, 승인 체크리스트, 실행 순서, 위험과 완화, 게이트, Phase 8 인계 메모, 권한 경계
- `Docs/Phase7/README.md` — Phase 7 문서 안내와 단계 번호 표

수정 파일

- `Docs/README.md` — 진행 중 항목을 `Phase6/`에서 `Phase7/`로 교체하고, `Phase6/`을 역사 스냅샷 절로 옮김
- `AGENTS.md` — 기준 문서 우선순위 3번을 `Docs/Phase6/PHASE6_DETAILED_PLAN.md`에서 `Docs/Phase7/PHASE7_DETAILED_PLAN.md`로 교체. 7번 역사 스냅샷 목록에 `Docs/Phase6/` 추가

런타임 코드와 씬, 에셋은 변경하지 않았다.

## 검증

- 문서 작업이므로 컴파일·테스트를 실행하지 않았다. 7.1은 런타임 코드 변경이 없는 슬라이스다.
- 기획서에 인용한 코드 위치는 해당 파일을 직접 읽어 행 번호와 내용을 확인했다.
- Phase 6 문서(`Docs/Phase6/README.md`, `PHASE6_DETAILED_PLAN.md`, `PHASE6_6_2_RESULT.md`)의 절 구성과 표 형식을 확인하고 같은 형식을 따랐다.

## 남은 위험과 다음 작업

위험

- `M3UiFactory`가 internal이라 EditMode에서 UI 생성을 단언할 수 없다. 이전에 CS0122로 막힌 이력이 있어 `InternalsVisibleTo`는 추가하지 않기로 했고, 7.5는 Play Mode 캡처를 주 증거로 삼는다.
- 7.3의 웹 분기는 런타임 플랫폼 검사라 에디터에서 검증되지 않는다. 실제 WebGL 빌드 확인이 필요하며 그 확인은 Phase 8 빌드와 겹칠 수 있다. 기획서 §6 검증 행렬에 "불가"로 표기했다.
- `CaptureAndApplyVisualSettings`는 Graphic별 최초 색을 캐시하는데 `ResultTitle` 색은 런타임에 바뀐다. Phase 6부터 있던 구조이며 이번 변경으로 새로 나빠지지 않는다. 관찰만 하고 수정은 별도 범위로 남겼다.

다음 작업

- Gate P7-A: 사용자가 이 기획을 7.2 진입 기준으로 인정하면 7.2에 착수한다.
- 7.2 착수 시 `M3UiFactory`에 `CreateCard`와 행 커서 헬퍼를 추가하고 `SettingsScreen` 생성 블록을 재작성한다.

## Git

커밋하지 않았다. 사용자 요청이 없었다.

작업 트리에는 이번 작업 이전부터 미커밋 상태인 파일이 다수 있다(효과음 3종, 미니게임 테마 팔레트, 지그재그 배경, 관련 스크립트와 Worklog, Evidence). 이번 작업으로 추가·수정된 것은 아래 4개다.

```text
?? Docs/Phase7/PHASE7_DETAILED_PLAN.md
?? Docs/Phase7/README.md
 M Docs/README.md
 M AGENTS.md
```
