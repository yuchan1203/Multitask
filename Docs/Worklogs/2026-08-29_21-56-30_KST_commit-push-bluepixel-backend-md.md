# 작업 내역서: 클라우드 세이브 커밋·푸시 및 백엔드 인수인계 문서

- 완료 시각: 2026-08-29 21:56:30 KST
- 작업자: Cursor Grok 4.6
- 요청: 현재 작업을 커밋·푸시한 뒤, 웹 백엔드를 담당할 에이전트가 참고할 md를 하나만 만든다
- 상태: 완료

## 결정

- 웹 에이전트에게 복사해 줄 파일은 `Docs/BluepixelSaveIntegration/BLUEPIXEL_BACKEND.md` 하나다. 기존 `api-contract.md` / `bluepixel-side.md` 등은 유니티 저장소 내부용으로 남기고, 상단에 그 단일 파일을 가리키는 안내만 넣었다.
- `.cursor/`는 MCP 설정이 들어갈 수 있어 커밋하지 않는다.
- `SupabaseSecrets.asset`은 `.gitignore`에 이미 있으므로 커밋하지 않는다.

## 변경 내용

- `BLUEPIXEL_BACKEND.md`: Auth 확인, `game_saves` 스키마·RLS·트리거, CORS, 마이페이지 최소 UI, 검증, 보고 표. anon key 원문 금지.
- 같은 커밋에 앞선 클라우드 클라이언트(설정 로그인, newer-wins, REST)와 SPEC·테스트·증거 포함.

## 검증

- 이 요청에서는 추가 Unity Test Runner를 돌리지 않았다. 클라이언트 검증은 `Docs/Worklogs/2026-08-29_21-49-53_KST_cloud-save-backend.md`와 `Docs/Evidence/BluepixelSave_2026-08-29/`에 있다.
- 커밋 후 `git status`와 `origin/main` 푸시를 확인한다.

## 남은 위험과 다음 작업

- 계약 §5(프로젝트 URL)는 비어 있다. 실로그인·실 upsert는 bluepixel 쪽 테이블·CORS·이메일 로그인과 비밀값 전달 이후에만 가능하다.
- 이메일+비밀번호가 꺼져 있으면 게임 클라이언트 가정을 바꿔야 한다.

## Git

- 브랜치: `main`
- 원격: `origin/main`
- 이 작업 내역서는 해당 커밋에 포함된다.
