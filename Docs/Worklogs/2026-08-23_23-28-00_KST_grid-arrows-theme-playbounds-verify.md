# 작업 내역서: XY 화살표 180° · 테마색 실제 적용 · 플레이 범위 재확대

- 완료 시각: 2026-08-23 23:28:00 KST
- 작업자: agent
- 요청: (1) 칸 피하기 XY 화살표 180° 회전 (2) 미니게임 배경색이 안 보이는 문제 (3) 플레이 범위 확대가 일부만 된 문제. 코드 선조사 후 수정, MCP 스크린샷 검증, 작업 내역 저장.
- 상태: 완료

## 결정

- XY 화살표 SVG는 기본이 위쪽. 이전 값은 이동과 반대(180° 어긋남). 이동 방향으로 맞춤: 위 0°, 아래 180°, 오른쪽 270°, 왼쪽 90°.
- 테마가 슬롯 패널에만 들어가 PlayArea(슬롯의 96%)에는 Image가 없어 거의 안 보였음. PlayArea에 채움 Image를 넣고 테마를 같이 칠함. 색은 하늘/분홍/파랑/주황이 구분되게 채도를 올림.
- 연타 게이지 300px 고정은 슬롯(~846px) 대비 짧음 → 좌우 앵커 5%~95% 스트레치.
- 피하기/받기 깊이 inset 0.28, 스폰 여백 4. 쏘기 벽 inset/이동 0.28. 양궁 활 28px, 과녁 X는 슬롯 폭 비율로 분산. 진입/날기/점프도 가장자리 inset 축소.

## 변경 내용

- `GridDodgeMinigameModule.cs`: 화살표 Z 180° 정정, `Context.Input` null 가드.
- `MinigameThemeColors.cs`: 연타 `#187898`, 피하기 `#1A4A88`, 양궁 `#8A3010`, XY/칸피하기 `#6A2450`.
- `M3UiFactory.cs`: PlayArea에 테마 Image 추가.
- `M3GameController.cs`: PlayArea Image에도 테마 적용. `using UnityEngine.UI`.
- `MinigameModuleFactory.cs`: 연타 가로 게이지 스트레치 앵커.
- `ShootMinigameModule.cs`, `DodgeMinigameModule.cs`, `CatchMinigameModule.cs`, `ArcheryMinigameModule.cs`, `EnterTargetMinigameModule.cs`, `FlightMinigameModule.cs`, `JumpMinigameModule.cs`: 가장자리 활용 수치.
- `DodgeWsOrientVerifier.cs`: `GridDodgeMinigameVerifier` 추가.

## 검증

- Unity MCP `recompile`: `failed: false`.
- EditMode `ClickGauge_UsesMaskedHorizontalBarWithoutFrameSprites`: Passed.
- Play Mode `source=screen` 캡처:
  - `Docs/Evidence/ThemePlayBounds_2026-08-23/grid-dodge-arrows-180.png`
  - `Docs/Evidence/ThemePlayBounds_2026-08-23/themes-click-dodge-archery-grid.png`
  - `Docs/Evidence/ThemePlayBounds_2026-08-23/themes-brighter-click-dodge-archery-grid.png`
- 세션 eval: ClickGauge/Dodge/Archery/GridDodge 슬롯·PlayArea HEX가 테마와 일치. 화살표가 이동 방향(안쪽)을 가리킴. 연타 게이지 가로 확장, 피하기·양궁 요소가 가장자리 쪽.

## 남은 위험과 다음 작업

- 검증 중 세션 모듈 재빌드를 두 번째 호출했을 때 View가 비면서 Update NRE가 났음. 정상 부팅 세션 경로가 아니라 eval 재빌드 부작용. 깨끗한 Play Mode 재진입 후 재현되지 않음.
- XY 격자 스프라이트(280×280)는 슬롯보다 작아 테마색이 격자 주변에 보임. 격자 자체를 슬롯 만으로 키우는 것은 이번 요청 범위 밖.
- 양궁·연타 색은 가독성을 위해 어두운 틴트로 유지. 더 밝게 원하면 HEX만 조정하면 됨.

## Git

- 커밋 없음 (사용자 요청 전).
