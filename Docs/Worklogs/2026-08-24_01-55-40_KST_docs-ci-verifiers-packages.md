# 작업 내역서: 레거시 문서 표시, CI, Verifier 분리, 패키지, 증거 경로

- 완료 시각: 2026-08-24 01:55:40 KST
- 작업자: Cursor Grok 4.6
- 요청: 이전 수정 커밋, 레거시 문서 명시, GitHub 자동 검사 설명/추가, Verifier 분리, 주요 미사용 패키지 제거, Space 웹 게이트 생략, 테스트가 Phase 4 증거를 덮어쓰지 않게
- 상태: 완료 (Unity MCP는 패키지 변경 후 이 세션에서 재연결되지 않아 EditMode 러너는 생략)

## 결정

- 현재 규칙은 `Docs/GAME_DESIGN_SPEC.md`만 따른다. Phase 2/3/4·IMPLEMENTATION_STATUS는 역사 스냅샷으로 표시한다.
- GitHub Actions는 Unity 없이 조합 1k/5k와 Digit0 정적 검색만 돌린다.
- 웹 Space 게이트는 사용자가 브라우저에서 정상이라고 했으므로 추가하지 않는다.
- 제거 패키지: AI Inference, Collab Proxy, Multiplayer Center, Visual Scripting. 2D Animation/Tilemap 등은 유지.

## 변경 내용

- 커밋 `0af348b`: Input null 가드, 30변형 조합 스크립트, README, gitignore
- Verifier 6개 파일로 분리 (클래스 이름 유지)
- `.github/workflows/lightweight-validation.yml`, `Tools/Validation/Assert-NoDigit0.ps1`
- EditMode 제어표 출력을 `ValidationArtifacts/EditMode/`로 이동
- `Packages/manifest.json`·lock에서 위 4패키지와 `com.unity.dt.app-ui` 제거
- `EditorBuildSettings`에서 app-ui config object 제거

## 검증

- `Assert-NoDigit0.ps1` 통과
- `Invoke-Phase4CombinationEvidence.ps1` conflict 0, 30/30, axis OK
- Verifier 파일 중괄호 개수 일치
- Unity Test Runner / MCP eval: 이 세션 MCP 네임스페이스 없음

## 남은 위험과 다음 작업

- GitHub Actions는 `git push` 후에 돌아간다. 비공개 저장소에서 Actions가 꺼져 있으면 Settings에서 켜야 한다.
- Unity가 패키지를 다시 resolve하면 `packages-lock.json`이 한 번 더 바뀔 수 있다.
- 에디터에서 스크립트 컴파일 경고만 확인하면 된다.

## Git

- `0af348b` fix: guard null Input during MCP verification and restore 30-variant checks
- 이 작업 내역서와 함께 후속 커밋 예정
