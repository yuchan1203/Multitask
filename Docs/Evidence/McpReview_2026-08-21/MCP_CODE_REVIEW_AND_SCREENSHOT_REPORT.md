# MCP 연결 기념 코드 리뷰 · 스크린샷 분석 보고

- 작성 시각: 2026-08-21 15:42 KST
- 대상 프로젝트: `2d_multitask_scratch` (Unity `6000.3.15f1`)
- 도구: Cursor 프로젝트 로컬 Unity MCP (`unity mcp` + `com.unity.pipeline` 0.5.0-exp.1)
- 관련 증거: `Docs/Evidence/McpReview_2026-08-21/`

## 1. MCP 연결 상태

| 항목 | 결과 |
|---|---|
| Cursor `.cursor/mcp.json` | 프로젝트 로컬 `unity mcp --project-path <중첩 Unity 프로젝트>` |
| Pipeline 패키지 | `com.unity.pipeline` 0.5.0-exp.1 |
| Pipeline 서버 | `127.0.0.1:7800`, `ready` |
| MCP 도구 | 약 140개 명령 노출 |
| Play Mode 콘솔 오류 | 0건 (메뉴 구간) |

## 2. 스크린샷 분석

원본은 `Assets/Temp/pipeline-screenshots/`에 유지하고, 동일 PNG를 `Docs/Evidence/McpReview_2026-08-21/Screenshots/`에 복사해 보관했다.

### 2.1 Edit Mode (`scene-edit.png`, `game-edit.png`)

- 화면이 거의 단색으로 비어 있다.
- 원인: `Main.unity` 루트가 `Main Camera` + `MultitaskCore`뿐이고, 실제 UI는 `M3UiFactory`가 Play Mode에서 생성한다.
- 판정: 구조상 정상이며 버그로 보지 않는다. Edit Mode 레이아웃 QA에는 불리하다.

### 2.2 인트로 (`intro-play.png`)

- 다크 네이비 배경, `MULTI` / `TASK` 시안 타이틀.
- 하단 마젠타 CTA: `W/A/S/D | 방향키 | RIGHT SHIFT로 시작`.
- Space 안내가 없어 `GAME_DESIGN_SPEC` 입력 불변조건과 일치한다.

### 2.3 메인 메뉴 (`main-menu.png`)

- `게임 시작` / `게임 도감` / `설정` 수직 스택.
- 하단 힌트: 난이도 선택 후 게임별 조작키 사용.
- 대비·계층이 분명하고 CTA가 명확하다.

### 2.4 난이도 선택 (`difficulty.png`)

- 6칸(매우 쉬움→FINAL 잠김), 색 구분 양호.
- FINAL은 `잠김` 표시.
- 하단에 현재 조합 예시 키맵(`클릭 | RIGHT SHIFT`, `칸피하기XY | W A S D` 등) 표시.

## 3. 코드 리뷰 요약

### 잘된 점

1. **흐름 계층이 분명하다.** `AppFlowController` 전이 그래프 → `RunSession` → `MinigameModuleRegistry` → 모듈.
2. **입력 정책이 코드에 고정돼 있다.** `InputRouter`가 WASD·방향키·Right Shift만 허용. 런타임에서 `Key.Space` / `Digit0` 참조 0건.
3. **조합기가 핵심 규칙을 강제한다.** 가족 중복·입력 대역 겹침을 막고 시드 기반 backtrack으로 4슬롯을 채운다.
4. **Phase 3 Seed HUD 이슈가 정리됐다.** 기본 시드 `1`, FINAL 코드 `1203`과 분리. 플레이 HUD에 `SEED` 노출 경로 없음.

### 개선·주의 포인트

1. **`M3GameController` 비대(~1100줄).** UI·플로우·HUD·모듈 구성을 분리하면 Phase 수정 비용이 줄어든다.
2. **레거시 authoring API 잔존.** `ConfigureForAuthoring` / `ConfigureMovementWaveForAuthoring` 등 M3/M4 흔적.
3. **씬이 비어 보이는 구조.** Prefab/Scene에 최소 스크린 골격을 두면 Edit Mode QA가 쉬워진다.
4. **1차 캡처는 메뉴까지.** 4슬롯 동시 플레이·스프라이트 크기·실제 키보드 대역은 다음 검증에서 다룬다.

## 4. 다음 검증 계획 (본 작업에서 실행)

목표: 매우 쉬움 난이도로 세션에 들어가 **단계 안내 → 1슬롯 플레이 → 누적 4슬롯** 화면을 캡처·분석한다.

| 단계 | 내용 | 성공 기준 |
|---|---|---|
| V1 | Play Mode 진입, 인트로→난이도→매우 쉬움 | `StageIntroduction`, 콘솔 오류 0 |
| V2 | 1번째 게임 안내 캡처 | 조작키·게임명 표시 |
| V3 | `StartCurrentStage` 후 1슬롯 플레이 캡처 | 슬롯·HUD·스프라이트 가시성 |
| V4 | 타이머 진행으로 2·3·4슬롯까지 누적 캡처 | 4패널 동시 표시 |
| V5 | 콘솔·스프라이트/입력 관찰 기록 | 오류·점처럼 보이는 스프라이트·입력 충돌 여부 |

증거 경로: `Docs/Evidence/McpReview_2026-08-21/Verification/`

## 5. 다음 검증 실행 결과 (요약)

상세: `VERIFICATION_RESULT.md`

| 단계 | 결과 |
|---|---|
| V1 매우 쉬움 세션 진입 | 통과 |
| V2 스테이지1 안내 캡처 | 통과 (`Verification/01-stage1-intro.png`) |
| V3 스테이지 진행 중 캡처 | 통과 (`02-stage2-intro-after-stage1.png`) |
| V4 4슬롯 동시 플레이 | 통과 (`03-four-slots-running.png`) |
| V5 콘솔·스프라이트·입력 | 콘솔 0건. 4패널 스프라이트 정상 크기. 이번 조합 입력 대역 무충돌 |

추가 성공 화면: `04-success-very-easy.png` (남은 HP 80).

이번 자동 검증에서 Phase 3의 “스프라이트 점 축소” 재발은 보이지 않았다. 남은 제품 수동 항목은 실제 키보드 조작감, Scratch 대비, 10분 장기 실행이다.

## 6. 결론

MCP 연결은 성공했고, 메뉴 UX·입력 불변조건·세션/조합 아키텍처는 탄탄하다. 4슬롯 실플레이 캡처까지 자동 검증을 완료했다.
