# 검증: XY 화살표 180° · 테마색 · 플레이 범위

- 일시: 2026-08-23 23:25 KST
- Unity: 6000.3.15f1
- 캡처: `source=screen` (Play Mode)

## 스크린샷

| 파일 | 내용 |
|------|------|
| `grid-dodge-arrows-180.png` | XY 칸피하기 오버레이. 화살표가 이동 방향(그리드 안쪽)을 가리킴. |
| `themes-click-dodge-archery-grid.png` | 세션 2x2: 연타(하늘/틸) · 피하기(파랑) · 양궁(주황) · XY(분홍). |
| `themes-brighter-click-dodge-archery-grid.png` | 채도를 올린 동일 조합. |

## 확인

- 연타 게이지가 가로로 슬롯 폭 대부분을 차지함.
- 피하기 플레이어가 슬롯 오른쪽/위 가장자리 쪽에 위치.
- 양궁 활이 오른쪽 가장자리, 과녁이 상단 근처.
- XY 화살표가 플레이어 쪽으로 향함(이전 180° 반대 방향 해소).
- PlayArea Image에 테마색이 슬롯과 동일하게 적용됨 (`#187898` 연타, `#1A4A88` 피하기, `#8A3010` 양궁, `#6A2450` XY).

## EditMode

- `ClickGauge_UsesMaskedHorizontalBarWithoutFrameSprites`: Passed
