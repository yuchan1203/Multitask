# 작업 내역서: 리플레이성·입력 파이프라인 기준선

- 완료 시각: 2026-08-10 01:11:45 KST
- 작업자: Codex
- 요청: 숫자 `0`을 오른쪽 Shift로 치환하고 Space를 제거하며, 리플레이성 문서·레거시 아카이브·작업 내역서 체계를 만든 뒤 권장 진행 순서 1~7과 Git 기준선을 완료한다.
- 상태: 완료. 자동 검증은 통과했고 화면·오디오의 사용자 수동 승인은 별도 후속 항목이다.

## 결정

- 이식판의 허용 게임 조작키는 WASD, 방향키, 오른쪽 Shift뿐이다.
- 원본 숫자 `0` 동작은 오른쪽 Shift가 담당한다.
- Space는 조작, 시작키, 기본값, 안내문, 변형에서 허용하지 않는다.
- `Docs/GAME_DESIGN_SPEC.md`를 리플레이성·입력의 최상위 기준으로 삼는다.
- 과거 단계 문서는 삭제하지 않고 `Docs/Archive/Legacy`에 읽기 전용 근거로 보존한다.
- 자동 검증 완료와 수동 플레이 승인을 구분한다.

## 변경 내용

- `AGENTS.md`와 `Docs/Worklogs/README.md`에 모든 후속 작업의 종료 로그 규칙을 추가했다.
- `Docs/GAME_DESIGN_SPEC.md`, `Docs/IMPLEMENTATION_STATUS.md` 및 사용자·구조·실행 계획 문서를 현재 26개 변형 기준으로 정리했다.
- 과거 Markdown 7개를 `Docs/Archive/Legacy`로 이동하고 아카이브 안내를 추가했다.
- Scratch 감사 도구가 실제 원본 폴더, SB3, HTML을 재현 가능하게 읽도록 수정하고 보고서를 재생성했다.
- Unity의 숫자 `0` 계열 4개 변형을 오른쪽 Shift로 바꾸고 Space 변형과 참조를 제거했다.
- 조합기, 런타임 프로필, Main 씬, 게임 모듈, EditMode·PlayMode 테스트를 26개 변형 입력 체계에 맞췄다.
- 기존 Phase 2 구현, 프로젝트 자산, 이번 입력·문서 변경을 하나의 보존형 포팅 기준선으로 커밋했다.

## 검증

- 금지 입력 정적 검색: 런타임 `Key.Space`, `SpaceAction`, 왼쪽 Shift, Space 변형 참조 0건
- 변형 자산: 26개, 오른쪽 Shift 변형 4개
- 조합기: 1,000개 시드 충돌 0건, 5,000개 시드에서 26개 후보 모두 관측
- Scratch 감사: 48 targets, 4,833 blocks, 344 unique media, 누락·고아 자산 0
- Unity `6000.3.15f1` EditMode: 13/13 통과
- Unity `6000.3.15f1` PlayMode: 3/3 통과
- Windows 64-bit 빌드: 성공
- Git staged diff 공백 검사: 통과
- 첫 EditMode 실행은 `-quit` 때문에 결과 XML이 생성되지 않아 해당 옵션을 제거하고 다시 실행했다.
- 최종 Scratch 감사 재검사에서 인자를 옵션 형식으로 잘못 전달한 호출은 실패했으며, 위치 인자로 바로잡아 무결성 검사를 통과했다.

## 남은 위험과 다음 작업

- 여러 해상도와 창/전체 화면에서 실제 렌더링 승인이 필요하다.
- 실제 키보드에서 오른쪽 Shift 동작과 Space 무반응을 확인해야 한다.
- Scratch HTML과 11개 게임의 시각·속도·오디오를 나란히 비교해야 한다.
- 날기 장애물 형태와 FINAL BGM 순서는 원본 플레이 근거로 최종 확정해야 한다.

## Git

- 기준선 커밋: `5963487e1d9fc294cf7dbe9eac3e4356a111caff`
- 제목: `feat: establish preservation port baseline`
- 브랜치: `main`
- 원격 push: 수행하지 않음
