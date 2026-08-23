# 작업 내역서: 슈팅·받기·HP·UI 수정

- 완료 시각: 2026-08-23 21:30:00 KST
- 작업자: agent (Auto)
- 요청: WS 운석 이미지 180°(이동 방향 유지), 받기 바구니 속도, HP바 모서리/중앙, 안내 오버레이 확대, 검정 배경 버튼 색
- 상태: 완료

## 결정

- WS 운석: 이동은 `Vector2.right` 유지, 회전만 `-90°`→`+90°` (`MeteorVerticalZDegrees`).
- 받기 4× 미적용 원인: `DodgeMovementModel.Step`가 입력을 ±1로 클램프. `inputGain` 매개변수 추가 후 Catch에서 `4f` 전달.
- HP바: fill에 `CompactCornerRadius` 적용, 배경 `(0.34,0.15)~(0.66,0.85)`로 중앙 정렬.
- 안내 오버레이: 슬롯 대비 약 88% 높이(6%~94%).
- 보조 버튼: `ButtonSecondary` (`0x3A4D78`)로 메뉴/설정/도감 등 가독성 개선.

## 검증

- `Catch_InputGainMovesBasketFasterThanDefault`, `Shoot_VerticalMeteorsFaceTravelWithPlus90WhileMovingRight` 테스트 추가.
- IDE linter: 오류 없음.

## Git

- 커밋 없음.
