# 작업 내역서: 로컬 Unity MCP 재연결 시도

- 완료 시각: 2026-08-21 15:08:30 KST
- 작업자: Cursor Grok 4.6
- 요청: 로컬 MCP 연결을 다시 시도
- 상태: 부분 완료 / 에디터 쪽 브리지에서 차단

## 결정

- Cursor 프로젝트 로컬 `.cursor/mcp.json`의 `unity mcp --project-path <중첩 프로젝트>` 구성은 유지한다. 이 스택은 AI Assistant relay가 아니라 Unity CLI + `com.unity.pipeline`이다.
- 도구가 안 보이는 직접 원인은 Cursor 설정 파일이 아니라, 이 에디터 인스턴스에 Pipeline HTTP 서버가 떠 있지 않은 것이다.

## 변경 내용

- `Packages/manifest.json`에 `com.unity.pipeline` 0.5.0-exp.1 추가 (`unity pipeline install`).
- `Packages/packages-lock.json`에 동일 패키지 lock 항목 추가.
- `ProjectSettings/PackageManagerSettings.asset`의 `m_EnablePreReleasePackages`를 1로 변경(실험 패키지 해석 허용).
- `.cursor/mcp.json`은 기존 로컬 구성을 유지.

## 검증

- Cursor 로그: `project-0-2d_multitask_scratch-unity` stdio spawn 성공. `unity mcp` 프로세스(프로젝트 경로 포함) 실행 중.
- 이 세션 MCP 카탈로그에는 여전히 `unity` 서버가 없음. 도구 목록 0.
- `unity pipeline list`: 에디터 PID 11004, `hasPipelinePackage: true`(manifest 기준), `isReachable: false`, `apiUrl: null`.
- `Library/Pipeline/.unity-pipeline-port` 없음. `Library/PackageCache`에 `com.unity.pipeline@*` 폴더 없음.
- `relay_win.exe --mcp` 프로브: `1 debug tools + 0 Unity tools`, Unity named pipe 미연결.
- Editor.log: Package Manager가 `com.unity.ide.visualstudio@2.0.28` 추가 중 `EPERM: operation not permitted, rename ... PackageCache` 오류.

## 남은 위험과 다음 작업

- Unity Editor가 실험 패키지를 실제로 import하고 Pipeline 서버를 기동해야 한다. 필요 시 Editor 재시작, Package Manager에서 `com.unity.pipeline` 확인, 메뉴 Pipeline > Start Server.
- PackageCache rename EPERM이 계속되면 백신/파일 잠금을 해제하거나 Editor를 재시작한다.
- 서버가 reachable이 된 뒤 Cursor MCP를 Refresh해야 이 채팅에서 Unity 도구가 보인다.

## Git

- 커밋하지 않음. 변경 후보: `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/PackageManagerSettings.asset`.
