# Phase 4.2 기준선 감사 결과

- 수행일: 2026-08-21 KST
- 상태: **완료**
- Gate: P4-A 승인 → 4.2 실행 → Gate P4-B(매트릭스·백로그) 산출
- Unity MCP: 이번 세션 **미연결**(기존 2026-08-21 MCP 증거 재사용)
- Scratch 원본 경로: `C:\Users\USER\Desktop\임시 multitask 자료` (존재 확인, 이번 패키지에서 HTML 나란히 플레이는 미실시)

## 1. 결론 요약

| 영역 | 판정 |
|---|---|
| 26변형 자산·조합기 골격 | 코드·기존 EditMode 기준으로 건전 |
| 축 전환(피하기·쏘기·받기·칸피하기) | Factory가 `vertical` 플래그와 진행축을 함께 바꿈 — **자동 축공변 전용 테스트는 없음** → 4.3 |
| 조작 이상(실키보드·전가족 실플레이) | 시드1 MCP 4가족만 관측. 나머지 7가족·수직 변형은 **실조작 미실시** → 4.4 |
| Scratch 골자 | 문서·규칙 테스트로 임시 통과. **HTML 나란히 비교는 4.5** |
| 즉시 `수정필요`로 올린 버그 | 이번 감사에서 확정된 회귀 버그 **0건** |

4.2 목표(현황을 한 표로 만들고 백로그를 패키지에 나누기)는 달성했다. 대규모 수치 튜닝은 시작하지 않았다.

## 2. 변형·모듈 목록

| legacy | 자산 | familyId | ModuleKind | ControlScheme | 모듈 타입 |
|---:|---|---|---|---|---|
| 1 | dodge-arrow | dodge | Dodge | ArrowHorizontal | `DodgeMinigameModule` |
| 9 | dodge-ad | dodge | Dodge | WasdHorizontal | 〃 |
| 17 | dodge-arrow-vertical | dodge | Dodge | ArrowVertical | 〃 |
| 25 | dodge-ws | dodge | Dodge | WasdVertical | 〃 |
| 2 | shoot-arrow | shoot | Shoot | ArrowHorizontal | `ShootMinigameModule` |
| 10 | shoot-ad | shoot | Shoot | WasdHorizontal | 〃 |
| 18 | shoot-arrow-vertical | shoot | Shoot | ArrowVertical | 〃 |
| 26 | shoot-ws | shoot | Shoot | WasdVertical | 〃 |
| 3 | catch-arrow | catch | Catch | ArrowHorizontal | `CatchMinigameModule` |
| 11 | catch-ad | catch | Catch | WasdHorizontal | 〃 |
| 19 | catch-arrow-vertical | catch | Catch | ArrowVertical | 〃 |
| 27 | catch-ws | catch | Catch | WasdVertical | 〃 |
| 4 | lane-arrow | lane-dodge | LaneDodge | ArrowHorizontal | `LaneDodgeMinigameModule` |
| 12 | lane-ad | lane-dodge | LaneDodge | WasdHorizontal | 〃 |
| 20 | lane-arrow-vertical | lane-dodge | LaneDodge | ArrowVertical | 〃 |
| 28 | lane-ws | lane-dodge | LaneDodge | WasdVertical | 〃 |
| 8 | balance-arrow | balance | Balance | ArrowHorizontal | `BalanceMinigameModule` |
| 16 | balance-ad | balance | Balance | WasdHorizontal | 〃 |
| 33 | fly-right-shift | fly | Flight | RightShiftAction | `FlightMinigameModule` |
| 34 | archery-right-shift | archery | Archery | RightShiftAction | `ArcheryMinigameModule` |
| 35 | jump-right-shift | jump | Jump | RightShiftAction | `JumpMinigameModule` |
| 36 | click-right-shift | click | ClickGauge | RightShiftAction | `ClickGaugeMinigameModule` |
| 49 | enter-arrow | enter | EnterTarget | ArrowTwoAxis | `EnterTargetMinigameModule` |
| 57 | enter-wasd | enter | EnterTarget | WasdTwoAxis | 〃 |
| 50 | grid-arrow | xy-dodge | GridDodge | ArrowTwoAxis | `GridDodgeMinigameModule` |
| 58 | grid-wasd | xy-dodge | GridDodge | WasdTwoAxis | 〃 |

**26/26** 자산 존재. Space 계열 legacy 41~44 없음(이식판 정책과 일치).

## 3. 자동 테스트 커버리지

| 검사 | 위치 | 가족/주제 |
|---|---|---|
| 조합 무충돌 1,000시드 | EditMode | 횡단 |
| 26후보 관측 5,000시드 | EditMode | 횡단 |
| Space/`0` 금지 | EditMode + InputRouter | 횡단 |
| SVG TexturedSprite·TMP 폰트 | EditMode | Phase 3 회귀 |
| 누적 1→2→3→4·HP 비회복 | EditMode | 세션 |
| Catch 수집/놓침 | EditMode | 받기 |
| Archery 충전·충돌 | EditMode | 양궁 |
| Balance 무자동교란·경계 | EditMode | 균형 |
| Flight 세로 막대 1개 | EditMode | 날기 |
| Click 절차형 게이지 | EditMode | 클릭 |
| JumpMotionModel 프레임독립 | EditMode(모델) | 점프(모듈 E2E 없음) |
| Dodge 이동 모델 | EditMode(모델) | 피하기(모듈 E2E·축공변 없음) |

**EditMode 모듈 규칙 테스트가 없는 가족:** 쏘기, 칸피하기, 들어가기, 칸피하기XY, 점프(모듈), 피하기(모듈).

## 4. 플레이 증거(기존 MCP)

출처: `Docs/Evidence/McpReview_2026-08-21/VERIFICATION_RESULT.md`

- 시드 `1`, 매우 쉬움
- 조합: **클릭(RIGHT SHIFT) · 칸피하기XY(WASD) · 칸피하기(↑↓) · 균형(←→)**
- 4슬롯 동시·스프라이트 가시·입력 대역 무충돌·콘솔 0

이번 4.2에서 **추가 Play/MCP 캡처는 Unity MCP 미연결로 수행하지 못함.**

## 5. 축·키 바인딩 코드 감사

`MinigameModuleFactory`가 다음을 수행한다.

- 수직 스킴(`ArrowVertical`/`WasdVertical`) → `vertical=true` + 키 W/S 또는 ↑↓
- 수평 스킴 → `vertical=false` + A/D 또는 ←→
- 쏘기/받기/피하기/칸피하기: 플레이어 이동축과 탄·아이템·위험물 **진행 방향이 함께 전환**
- 균형: 수평만(변형 2개와 일치)
- RIGHT SHIFT 가족: `ActionKey` → `Key.RightShift`
- 들어가기·격자: `TwoAxisKeys`로 WASD/방향키 2축

코드상 `GAME_DESIGN_SPEC` §5(축과 진행 동시 전환)와 일치한다. 다만 **수직 변형이 실제로 슬롯에 나왔을 때의 픽셀/조작 증거**는 4.3·4.4로 넘긴다.

## 6. Scratch 골자(문서 기준 임시)

`ORIGINAL_GAME_UNDERSTANDING` §12~14 및 Phase 2 복원 기록 기준:

| 의도적 호환(수정 대상 아님) | 복원됐다고 문서화된 규칙 |
|---|---|
| `0`→RIGHT SHIFT, Space 제외 | 받기 전수집·놓침 피해 |
| TMP 키캡, 절차형 연타 게이지 | 양궁 충전·발사 |
| VERY HARD `1203` 공개 | 균형 무사인파·막대물리 |
| | 날기 단일 세로 막대 |
| | 들어가기 약 5초(`targetTimer = 5f` 코드 확인) |

HTML 나란히 비교 전이라 Scratch 열은 **임시 통과**. 확정은 4.5.

## 7. 패키지별 백로그

상세 우선순위: `PHASE4_FIX_BACKLOG.md`

| 패키지 | 백로그 요지 |
|---|---|
| **4.3** | 시드 재검증 Evidence; 축·진행 공변 자동 검사; 슬롯/손 편향 보조 리포트 |
| **4.4** | MCP 미관측 7가족 + 수직 변형 실조작; 실키보드 롤오버; 키캡=입력 |
| **4.5** | Scratch HTML 11가족 나란히 비교; 허용차이 확정 |
| **4.6** | 통합 회귀 + 사용자 승인 |

## 8. 4.2 완료 조건 체크

- [x] 매트릭스 11행에 `미확인` 없음(임시 판정 포함)
- [x] 수정 백로그가 4.3/4.4/4.5로 분류됨
- [x] 원본 자료 경로 존재 확인(플레이 비교는 4.5로 이관)
