# 작업 내역서: Unity MCP 런타임·라이브러리 사전 점검

- 완료 시각: 2026-08-21 14:36:49 KST
- 작업자: Cursor Grok 4.6
- 요청: 코드 리뷰·스크린샷 분석에 앞서 MCP 연결에 필요한 라이브러리/런타임이 설치되어 있는지 확인
- 상태: 부분 완료

## 결정

- 이 프로젝트의 MCP 경로는 서드파티 Coplay `unity-mcp`(Python/`uv`)가 아니라 Unity CLI `unity mcp`다.
- 공식 Unity MCP는 Python `mcp` 패키지와 `uv`를 요구하지 않는다. 필수 런타임은 Unity CLI, 대상 에디터, Cursor `mcp.json`이다.
- 이 대화 세션에는 Unity MCP 서버가 등록되어 있지 않아 스크린샷 도구를 호출할 수 없다. Cursor 설정이 빠진 것이 차단 원인이다.

## 변경 내용

- 코드·패키지·설정 파일은 변경하지 않았다. 점검만 수행했다.

## 검증

- Python 3.12.10 설치됨. `import mcp` / `fastmcp`는 없음. `httpx` 0.28.1, `pydantic` 2.13.4, `uvicorn` 0.51.0은 있음.
- `uv` 실행 파일 없음(PATH 및 일반 설치 경로).
- Node.js v24.18.0, npm 11.16.0 설치됨. 전역 npm에 Unity MCP 관련 패키지는 없음.
- Unity CLI `1.0.0-beta.5` (`C:\Users\USER\AppData\Local\Unity\bin\unity.exe`). `unity mcp` / `unity mcp configure` 사용 가능.
- 에디터 `6000.3.15f1`가 실제 Unity 프로젝트 경로(`...\2d_multitask_scratch\2d_multitask_scratch`)로 실행 중.
- `Packages/manifest.json`에 MCP 전용 UPM 패키지는 없음. `com.unity.ai.inference` 2.6.1과 `ProjectSettings/Packages/com.unity.ai.assistant` 설정만 존재.
- 사용자 Cursor 설정 `~/.cursor/mcp.json`의 `mcpServers`는 빈 객체. 이 워크스페이스에 `.cursor/mcp.json` 없음.
- `unity mcp configure --list`는 Cursor를 "구성되지 않음"으로 표시.
- dry-run: `unity mcp configure cursor --local --project-path <실제 Unity 프로젝트>`는 워크스페이스 루트 `2d_multitask_scratch\.cursor\mcp.json`에 `unity mcp --project-path <중첩 프로젝트>`를 쓰도록 제안.
- 이 세션의 MCP 카탈로그: `cursor-app-control`, `cursor-ide-browser`, Cloudflare 플러그인. Unity 서버 없음.
- `Roll_Over_It_2`에는 프로젝트 로컬 `.cursor/mcp.json`이 이미 있음.

## 남은 위험과 다음 작업

- Cursor에 이 프로젝트용 `unity` MCP 항목이 없어 에디터 스크린샷·인스펙터 도구를 쓸 수 없다.
- 승인 후 `unity mcp configure cursor --local --project-path <중첩 Unity 프로젝트>` 실행, Cursor MCP 재연결, 이어서 코드 리뷰와 스크린샷 분석.
- 전역 `~/.cursor/mcp.json`에 이 프로젝트를 고정하면 `Roll_Over_It_2`와 충돌할 수 있으므로 프로젝트 로컬 설정을 우선한다.

## Git

- 변경 없음. 커밋하지 않음.
