# Phase 3 Gate B 결과: `click-button.svg` 단일 임포트 검증

- 수행일: 2026-08-13 KST
- 선행 승인: Gate A 승인
- 상태: Gate B 완료, 후속 Gate C 완료
- 영구 변경 대상: `Assets/Multitask/Sprites/click-button.svg.meta` 한 파일

## 결론

첨부 화면의 1px Sprite 현상은 `VectorSprite` 임포트 방식에서 재현됐고, `TexturedSprite`로 바꾸면 같은 118×118 UI 영역에서 정상 크기로 복구됐다.

기획서의 1순위 후보였던 `UISVGImage`는 이 프로젝트의 기존 `UnityEngine.UI.Image` 경로에서 Sprite를 생성하지 못했다. 따라서 Gate B에서는 적용하지 않았고, 실제로 호환되는 `TexturedSprite`를 대표 자산 한 개에만 유지했다.

## A/B 측정

두 렌더는 1280×720, `CanvasScaler` 기준 해상도 1920×1080, Match 0.5, `Image` RectTransform 118×118, Preserve Aspect 조건으로 측정했다.

| 항목 | 변경 전 `VectorSprite` | 변경 후 `TexturedSprite` |
|---|---:|---:|
| SVG 타입 값 | 0 | 1 |
| 요청 UI 크기 | 118×118 | 118×118 |
| 화면상 불투명 영역 | 1×1px | 78×78px |
| 불투명 픽셀 수 | 1 | 4,896 |
| Sprite rect | 약 41.25×41.25 | 256×256 |
| PPU | 100 | 100 |

1280×720에서 118 UI 단위는 약 79 화면 픽셀이므로, 측정된 78×78px은 의도한 크기와 일치한다.

## 참조 보존 확인

- SVG 원본 SHA-256: 변경 없음 (`EF4470240CCFDD824AE86C1A1BE1F53EF5590CB1B587D114935AF220225BCDE5`)
- Asset GUID: 유지 (`ee90921f188a4d049bd59f177a23edae`)
- Sprite local file ID: 유지 (`3286163911610860551`)
- `Main.unity`의 기존 참조: 정상 해석
- 불러온 Sprite와 Scene 참조: 동일 객체로 확인
- Pivot: 중앙 `(0.5, 0.5)` 유지
- SpriteID: 유지 (`f3205ec5983e9344ca0412a44ffe968e`)

임포터가 자동으로 Sprite 이름을 `click-buttonSprite`에서 `click-button`으로, Sprite rect를 약 41.25에서 256으로 갱신했다. GUID와 local file ID가 유지되어 Scene 참조는 끊기지 않았다.

## 자동 검증

- EditMode: 16/16 통과
- PlayMode: 4/4 통과
- 임포트 분포: `VectorSprite` 57개, `TexturedSprite` 1개
- 임시 Gate B 렌더 도구와 생성된 `.meta`: 제거 완료
- Unity 실행 중 자동 변경된 `ProjectSettings.asset`의 define 한 줄: 원상 복구

증거 파일:

- `Docs/Phase3/Evidence/GateB/before.png`
- `Docs/Phase3/Evidence/GateB/before.json`
- `Docs/Phase3/Evidence/GateB/textured-sprite.png`
- `Docs/Phase3/Evidence/GateB/textured-sprite.json`
- `Docs/Phase3/Evidence/GateB/editmode.xml`
- `Docs/Phase3/Evidence/GateB/playmode.xml`

## 이번 Gate에서 하지 않은 일

- 나머지 SVG 57개의 임포트 타입 변경
- `Phase2VisualAssetSetup.cs`의 생성 정책 변경
- `SEED 1203` HUD 수정
- Windows 플레이어 빌드
- Web 빌드 또는 `2d_multitask_scratch_web` 폴더 쓰기
- 커밋, 푸시, 기존 Phase 2 변경 정리

## 검증 한계

사용자 입력 감지 보호 때문에 자동 조작으로 Unity Play Mode의 전체 `Main` 화면을 캡처하지는 않았다. 이번 결과는 실제 Unity 임포터와 동일한 uGUI 렌더 조건에서 1px 현상과 정상 크기를 수치로 재현하고, `Main.unity` 참조까지 확인한 Gate B 증거다. 11개 미니게임 전체 화면과 충돌 범위는 Gate C 이후 Play Mode 및 Windows 빌드에서 별도로 승인해야 한다.

## Gate B 시점의 Gate C 제안 범위

아래 제안은 이후 Gate C 승인으로 구현됐다. 실제 결과는 `GATE_C_RESULT.md`를 기준으로 한다.

Gate C 승인을 받으면 다음 순서로 진행한다.

1. `Phase2VisualAssetSetup.cs`의 `svgType: 0` 강제를 검증된 `TexturedSprite` 정책으로 교체한다.
2. 나머지 57개 SVG를 재임포트하면서 GUID, local file ID, Pivot, SpriteLibrary 참조를 전후 비교한다.
3. Base64 PNG를 포함한 `shoot-player.svg`, `shoot-target.svg`는 별도 호환성 검사를 한다.
4. 제품 HUD에서 Seed Text를 제거하고 RNG 시드와 FINAL 코드 `1203`의 의미를 분리한다.
5. EditMode/PlayMode와 실제 `Main` 화면을 검증한다.

Gate B 종료 시점에는 Gate C 승인 전까지 위 변경을 보류했다.
