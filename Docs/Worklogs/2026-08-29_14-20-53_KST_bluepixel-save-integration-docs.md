# 작업 내역서: bluepixel 세이브 연동 핸드오프 문서 재작성

- 완료 시각: 2026-08-29 14:20:53 KST
- 작업자: Cursor Grok 4.6
- 요청: Downloads의 원본 3개 md(api-contract / bluepixel-side / game-client-side)를 검토하고, Multitask 1 코드베이스에 맞춰 구체화. 파일 수는 3개로 고정하지 않음.
- 상태: 완료 (문서만. 게임/DB 구현 없음)

## 결정

의뢰인이 확정한 제품 규칙:

1. 게스트 플레이 허용. 클라우드 저장/불러오기는 로그인한 계정만. 로그인 UI는 설정.
2. 충돌은 전체 블롭 newer-wins (`updated_at` vs `clientUpdatedAt`). 필드 단위 머지 없음.

문서 구조는 원본 3개 대신 4개로 나눔. bluepixel 에이전트에게는 `api-contract.md` + `bluepixel-side.md`만 복사하면 된다.

구현 착수 전에 `GAME_DESIGN_SPEC.md` §11·§12·§14 개정이 필요하다고 핸드오프에 명시했다. 이번 작업에서 SPEC 본문은 고치지 않았다.

anon key 원문은 계약서에 적지 않는다.

## 변경 내용

신규

- `Docs/BluepixelSaveIntegration/api-contract.md` — 인증, `game_saves`/RLS/`updated_at` 트리거, upsert, newer-wins, 마이그레이션, CORS, Multitask `save_data` JSON, §5 채움 규칙, 목 vs 실연동 구분
- `Docs/BluepixelSaveIntegration/bluepixel-side.md` — 0단계 Auth 확인, 운영 DB 경계, 마이페이지는 `updated_at`만, CORS
- `Docs/BluepixelSaveIntegration/game-client-common.md` — UnityWebRequest REST, 세션, 공유 PC 로그아웃, 오류 문구
- `Docs/BluepixelSaveIntegration/multitask-1.md` — `PlayerAccountState` + `clientUpdatedAt`, 저장 훅, `RefreshSettingsUi`가 허위 newer-wins를 만들지 말 것, `MT6-` 유지, 설정 5번째 묶음, 테스트/MCP

원본 Downloads 3파일은 수정하지 않음.

## 검증

문서 대조: `PlayerAccountState`, `PlayerAccountStore`, `SessionFlowController`, `GameSettingsService`, `AccountCodeCodec`, `AppFlowState`, `M3UiFactory` 설정 섹션, 난이도 에셋 HP/초, `GAME_DESIGN_SPEC` §11–§16, `Packages/manifest.json`.

Unity Play Mode / Test Runner / Unity MCP는 런타임 변경이 없어 생략.

## 남은 위험과 다음 작업

- §5(URL, 테이블 완료, Auth 제공자)가 비어 있어 실연동은 아직 불가.
- bluepixel Auth가 이메일+비밀번호가 아니면 계약서 §1을 고쳐야 한다.
- `RefreshSettingsUi` → `Save()` 경로를 구현자가 놓치면 설정 화면만 열어도 클라우드를 덮어쓴다. `multitask-1.md` §4.1에 적어 두었다.
- 구현 시 SPEC 개정, gitignore된 키 에셋, EditMode 리졸버, 설정 UI 순.

## Git

커밋 없음 (요청 없음). 신규 untracked: `Docs/BluepixelSaveIntegration/` 및 이 작업 내역서.
