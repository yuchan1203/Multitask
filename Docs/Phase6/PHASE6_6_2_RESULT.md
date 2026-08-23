# Phase 6.2 결과: 진행 저장과 난이도 횟수

- 완료일: 2026-08-24
- 선행: 6.1 기획, Gate P6-A(사용자 “6.2 승인합니다”)
- 다음: 6.3 순차 해금과 1203 제거

## 범위

- `sourceId` 1~6 플레이/클리어를 `PlayerPrefs` 키 `multitask.account.v1`에 JSON으로 저장한다.
- 난이도 선택 화면의 해금된 버튼에 횟수 줄을 그린다.
- FINAL 잠금·1203 입력은 그대로 둔다.

## 횟수 규칙

- `plays += 1`: `BeginSession`과 다시 도전으로 새 판을 열 때
- `clears += 1`: 성공 결과로 화면이 바뀔 때 한 번
- PlayMode/고정 시드 테스트는 `IsolateInMemory()`로 실제 PlayerPrefs를 건드리지 않는다

## 산출물

- `Assets/Multitask/Runtime/Progress/`
- `GAME_DESIGN_SPEC.md` §11
- EditMode `Phase6ProgressEditModeTests`
