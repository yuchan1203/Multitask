# TitleUI 초기 화면 상태 수정과 인트로 영상 적용

## 요청
- 새 인코딩 인트로 영상을 StreamingAssets에 적용.
- BootScene에서 Play 시 TitleScene 화면이 약 0.3초 보이는 문제: TitleUI 프리팹에서 IntroScreen만 켜고 나머지는 끄기.

## 결정
- `TitleUI.prefab`의 `MainMenuScreen`, `DifficultyScreen`을 `m_IsActive: 0`으로 저장. `IntroScreen`만 활성.
- `UiPrefabBuilder.BuildUiPrefab`이 Title 프리팹을 다시 만들 때도 같은 상태가 되도록 두 화면을 비활성화.
- GuideUI/SettingUI/GameUI는 이번 범위에서 제외.
- 이전 로그(intro-video-encode-fix)의 "StreamingAssets 영상은 덮어쓰지 않음"은 이후 사용자 확인을 받아 적용했으므로 이 로그로 정정한다.
- 새 mp4(`render_intro.py` baseline·bt709 태그)를 `Assets/StreamingAssets/Intro/multitask-intro.mp4`에 복사.

## 변경 파일
- `Assets/03.Prefabs/UI/TitleUI.prefab`
- `Assets/02.Scripts/Editor/UiPrefabBuilder.cs`
- `Assets/StreamingAssets/Intro/multitask-intro.mp4`
- `Tools/IntroVideo/render_intro.py`

## 검증
- EditMode 139개 통과.
- PlayMode 10개: 첫 실행에서 `Music_UsesSymbolTheme...` 1건이 타이밍 문제로 실패했으나 단독 실행(변경 유무 모두)과 전체 재실행에서 통과. 오디오 대기 시간 기반 테스트의 간헐 실패로 판단.
- 에디터에서 깜빡임이 실제로 사라졌는지, Unity의 영상 경고 두 건이 사라졌는지는 사용자 눈 확인 필요. 빌드 확인은 하지 않음.

## 남은 위험
- 다른 화면(Guide/Setting/Game) 프리팹도 모든 화면이 켜진 채 저장되어 있다면 같은 구조의 깜빡임 가능.

## Git 상태
main에 커밋.
