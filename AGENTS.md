# Multitask repository agent rules

이 파일의 규칙은 저장소 전체에 적용된다.

## 기준 문서 우선순위

1. 현재 작업에서 사용자가 직접 확정한 결정
2. `Docs/GAME_DESIGN_SPEC.md` (**현재 제품 규칙의 단일 기준**)
3. `Docs/Phase8/PHASE8_DETAILED_PLAN.md` (Phase 8 실행 계획. 제품 규칙이 아님)
4. `Docs/PROJECT_STRUCTURE.md`
5. `Docs/SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`
6. `Docs/SourceAudit/Generated/`의 자동 생성 원본 감사 자료
7. 역사 스냅샷: `Docs/IMPLEMENTATION_STATUS.md`, `Docs/Phase3/`, `Docs/Phase4/`, `Docs/Phase6/`, `Docs/Phase7/`, `Docs/PHASE2_COMPLETION_IMPLEMENTATION_PLAN.md`, `Docs/Archive/Legacy/`

상위 기준과 충돌하는 하위 문서는 구현 근거로 사용하지 않는다. 7번의 역사 스냅샷과 `Docs/Archive/Legacy`는 읽기 전용 참고 자료다. 입력·변형·조합은 `GAME_DESIGN_SPEC.md`만 따른다.

Phase 8은 웹 배포와 버전 1 릴리스다. 실행 계획은 `Docs/Phase8/PHASE8_DETAILED_PLAN.md`다. Phase 7은 2026-08-25에 종료했고, 그때의 인계는 `Docs/Phase7/PHASE7_COMPLETION_REPORT.md`의 `Phase 8 인계` 절에 있다.

## 입력 불변조건

- 이식판의 **기본** 게임 조작키는 `W`, `A`, `S`, `D`, 방향키, 오른쪽 Shift, Space이다.
- 원본 숫자 `0` → 오른쪽 Shift **기본** 변형, 원본 Space → Space 변형(legacy 41~44). 두 키는 **별도 대역**이며 한 변형에 겸용하지 않는다.
- 단계 시작은 배정 스킴의 **모든 키** 중 하나로 한다(예: WASD 2축은 W/A/S/D 아무거나).
- 동작 A/B 물리 키는 설정에서 바꿀 수 있다. WASD·방향키·Escape는 동작 키로 쓰지 않는다. 숫자 `0`은 금지되지 않는다.
- 입력·변형·랜덤 조합을 바꾸기 전에 `Docs/GAME_DESIGN_SPEC.md`를 확인한다.

## 작업 종료 로그

에이전트는 작업을 완료하고 사용자에게 최종 보고하기 전에 반드시 `Docs/Worklogs`에 Markdown 작업 내역서를 하나 추가한다.

- 파일명: `YYYY-MM-DD_HH-mm-ss_KST_<short-slug>.md`
- 시간대: Asia/Seoul(KST)
- 같은 초에 충돌하면 파일명 끝에 `-02`, `-03`처럼 번호를 붙인다.
- 기존 로그는 수정하거나 덮어쓰지 않는다.
- 로그에는 요청, 결정, 변경 파일, 검증 결과, 남은 위험, Git 상태 또는 커밋을 기록한다.
- 비밀값, 토큰, 개인 인증 정보는 기록하지 않는다.
- 조사만 수행한 작업도 결과와 근거를 로그로 남긴다.

형식과 필수 항목은 `Docs/Worklogs/README.md`를 따른다.

## 검증

- Unity 코드는 외부 `dotnet build`가 아니라 프로젝트에 고정된 Unity 버전의 배치 모드와 Test Runner로 검증한다.
- 씬과 ScriptableObject를 수정할 때 `.meta`, GUID, YAML 참조를 함께 확인한다.
- `Docs/SourceAudit/Generated`는 직접 고치지 않고 `Tools/ScratchAudit/audit-scratch.mjs`로 재생성한다.
- 커밋 전 `git status --short`와 테스트 결과를 확인한다.
