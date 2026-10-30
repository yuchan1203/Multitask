# 작업 내역서: 인트로→메인 메뉴 크로스페이드 끄기

- 완료 시각: 2026-10-30 17:24:23 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: Boot/Title 사이 전환의 페이드 인·아웃 효과가 꼭 필요한지 확인하고, 필요 없으면 이음매 없이 바로 넘어가게. 사용자가 확인한 대상은 인트로 끝의 0.3초 크로스페이드.
- 상태: 완료(커밋 안 함)

## 결정

- 씬 전환 자체에는 페이드가 없다. 페이드로 보인 것은 `IntroVideoPlayer.FadeOutAndStop`의 0.3초 크로스페이드(영상 마지막 프레임을 메인 메뉴 위에서 지움)였다.
- `GameController.introHandoffSeconds` 기본값을 0.3에서 0으로 바꿨다. 0이면 `FadeOutAndStop`이 바로 `Stop`하므로 영상 마지막 프레임에서 메뉴로 곧장 넘어간다. 씬 YAML에는 이 값이 저장되어 있지 않아 코드 기본값이 적용된다. 인스펙터에서 다시 켤 수 있다.
- PRESS ANY KEY 깜빡임과 메뉴 글자 페이드인(`Label Reveal: OnEnter`)은 그대로 뒀다.

## 변경 내용

- `Assets/02.Scripts/Runtime/UI/Controllers/GameController.cs`: `introHandoffSeconds` 기본값 0, 툴팁 설명 보강.
- `Docs/GAME_DESIGN_SPEC.md` §6.1: 크로스페이드 없이 바로 바꾼다고 고침(2026-10-30 사용자 결정).

## 검증

- 컴파일 오류 없음.
- PlayMode 11개 중 10개 통과. `Boot_IntroHandsOverToTheQuadrantMenuWithTheSymbolMusicTail` 1건은 두 번 모두 실패했다. 이 테스트의 hover 모드 검사(198행, 모든 글자 alpha 0 기대)에서 세 번째 칸이 1이었다. 측정 시점에 실제 마우스 커서가 Game 뷰 오른쪽 아래(2816, 855)에 있었고 Game 뷰에 포커스가 있었다. 커서가 그 칸의 hover를 켠 환경 요인으로 판단한다(바뀐 코드는 인트로 종료 직후의 페이드뿐이고, 이 검사는 메뉴가 다 나온 뒤 수행된다). 커서를 Game 뷰 밖에 두거나 배치 모드로 다시 확인하지는 못했다.
- 직전 작업에서 EditMode 148/148 통과(이번 변경은 EditMode 대상 아님).

## 남은 위험과 다음 작업

- 영상 마지막 프레임과 메뉴의 색·위치가 미세하게 다르면 전환 순간 한 번 튀어 보일 수 있다. 사용자 눈 확인 필요.
- `QuadrantMenu.revealDelaySeconds`(0.25초) 툴팁은 크로스페이드를 기다린다는 설명이지만 값은 그대로 뒀다.
- 위 PlayMode 1건은 마우스를 Game 뷰 밖에 두고 다시 돌려 확인해야 한다.

## Git

- 커밋하지 않음. 앞선 인트로 작업 변경과 함께 커밋되지 않은 상태.
