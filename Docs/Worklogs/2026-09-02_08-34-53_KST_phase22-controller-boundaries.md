# 작업 내역서: Phase 22 컨트롤러 책임 경계 분리

- 완료 시각: 2026-09-02 08:34:53 KST
- 작업자: Codex
- 요청: 승인된 BluePixel Phase 22 구조 개선을 보고서 순서대로 계속 진행
- 상태: 완료

## 결정

- Unity 직렬화 필드와 `M3GameController` MonoBehaviour 타입은 원본 파일에 그대로 유지한다.
- 설정·계정·클라우드 동작과 키 바인딩·클립보드 동작만 partial 파일로 분리한다.
- 런타임 생성 UI 계층을 만드는 `M3UiFactory`는 직접 특성화 테스트를 먼저 마련해야 하므로 이번 분리 범위에서 제외한다.

## 변경 내용

- `M3GameController.cs`: 부트, 수명주기, 세션 오케스트레이션 중심으로 축소하고 partial 선언으로 전환했다.
- `M3GameController.Settings.cs`: 설정, 계정 코드, 클라우드 계정 동작을 이동했다.
- `M3GameController.Input.cs`: 동작 키 캡처와 클립보드 보조 동작을 이동했다.
- 새 Unity 스크립트 각각에 고유 GUID의 `.meta` 파일을 추가했다.

## 검증

- Unity `6000.3.22f1` EditMode Test Runner: 111/111 통과, 실패·건너뜀 0.
- Unity `6000.3.22f1` PlayMode Test Runner: 6/6 통과, 실패·건너뜀 0.
- `git diff --cached --check`: 통과.
- 결과 XML과 로그는 `%LOCALAPPDATA%\BluePixel\artifacts\phase22\20260902-m3-controller-split\multitask`에 보관했다.

## 남은 위험과 다음 작업

- `M3UiFactory`는 런타임 계층·레이아웃·접근성 특성화 검증을 추가한 뒤 후속 분리한다.
- 실제 WebGL 브라우저 입력, 계정 연동, iframe 동작은 사용자 승인 묶음에서 실기 검증한다.
- 기존 사용자 변경인 Phase 4 증거 문서와 ProjectSettings 두 파일은 수정하거나 커밋하지 않았다.

## Git

- 구현 커밋: `c48b302 refactor: split Multitask controller responsibilities`
- 현재 브랜치: `phase21-canonical`
- 이 작업 로그는 구현 커밋 이후 별도 기록 커밋으로 추가한다.
