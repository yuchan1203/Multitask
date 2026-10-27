# Multitask 문서 안내

## 현재 기준 (이것을 따른다)

- [`GAME_DESIGN_SPEC.md`](GAME_DESIGN_SPEC.md): **현재 제품 규칙의 단일 기준.** 리플레이성, 입력, 11개 가족, 30개 변형, Space와 동작 A 대역 분리
- [`PROJECT_STRUCTURE.md`](PROJECT_STRUCTURE.md): Unity 프로젝트의 현재 폴더 구조와 수정 위치
- [`USER_TEST_GUIDE.md`](USER_TEST_GUIDE.md): 현재 메인 씬 실행 및 점검 절차
- [`SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`](SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md): 원본 Scratch 게임 분석과 보존 기준
- [`SourceAudit/Generated/`](SourceAudit/Generated/): Scratch 원본에서 자동 생성한 상세 목록 (`Tools/ScratchAudit/audit-scratch.mjs`가 덮어씀)
- [`Worklogs/`](Worklogs/): 에이전트가 작업 종료 때마다 추가하는 날짜·시간별 작업 내역서
- [`Evidence/<Feature>_<YYYY-MM-DD>/`](Evidence/): Unity MCP·수동 검증 스크린샷과 `VERIFICATION.md` (저장소 루트 `Docs/` 아래만 사용)

시작 씬은 `Assets/01.Scenes/BootScene.unity`다. 화면은 TitleScene·GuideScene·SettingScene·GameScene으로 나뉘며, 어느 씬에서 Play해도 BootScene부터 시작한다. 이식판 기본 조작키는 WASD, 방향키, 넘버패드 0, Space다. Space와 동작 A(논리 `RightShiftAction`)는 별도 변형·별도 대역이다.

## 레거시 스냅샷 (당시 기록, 현재 규칙 아님)

아래 파일은 해당 날짜의 완료·계획 기록이다. 입력·변형 수가 본문과 달라도 **`GAME_DESIGN_SPEC.md`를 따른다.**

- [`IMPLEMENTATION_STATUS.md`](IMPLEMENTATION_STATUS.md): 2026-08-10 기준선 (Space 금지·26변형은 이후 변경됨)
- [`PHASE2_COMPLETION_IMPLEMENTATION_PLAN.md`](PHASE2_COMPLETION_IMPLEMENTATION_PLAN.md): Phase 2 당시 실행 계획
- [`Phase3/`](Phase3/): Phase 3 종료 기록(SVG·Seed·Web 폰트·Gate D/E)
- [`Phase4/`](Phase4/): Phase 4 종료 기록(당시 26변형). `Phase4/Evidence/`는 그때의 자동 검증 산출물이며 테스트가 덮어쓰지 않는다
- [`Phase6/`](Phase6/): Phase 6 종료 기록(난이도 진행·순차 해금·계정 코드·동작 키 리맵, 6.6 승인 2026-08-25)
- [`Phase7/`](Phase7/): Phase 7 종료 기록(설정 화면 카드 + 4섹션, 메뉴 버튼 색, 상태 라벨, 웹 화면 제어 예외, 7.5 승인 2026-08-25). 종료 보고는 `PHASE7_COMPLETION_REPORT.md`
- [`Phase8/`](Phase8/): Phase 8 종료 기록(itch.io WebGL 버전 1, 8.5 승인 2026-08-26). 종료 보고는 `PHASE8_COMPLETION_REPORT.md`
- [`Archive/Legacy/`](Archive/Legacy/): 더 이전 계획·마일스톤. 읽기 전용
