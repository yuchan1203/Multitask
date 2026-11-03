# Multitask repository agent rules

이 파일의 규칙은 저장소 전체에 적용된다.

## 기준 문서 우선순위

1. 현재 작업에서 사용자가 직접 확정한 결정
2. `Docs/GAME_DESIGN_SPEC.md` (**현재 제품 규칙의 단일 기준**)
3. `Docs/PROJECT_STRUCTURE.md`
4. `Docs/SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`
5. `Docs/SourceAudit/Generated/`의 자동 생성 원본 감사 자료
6. 역사 스냅샷: `Docs/Phase3/`, `Docs/Phase4/`, `Docs/Phase6/`, `Docs/Phase7/`, `Docs/Phase8/`

상위 기준과 충돌하는 하위 문서는 구현 근거로 사용하지 않는다. 6번의 역사 스냅샷은 읽기 전용 참고 자료다. 입력·변형·조합은 `GAME_DESIGN_SPEC.md`만 따른다.

Phase 8은 2026-08-26에 종료했다. 종료 보고는 `Docs/Phase8/PHASE8_COMPLETION_REPORT.md`다. Phase 7 인계는 `Docs/Phase7/PHASE7_COMPLETION_REPORT.md`의 `Phase 8 인계` 절에 남아 있다.

## 입력 불변조건

- 이식판의 **기본** 게임 조작키는 `W`, `A`, `S`, `D`, 방향키, 넘버패드 0, Space이다.
- 원본 숫자 `0` → 넘버패드 0 **기본** 변형(논리 대역은 `RightShiftAction`). 원본 Space → Space 변형(legacy 41~44). 두 키는 **별도 대역**이며 한 변형에 겸용하지 않는다. 오른쪽 Shift는 설정에서 동작 A로 다시 배정할 수 있다.
- 단계 시작은 배정 스킴의 **모든 키** 중 하나로 한다(예: WASD 2축은 W/A/S/D 아무거나).
- 동작 A/B 물리 키는 설정에서 바꿀 수 있다. WASD·방향키·Escape는 동작 키로 쓰지 않는다. 숫자 `0`은 금지되지 않는다.
- 입력·변형·랜덤 조합을 바꾸기 전에 `Docs/GAME_DESIGN_SPEC.md`를 확인한다.

## 검증

- Unity 코드는 외부 `dotnet build`가 아니라 프로젝트에 고정된 Unity 버전의 배치 모드와 Test Runner로 검증한다.
- 씬과 ScriptableObject를 수정할 때 `.meta`, GUID, YAML 참조를 함께 확인한다.
- `Docs/SourceAudit/Generated`는 직접 고치지 않고 `Tools/ScratchAudit/audit-scratch.mjs`로 재생성한다.
- 커밋 전 `git status --short`와 테스트 결과를 확인한다.
