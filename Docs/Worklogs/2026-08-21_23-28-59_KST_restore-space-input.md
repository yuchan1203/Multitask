# 작업 내역서: Space 입력 복구 (Right Shift 동등)

- 완료 시각: 2026-08-21 23:28:59 KST
- 작업자: Auto (Composer)
- 요청: Space 키를 제품 허용 입력으로 넣고 전부 반영·보고
- 상태: 구현 완료(Unity 배치 테스트는 에디터 잠금 시 미실행 가능)

## 결정

- 사용자 최신 결정이 기존 Space 금지 정책을 대체한다.
- Space는 **RightShiftAction**(날기·양궁·점프·클릭)과 단계 시작·인트로에서 Right Shift와 **동일 동작**.
- 조합 후보 26개 유지(legacy 41~44 Space 전용 변형은 복구하지 않음).
- 숫자 `0` / Left Shift 금지는 유지.

## 변경 파일

- Runtime: `InputRouter.cs`, Archery/Click/Flight/Jump 모듈, `SessionFlowController.cs`, `MinigameRuntimeProfile.cs`, `SessionHudPresenter.cs`, `CatalogPresenter.cs`, `M3UiFactory.cs`
- Tests: `InputRouterEditModeTests.cs`, `CoreEditModeTests.cs`, `Phase4ControlEditModeTests.cs`
- Docs/규칙: `GAME_DESIGN_SPEC.md`, `AGENTS.md`, `Docs/README.md`, `PROJECT_STRUCTURE.md`, `Phase3/AUTOMATED_GATE_GUIDE.md`

## 검증

- 정적: 런타임이 Space를 BoundAction 경로로 허용하는지 확인.
- EditMode 배치: 이 세션에서 미실행(메인 에디터 잠금 가능) → 사용자 Play로 Space/Right Shift 동시 확인 권장.

## 남은 위험

- 양궁 레이아웃·데미지·마스크 등 이전 “완성 기준” 항목은 이번 범위 아님(다음 사이클).
- Phase 4 과거 Evidence/완료 보고는 당시 Space 금지 서술이 남아 있을 수 있음(역사 기록).

## Git

- 커밋/푸시: 요청 없음
