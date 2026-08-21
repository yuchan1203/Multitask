# 작업 내역서: Phase 2 수동 승인 준비 안내

- 완료 시각: 2026-08-10 01:53:59 KST
- 작업자: Codex
- 요청: 원본 이미지 적용, 실제 키보드, 11개 게임 원본 비교, 10분 장기 실행, Phase 2 최종 승인을 사용자가 진행할 수 있도록 구체적인 절차를 제시한다.
- 상태: 완료. 승인 절차를 정리했으며 이미지 확장과 Space 간접 입력 수정 뒤 수동 테스트를 시작해야 한다.

## 결정

- 사용자가 Unity Inspector에서 원본 파일을 직접 추측해 연결하지 않는다.
- 기본 24개 런타임 SVG는 Scratch 원본과 MD5가 일치하므로 유지한다.
- 동적 의상과 경고·피격 상태를 코드와 Sprite 데이터로 확장한 승인용 빌드를 먼저 만든다.
- 실제 입력, 원본 비교, 10분 테스트는 같은 승인용 빌드에서 순서대로 수행한다.
- 최종 승인은 다섯 게이트의 빌드 번호와 증거가 모두 기록된 뒤 받는다.

## 조사 결과

- 현재 `Assets/Multitask/Sprites`의 SVG 24개는 모두 `assets.csv`의 원본 MD5와 일치한다.
- 부족한 범위는 받기 8종, 칸피하기 보드 상태, 양궁 충전 1~4, 들어가기 표정·카운트다운, 클릭 게이지 연속 의상, 일부 경고·피격 의상이다.
- 현재 `Phase2SpriteLibrary`는 쏘기·받기·양궁·균형·들어가기의 대표 Sprite 12개만 직렬화한다.
- 인트로가 `Keyboard.current.anyKey`를 사용하므로 Space도 인트로를 통과시킨다. 직접 `Key.Space` 검색에는 나타나지 않았던 간접 입력 경로이며 승인 전에 수정해야 한다.

## 검증 근거

- 원본 역할표: `Docs/SourceAudit/Generated/assets.csv`
- 현재 연결 데이터: `Assets/Multitask/Data/SpriteLibrary.asset`
- 현재 런타임 Sprite: `Assets/Multitask/Sprites`
- 입력 간접 경로: `InputRouter.AnyKeyWasPressedThisFrame` → `M3GameController.HandleKeyboardShortcuts`

## 남은 위험과 다음 작업

- 동적 원본 의상 적용과 Space 제외형 인트로 입력을 구현한다.
- 승인용 Windows 빌드를 고정 경로와 식별 가능한 버전으로 생성한다.
- 사용자는 그 빌드로 실제 키보드, 11개 게임, 10분 테스트를 수행하고 시드·시간·스크린샷을 기록한다.

## Git

- 기준 브랜치: `main`
- 시작 HEAD: `bb93538b0b7fca5e7360a9ebdd617fe3ec888471`
- 현재 변경에는 이전 날기·BGM 작업과 이 작업 내역서가 포함되며 커밋하지 않았다.
- 원격 push: 수행하지 않음
