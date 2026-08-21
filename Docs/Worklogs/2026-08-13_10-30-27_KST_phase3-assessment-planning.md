# 작업 내역서: Phase 3 현황 조사와 구현 전 기획

- 완료 시각: 2026-08-13 10:30:27 KST
- 작업자: Codex
- 요청: 첨부 스크린샷의 1px Sprite와 `SEED 1203` 노출 원인을 조사하고, Phase 3 코드 수정 전 기획서·폴더 안내·사용자 인수인계를 작성
- 상태: 기획 완료, 런타임 구현 대기

## 결정

- 이번 채팅 작업을 Phase 3로 분류했다.
- 코드, 씬, Sprite 메타를 수정하기 전에 현황과 구현 게이트를 문서화했다.
- 향후 GPT의 Windows 테스트 빌드는 `C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows` 아래에만 만든다.
- `2d_multitask_scratch_web`은 사용자 전용 빌드·배포 영역으로 두고 수정하지 않는다.
- 기존 Phase 2 미커밋 변경은 보존한다.
- 대표 `click-button.svg` 한 개의 A/B 검증을 사용자 승인 뒤 첫 구현 단위로 정했다.

## 변경 내용

- `Docs/Phase3/README.md` 추가
- `Docs/Phase3/PHASE3_CURRENT_STATE_AND_PLAN.md` 추가
- `Docs/Phase3/USER_HANDOFF.md` 추가
- 본 append-only 작업 내역서 추가
- 런타임 코드, 씬, 자산, `.meta`, ProjectSettings는 수정하지 않음

## 검증

- 첨부 스크린샷에서 절차형 게이지는 정상이고 Sprite 기반 요소만 점/선으로 보이는 차이를 확인했다.
- `M3UiFactory`의 1920×1080 Canvas 기준과 대표 RectTransform 크기를 확인했다.
- `Assets/Multitask/Sprites`의 SVG 메타 58개가 모두 `svgType: 0`, `svgPixelsPerUnit: 100`임을 확인했다.
- 로컬 Unity `6000.3.15f1` API reflection으로 `VectorSprite=0`, `UISVGImage=4`를 확인했다.
- 로컬 Unity API 문서에서 `UISVGImage`가 UI Canvas 마스킹 호환 타입임을 확인했다.
- `Phase2VisualAssetSetup.ApplyScratchPivot()`가 `m_SvgType=0`을 강제하는 것을 확인했다.
- `Main.unity`와 `M3GameController`의 `initialSeed=1203`, `UpdateHud()`의 `SEED` 출력, FINAL 해제 코드 `1203` 중복을 확인했다.
- Windows 빌드 폴더에는 기존 `MultitaskPhase2`와 `Phase2Validation`이 있고 Web 폴더는 비어 있음을 확인했다.
- Unity 테스트와 빌드는 기획 단계이므로 실행하지 않았다.

## 남은 위험과 다음 작업

- SVG 원인은 근거가 높지만 대표 자산의 실제 `UISVGImage` Play Mode A/B가 끝나기 전에는 전체 58개를 수정하지 않는다.
- Base64 PNG `<image>`를 포함한 쏘기 SVG는 별도 호환성 문제가 남을 수 있다.
- 현재 Git 작업 트리에 기존 Phase 2 tracked 26개 변경과 여러 untracked 자산/도구가 있으므로 범위를 계속 분리해야 한다.
- 사용자 Gate A 승인 뒤 `click-button.svg` 한 개만 바꾸고 화면·GUID·Pivot을 비교한다.

## Git

- 브랜치: `main`
- HEAD: `bb93538`
- 기존 변경을 stage, commit, push, reset하지 않았다.
- 이번 작업은 새 Phase 3 문서와 새 작업 내역서만 추가했다.
