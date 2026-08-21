# Phase 3 Gate C 결과: 전체 SVG와 Seed 정책

- 수행일: 2026-08-13 KST
- 선행 승인: Gate C 승인
- 상태: 구현 및 자동 검증 완료, Gate D 대기
- Windows 빌드: 수행하지 않음

## 결론

런타임 SVG 58개를 모두 uGUI와 호환되는 `TexturedSprite`로 전환했다. Unity `Main` Play 화면의 첫 조합에서 클릭 버튼, 격자 장애물, 들어가기 플레이어/보드, 균형 공·막대가 점이 아닌 의도된 크기로 표시됐다.

제품 HUD의 Seed Text 객체와 갱신 경로를 제거했다. 내부 결정성은 기본 시드 `1`로 유지하고, `1203`은 VERY HARD 성공 뒤 표시되는 FINAL 코드로만 남겼다.

## SVG 변경

- 대상: `Assets/Multitask/Sprites` 아래 SVG 58개
- 최종 분포: `TexturedSprite(1)` 58개, `VectorSprite(0)` 0개
- 포함 PNG 특수 자산 `shoot-player.svg`, `shoot-target.svg`: 정상 Sprite 생성
- SVG 원본 파일: 수정하지 않음
- 기존 GUID, Sprite local file ID, 정규화 Pivot: 58/58 보존
- `SpriteLibrary.asset`: 기존 참조 유지

`Phase2VisualAssetSetup.ApplyUiSvgImportPolicy()`는 다음을 자동 검사한다.

1. 대상 SVG가 정확히 58개인지 확인한다.
2. 변경 전 GUID, local ID, 정규화 Pivot을 기록한다.
3. 전체 자산을 `TexturedSprite`로 재임포트한다.
4. 변경 후 값이 하나라도 달라지면 예외로 중단한다.

`Import Preserved State Sprites`를 다시 실행해도 `VectorSprite`로 되돌아가지 않도록 기존 `ApplyScratchPivot()` 정책도 `TexturedSprite`로 변경했다.

## Seed와 FINAL 코드 분리

### 일반 세션

- `M3UiView.SeedText`: 제거
- `M3UiFactory`의 `Seed` Text 생성: 제거
- `M3GameController.UpdateHud()`의 `SEED {currentSeed}` 기록: 제거
- 코드 기본 시드: `1`
- `Main.unity` 직렬화 시드: `1`
- 같은 시드 재도전과 새 조합 시드 증가: 유지

### FINAL

- `DefaultFinalUnlockCode = "1203"`: 유지
- 숨겨진 FINAL 난이도 자산의 `legacyUnlockCode: 1203`: 유지
- VERY HARD 성공 결과에서만 코드 패널 표시: 기존 회귀 테스트 통과

## 검증

| 검사 | 결과 |
|---|---:|
| SVG 임포트/참조/Pivot 보존 실행 | 58/58 통과 |
| EditMode | 17/17 통과 |
| PlayMode | 4/4 통과 |
| 일반 Session HUD의 `SEED` 문자열 | 없음 |
| 일반 Session HUD의 `1203` 문자열 | 없음 |
| VERY HARD 성공의 `1203` 공개 | 통과 |
| 금지 입력 정적 검색 | `NO_FORBIDDEN_INPUT_HITS` |
| Web 폴더 파일 수 | 0 |

Test Runner 증거:

- `Docs/Phase3/Evidence/GateC/editmode.xml`
- `Docs/Phase3/Evidence/GateC/playmode.xml`

## 실제 Main 화면 확인

Unity 6000.3.15f1에서 `Assets/Multitask/Scenes/Main.unity`를 열고 Full HD Game 뷰로 Play Mode를 실행했다.

- 첫 조합에 표시된 클릭, 격자 피하기, 들어가기, 균형 Sprite가 정상 크기로 보였다.
- HUD에는 HP, 게임 단계와 준비 상태만 표시되고 `SEED 1203`은 보이지 않았다.
- Console 표시상 오류와 경고는 0이었다.
- Play Mode 종료 후 `Main` 씬을 열린 상태로 남겼다.

Computer Use의 오른쪽 Shift 별칭 하나가 지원되지 않아 실제 키 입력으로 안내 오버레이를 통과하는 감각은 이번 자동 조작에서 확정하지 않았다. 입력 코드 회귀와 PlayMode 테스트는 통과했지만, 실제 키보드 수동 승인은 Gate D에서 유지한다.

## 이번 Gate에서 하지 않은 일

- Windows 플레이어 빌드
- `2d_multitask_scratch_windows`의 기존 빌드 변경
- Web 빌드 또는 `2d_multitask_scratch_web` 쓰기
- 11개 가족 전체의 장시간 수동 플레이
- 커밋 또는 푸시

## Gate D 제안 범위

Gate D 승인을 받으면 다음 경로에만 Windows 검증 빌드를 만든다.

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows\Build\Phase3Validation
```

빌드 후 1280×720, 1600×900, 1920×1080 확인과 실제 오른쪽 Shift를 포함한 키보드 테스트를 수행한다. Web 폴더는 계속 사용자의 전용 영역으로 둔다.
