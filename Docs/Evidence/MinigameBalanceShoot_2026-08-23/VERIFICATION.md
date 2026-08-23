# 균형·받기·양궁·쏘기 튜닝 검증 (2026-08-23)

## 변경 요약

| 게임 | 변경 |
|------|------|
| 균형 | 마지막 입력 방향 idle drift 36°/s (반대 키로 상쇄 필요) |
| 받기 | 낙하 속도 105→157.5 (1.5×) |
| 양궁 | 화살 **팁** 기준 충돌 + 4서브스텝 (조기 명중 판정) |
| 쏘기 | RectMask2D, WS=플레이어 우측·운석 좌측·광선 좌발, 발사 간격 0.4s, 회전 정렬 |

## EditMode

| 테스트 | 결과 |
|--------|------|
| Balance_* (4) | PASS |
| Archery_* (2) | PASS |
| Shoot_ProgressAxisFlipsWithVerticalControlScheme | PASS |
| Balance_ContinuesDriftingInLastInputDirectionWhenReleased | PASS (신규) |

## MCP Play Mode

| Verifier | 결과 | 스크린샷 |
|----------|------|----------|
| `ShootMinigameVerifier.Run(true)` | ok | `shoot-ws-verify.png` |
| `ShootMinigameVerifier.Run(false)` | ok | `shoot-ad-verify.png` |
| `ArcheryMinigameVerifier.Run()` | ok | `archery-tip-verify.png` |

## 판정

EditMode 7건 + MCP 3건 PASS. 스크린샷 3장 보관.
