# 작업 내역서: 제품 랜덤 시드 / 테스트 고정 시드

- 완료 시각: 2026-08-21 22:56:23 KST
- 작업자: Auto (Composer)
- 요청: 게임 시작·다시 도전 시 랜덤 시드; 시드 지정은 테스트 전용
- 상태: 구현 완료(에디터 배치 테스트는 메인 프로젝트 잠금 가능)

## 요청 요약

제품 플레이에서 난이도 시작과 `다시 도전`이 매번 랜덤 시드 조합을 쓰도록 변경하고, Inspector 시드 고정은 테스트·재현 전용으로 분리한다.

## 결정

- `useFixedSeedForTesting` 기본 OFF(`Main.unity`).
- 제품: 시작·다시 도전·새 조합 모두 새 랜덤 시드.
- 테스트 모드: 시작=`initialSeed`, 다시 도전=동일 시드, 새 조합=시드+1.
- `GAME_DESIGN_SPEC` §6을 사용자 결정에 맞게 갱신(이전 “다시 도전=동일 시드” 제품 규칙 폐기).

## 변경 파일

- `Assets/Multitask/Runtime/UI/M3GameController.cs`
- `Assets/Multitask/Runtime/Session/SessionFlowController.cs`
- `Assets/Multitask/Scenes/Main.unity`
- `Assets/Multitask/Tests/PlayMode/CorePlayModeTests.cs`
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`
- `Docs/GAME_DESIGN_SPEC.md`
- 본 Worklog

## 검증

- 정적: 시드 정책 분기·AppFlow `Success/Failure → SessionSetup` 경로 확인.
- PlayMode: `ConfigureSeedPolicyForTests(true, 1)`로 기존 재현 검증 유지.
- Unity Test Runner 배치 실행은 이 세션에서 메인 에디터 잠금 여부에 따라 미실행 가능 → 사용자 Play로 스모크 권장.

## 남은 위험

- `다시 도전`과 `새 조합`이 제품에서 모두 랜덤이라 UX상 역할이 비슷함(의도된 요청).
- 고정 시드 테스트 시 Inspector에서 `Use Fixed Seed For Testing`을 켜야 함.

## Git

- 커밋/푸시: 요청 없음(미수행)
