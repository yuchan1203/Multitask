# Multitask 문서 안내

## 현재 기준 (이것을 따른다)

- [`GAME_DESIGN_SPEC.md`](GAME_DESIGN_SPEC.md): **현재 제품 규칙의 단일 기준.** 리플레이성, 입력, 11개 가족, 30개 변형, Space와 동작 A 대역 분리
- [`PROJECT_STRUCTURE.md`](PROJECT_STRUCTURE.md): Unity 프로젝트의 현재 폴더 구조와 수정 위치
- [`USER_TEST_GUIDE.md`](USER_TEST_GUIDE.md): 현재 메인 씬 실행 및 점검 절차
- [`SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`](SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md): 원본 Scratch 게임 분석과 보존 기준
- [`SourceAudit/Generated/`](SourceAudit/Generated/): Scratch 원본에서 자동 생성한 상세 목록 (`Tools/ScratchAudit/audit-scratch.mjs`가 덮어씀)

시작 씬은 `Assets/01.Scenes/BootScene.unity`다. 화면은 TitleScene·GuideScene·SettingScene·GameScene으로 나뉘며, 어느 씬에서 Play해도 BootScene부터 시작한다. 이식판 기본 조작키는 WASD, 방향키, 넘버패드 0, Space다. Space와 동작 A(논리 `RightShiftAction`)는 별도 변형·별도 대역이다.
