# Multitask 문서 안내

현재 문서는 구현 단계 번호가 아니라 실제 사용 목적에 따라 나뉜다.

- `GAME_DESIGN_SPEC.md`: 리플레이성, 입력, 11개 가족과 30개 변형의 최상위 제품 기준
- `IMPLEMENTATION_STATUS.md`: 과거 기준선 상태(날짜가 오래된 요약; Phase 진행은 Phase3/Phase4 문서를 우선)
- `PROJECT_STRUCTURE.md`: Unity 프로젝트의 현재 폴더 구조와 수정 위치
- `Phase3/`: Phase 3 종료 문서(SVG·Seed·Web 폰트·Gate D/E)
- `Phase4/`: Phase 4 종료 문서(11가족 랜덤 슬롯/키·조작·Scratch 골자·통합 승인) — `PHASE4_COMPLETION_REPORT.md`
- `PHASE2_COMPLETION_IMPLEMENTATION_PLAN.md`: 보존형 Phase 2 마무리 작업 순서와 완료 조건
- `SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`: 원본 Scratch 게임 분석과 보존 기준
- `USER_TEST_GUIDE.md`: 현재 메인 씬 실행 및 점검 절차
- `SourceAudit/Generated/`: Scratch 원본에서 자동 생성한 상세 목록
- `Worklogs/`: 에이전트가 작업 종료 때마다 추가하는 날짜·시간별 작업 내역서
- `Evidence/<Feature>_<YYYY-MM-DD>/`: Unity MCP·수동 검증 스크린샷과 `VERIFICATION.md` (Git 저장소 루트의 `Docs/` 아래만 사용; `Assets/` 아래에 두지 않음)
- `Phase4/Evidence/`: Phase 4 게이트 로그·XML 등 자동 검증 산출물
- `Archive/Legacy/`: 현재 기준으로 사용하지 않는 과거 계획·마일스톤 문서

`SourceAudit/Generated`는 `Tools/ScratchAudit/audit-scratch.mjs`가 덮어쓰는 영역이다. 직접 작성한 판단이나 구현 메모를 넣지 않는다.

Unity에서 실행할 씬은 `Assets/Multitask/Scenes/Main.unity` 하나다. 과거 M2~M6 기획 단계용 씬과 생성기는 제거되었다.

이식판의 게임 조작키는 WASD, 방향키, 오른쪽 Shift, Space이다. Space와 오른쪽 Shift는 별도 변형·별도 대역이다.
