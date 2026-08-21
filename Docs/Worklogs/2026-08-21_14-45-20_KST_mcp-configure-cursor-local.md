# 작업 내역서: Cursor 프로젝트 로컬 Unity MCP 등록

- 완료 시각: 2026-08-21 14:45:20 KST
- 작업자: Cursor Grok 4.6
- 요청: 이 워크스페이스에 Unity MCP를 프로젝트 로컬로 연결
- 상태: 부분 완료

## 결정

- 전역 `~/.cursor/mcp.json`은 비워 두고, 워크스페이스 로컬 `.cursor/mcp.json`만 사용한다. `Roll_Over_It_2` 전역 고정과 충돌하지 않게 하기 위함이다.
- `--project-path`는 중첩된 실제 Unity 프로젝트 경로를 가리킨다.

## 변경 내용

- 생성: `.cursor/mcp.json`
  - command: `unity`
  - args: `mcp --project-path <중첩 Unity 프로젝트>`

## 검증

- `unity mcp configure cursor --local --yes --non-interactive --project-path <중첩 프로젝트>` 종료 코드 0. 구성 파일 생성 메시지 확인.
- 생성된 JSON의 project-path가 `...\2d_multitask_scratch\2d_multitask_scratch`인지 확인.
- `unity mcp --project-path <경로>` 프로브: 서버가 stdio로 시작되며 클라이언트 연결 대기에 진입.
- Unity Editor `6000.3.15f1` 프로세스가 동일 프로젝트로 실행 중.
- 이 채팅 세션의 MCP 카탈로그에는 아직 `unity` 서버가 없다. CLI도 애플리케이션 재시작을 안내했다.

## 남은 위험과 다음 작업

- Cursor가 로컬 MCP 설정을 다시 읽기 전에는 이 대화에서 Unity 스크린샷/에디터 도구를 쓸 수 없다.
- 경로에 공백(`01. Unity_Project_Files`)이 있어, 잘못된 인자 분해가 나면 Cursor MCP 로그를 확인해야 한다. Roll_Over_It_2와 동일한 JSON 형식이라 Cursor spawn이 정상이면 문제 없다.
- 사용자가 Cursor MCP를 재연결하거나 앱을 재시작한 뒤 코드 리뷰·스크린샷 분석을 이어간다.

## Git

- 추적 대상일 수 있는 `.cursor/mcp.json`이 추가됨. 커밋하지 않음.
