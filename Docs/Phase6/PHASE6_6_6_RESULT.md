# Phase 6.6 결과: 통합 검증

- 완료일: 2026-08-25
- 선행: 6.5 동작 키 리맵 (`31f3e14`)
- 다음: Phase 6 종료 (`PHASE6_COMPLETION_REPORT.md`, `PHASE6_CLOSE.md`)

## 범위

- 6.2~6.5를 한 흐름으로 검증한다. 새 제품 기능은 넣지 않는다.
- PlayMode를 녹색으로 맞추기 위해 부팅 직후 BGM·상태 스프라이트 수 단언만 현재 제품에 맞게 고친다.
- `다시 도전` 시드 규칙을 고정 시드(유지)와 제품(새 시드)으로 잠근다.

## 검증 행렬

| 검사 | 결과 |
|---|---|
| plays/clears 증가 | PlayMode `MainScene` 성공 1 → 다시 도전 후 plays 2. 코드 적용 후 화면 `플레이 3 · 클리어 1` |
| 난이도 버튼 문구 | 해금 3줄, 잠김 `잠김` + `이전 난이도를 클리어하세요` |
| 순차 해금 | 클리어 0이면 매우 쉬움만. 코드로 1 클리어면 쉬움 열림, 보통은 잠김. `SelectDifficulty(2)` 거부 |
| 1203 제거 | 난이도/결과/계정 코드에 없음. `VeryHardSuccess_DoesNotRevealLegacyUnlockCode` Passed |
| 코드 왕복·실패 안전 | 잘못된 코드는 JSON 유지. 픽스처 적용 후 횟수·Enter 반영 |
| 설정 필드 코드 포함 | `MT6-` 길이 665, 진행+키+설정 |
| 리맵 입력=안내 | 동작 B Enter 후 설정·인트로·도감에 `ENTER` |
| Digit0 / 리맵 | 클로즈 직전: `0` 허용. WASD·방향키·Esc만 거부 |
| 다시 도전 시드 규칙 | 고정 시드: 같은 시드. 제품: 새 시드 |

## 완료 조건

- [x] EditMode Phase6 + PlayMode 통합
- [x] MCP/pipeline 난이도·설정 `capture_game_view source=screen`
- [x] 사용자 “6.6 승인”
- [x] 승인 후 `PHASE6_COMPLETION_REPORT.md`

## 참고 (테스트만 맞춤)

- `AssignedStateSpriteCount` 기대값을 37에서 30으로 맞춤. EditMode·시각 자산과 같음.
- 부팅은 Intro에 머물지 않고 `Start()`에서 MainMenu로 가므로, PlayMode BGM 단언은 `MainMusic`. `sourceId 6` BGM은 계속 `HiddenMusic`.
