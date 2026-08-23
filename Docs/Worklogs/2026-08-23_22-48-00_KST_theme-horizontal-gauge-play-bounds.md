# 작업 내역서: 테마 색·연타 가로 게이지·플레이 범위 확대

- 완료 시각: 2026-08-23 22:48:00 KST
- 작업자: agent
- 요청: 연타 하늘색, XY/칸 피하기 분홍, 피하기 파랑, 양궁 주황 테마 확정. 피하기·양궁·연타·받기·쏘기 미니게임 플레이어/요소가 슬롯 구석까지 쓰이도록 수치 조정. 연타 게이지를 세로→가로 긴 바 형식으로 변경.
- 상태: 완료

## 결정

- 테마는 기존과 동일하게 어두운 틴트 HEX로 적용 (`MinigameThemeColors`).
- 연타 게이지는 `MaskedFillBar.CreateHorizontalGauge` 신규 API로 좌→우 마스크 성장.
- 쏘기: 우주선/이동 한계를 벽 쪽(0.38) + 이동 반경 확대(0.42)로 조정. 운석 스폰 여백 45→28.
- 피하기·받기: 스폰 여백 35/40→12, 깊이 축 inset 0.55→0.42.
- 양궁: 활/과녁 inset 축소 및 X 스폰 오프셋 확대.

## 변경 내용

- `MinigameThemeColors.cs`: ClickGauge 하늘색, Dodge 파랑, LaneDodge/GridDodge 분홍, Archery 주황.
- `MaskedFillBar.cs`: `CreateHorizontalGauge`, `horizontalGauge` sizeDelta 모드.
- `MinigameModuleFactory.cs`: 연타 UI — 버튼 중앙, 하단 300×40 가로 게이지.
- `ShootMinigameModule.cs`, `DodgeMinigameModule.cs`, `CatchMinigameModule.cs`, `ArcheryMinigameModule.cs`: 플레이 범위·스폰 inset 조정.
- `CoreEditModeTests.cs`: `ClickGauge_UsesMaskedHorizontalBarWithoutFrameSprites`로 갱신.

## 검증

- Unity MCP `recompile`: `failed: false`, errors 없음.
- EditMode `ClickGauge_UsesMaskedHorizontalBarWithoutFrameSprites`: 1/1 Passed.
- Play Mode 스크린샷 검증: 생략(레이아웃·수치 변경, 사용자 플레이 확인 권장).

## 남은 위험과 다음 작업

- 슬롯 실제 픽셀 크기에 따라 연타 가로 게이지(300px)가 작은 해상도에서 잘릴 수 있음 — 필요 시 anchor 기반으로 전환.
- 양궁 과녁 X 오프셋 확대 시 활과 겹칠 가능성은 낮으나 Play Mode에서 6위치 스폰 확인 권장.

## Git

- 커밋 없음 (사용자 요청 전).
