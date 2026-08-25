# Phase 8 검증: 2026-08-25

## 8.2 파스텔 테마 색

- EditMode: 88 통과 / 0 실패
- 콘솔 오류: 0
- 캡처: `phase8-2-theme-jump-balance.png` (`source=screen`, Play Mode)

### 측정 HSV

| 가족 | HEX | hue | sat | 빨강 대역 |
|---|---|---:|---:|---|
| Dodge | #DDEAFF | 216.8 | 0.132 | 아니오 |
| ClickGauge | #DDF6FF | 196.6 | 0.132 | 아니오 |
| LaneDodge | #FFD7F0 | 322.5 | 0.156 | 아니오 |
| GridDodge | #F6E1FF | 282.0 | 0.118 | 아니오 |
| Flight | #C6BCFF | 248.8 | 0.264 | 아니오 |
| Jump | #EBF2C7 | 69.8 | 0.178 | 아니오 |
| Shoot | #FFF8DA | 48.9 | 0.146 | 아니오 |
| Catch | #D6C5B0 | 34.0 | 0.179 | 아니오 |
| Archery | #DFFFEE | 148.7 | 0.127 | 아니오 |
| Balance | #C4F5EB | 167.8 | 0.200 | 아니오 |
| EnterTarget | #E9FFDB | 96.0 | 0.142 | 아니오 |

최소 hue 간격: Shoot–Catch 14.9°.

캡처 네 칸은 Jump idle, Balance idle, Jump 위 피격 오버레이(알파 0.36), 피격 원색이다. idle 두 칸은 빨강과 겹치지 않는다.
