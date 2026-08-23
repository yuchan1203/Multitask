# 작업 내역서: Space/RightShift 분리 변형 + 시작키 전면 수정

- 완료 시각: 2026-08-21 23:57:15 KST
- 작업자: Auto (Composer)
- 요청: Space≠RightShift 겸용 금지, 배정 키만 사용; 동작계열 최대 2; 시작은 스킴 전원 키
- 상태: 구현 완료

## 이해 정리(사용자 지적)

- Space와 Right Shift는 **같은 키로 둘 다 먹는 alias가 아님**.
- 날기·양궁·점프·클릭은 **미리 Space 또는 Right Shift 변형으로 배정**되어 나옴.
- 서로 다른 대역이므로 한 판에 동작 계열 **최대 2개**(예: 양궁=Space + 점프=Right Shift) 가능.
- 단계 시작: WASD 전부 / W|S / 배정 Space만 / 배정 Right Shift만 등 **스킴의 모든 키**.

## 구현

- `SpaceAction` + `InputChannel.Space` 추가
- 변형 자산 legacy 41~44 (`fly/archery/jump/click-space`) → 후보 **30**
- BoundAction alias 제거, 모듈은 배정 키만
- `GameplayKeys` + `IsAnyKeyHeld`로 단계 시작
- `GAME_DESIGN_SPEC` / `AGENTS.md` / 테스트 / Main.unity 반영

## Git

- 커밋 요청 없음
