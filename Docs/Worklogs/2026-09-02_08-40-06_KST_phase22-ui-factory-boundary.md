# 작업 내역서: Phase 22 런타임 UI 팩토리 경계 분리

- 완료 시각: 2026-09-02 08:40:06 KST
- 작업자: Codex
- 요청: 승인된 BluePixel Phase 22 구조 개선을 보고서 순서대로 계속 진행
- 상태: 완료

## 결정

- 런타임 UI 계층 계약을 특성화 테스트로 먼저 고정한 뒤 설정 화면 생성 책임을 분리한다.
- 화면·컨트롤 이름, 부모 계층, 활성 상태, 4개 슬롯 배열 계약과 public API는 바꾸지 않는다.
- 공용 UI primitive 생성기는 원본 팩토리에 남겨 설정 레이아웃과 재사용 primitive의 리뷰 경계를 분명히 한다.

## 변경 내용

- `M3UiFactoryEditModeTests.cs`: 필수 화면, 설정 컨트롤, 슬롯 배열과 루트 부모 계층을 검증하는 특성화 테스트를 추가했다.
- `M3UiFactory.Settings.cs`: 설정 화면 구성, 카드, 행 스택 책임을 이동했다.
- `M3UiFactory.cs`: partial 선언으로 전환하고 741줄에서 573줄로 축소했다.
- 새 스크립트와 테스트 각각에 고유 GUID의 `.meta` 파일을 추가했다.

## 검증

- 분리 전 Unity `6000.3.22f1` EditMode: 112/112 통과.
- 분리 후 Unity `6000.3.22f1` EditMode: 112/112 통과, 실패·건너뜀 0.
- 분리 후 Unity `6000.3.22f1` PlayMode: 6/6 통과, 실패·건너뜀 0.
- `git diff --cached --check`: 통과.
- 결과 XML과 로그는 `%LOCALAPPDATA%\BluePixel\artifacts\phase22` 아래의 UI 팩토리 특성화·분리 폴더에 보관했다.

## 남은 위험과 다음 작업

- `M3UiFactory.cs`의 공용 primitive와 메인 화면 생성은 서로 함께 바뀌는 계약이므로 추가 분리는 실제 변경 빈도와 테스트 필요가 생길 때 진행한다.
- 실제 WebGL 브라우저 레이아웃·키 입력은 Phase 22.7 실기 승인 묶음에서 확인한다.
- 기존 사용자 변경인 Phase 4 증거 문서와 ProjectSettings 두 파일은 수정하거나 커밋하지 않았다.

## Git

- 특성화 테스트: `9d76524 test: characterize Multitask runtime UI factory`
- 구조 분리: `25cd549 refactor: isolate Multitask settings UI construction`
- 현재 브랜치: `phase21-canonical`
- 이 작업 로그는 구현 커밋 이후 별도 기록 커밋으로 추가한다.
