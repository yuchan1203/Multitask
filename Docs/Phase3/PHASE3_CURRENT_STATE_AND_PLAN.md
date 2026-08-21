# Phase 3 현재 상황과 구현 기획서

- 기준 시각: 2026-08-13 KST
- 문서 상태: Gate D 자동 재검증 및 Phase 3 완료 판정 반영
- 코드 수정 상태: SVG, Seed, Web 폰트·레이아웃, 자동 검증 구현 완료
- 제품 승인 상태: Gate E 클로즈(2026-08-21). Phase 3 종료. 후속은 Phase 4.

## 1. 이번 Phase의 사용자 결정

1. 이번 채팅에서 수행하는 작업을 `Phase 3`로 부른다.
2. 코드를 본격적으로 수정하기 전에 현황 파악과 기획서를 먼저 작성한다.
3. 사용자가 직접 프로젝트를 살펴보고 작업에 참여한다.
4. GPT가 만드는 테스트용 Windows 빌드는 `2d_multitask_scratch_windows`에만 둔다.
5. `2d_multitask_scratch_web`은 사용자가 작업·빌드·배포할 때 사용하며 GPT가 건드리지 않는다.
6. 기존 작업을 한 번에 재구성하거나 삭제하지 않고, 이해 가능한 문서와 검증 단위로 나누어 진행한다.

## 2. 결론 요약

| 항목 | 현재 판단 | 확신도 | 다음 확인 |
|---|---|---:|---|
| Sprite가 점처럼 보임 | `VectorSprite` 임포트가 주원인. 대표 자산은 `TexturedSprite`에서 정상 복구 | 확정 | 전체 SVG 적용 전 특수 자산 호환성 검사 |
| Canvas 전체 스케일 오류 | 주원인이 아님 | 높음 | 같은 Canvas의 절차형 게이지가 정상 크기인지 재확인 |
| `SEED 1203` 노출 | `UpdateHud()`가 무작위 세션 시드를 제품 HUD에 직접 기록 | 확정 | 없음 |
| 숫자 `1203`의 중복 의미 | FINAL 해제 코드와 RNG 초기 시드가 같은 값으로 설정됨 | 확정 | 두 의미를 분리할 정책 적용 |
| 테스트 빌드 위치 | Windows 전용 외부 폴더로 고정해야 함 | 확정 | 첫 Phase 3 빌드 때 실제 출력 경로 확인 |

## 3. 스크린샷에서 확인한 현상

- 네 패널과 텍스트, HP 바, 시간, 세로 연타 게이지는 정상적인 화면 크기로 그려진다.
- 받기·쏘기 등 Sprite를 사용하는 오브젝트는 완전히 사라지지 않고 점이나 가는 선으로 남는다.
- 연타 패널에서도 Sprite 버튼은 점에 가깝지만 Sprite를 사용하지 않는 절차형 세로 게이지는 정상 크기다.
- 이 차이는 해상도나 Canvas 전체가 동일 비율로 축소된 현상과 맞지 않는다.
- HUD 중앙 아래에 `SEED 1203`이 플레이 정보처럼 노출된다.

## 4. SVG 축소 표시의 근거

### 4.1 런타임이 요구하는 크기

`Assets/Multitask/Runtime/UI/M3UiFactory.cs`는 1920×1080 기준 `CanvasScaler`를 만들고 1280×720에서 약 0.667 배로 축소한다. `M3GameController.cs`가 요구하는 대표 RectTransform 크기는 다음과 같다.

| 오브젝트 | 코드상 크기 | 1280×720에서 예상되는 대략적 화면 크기 |
|---|---:|---:|
| 클릭 버튼 | 118×118 | 약 79×79px |
| 받기 플레이어 | 76×48 | 약 51×32px |
| 쏘기 플레이어 | 58×58 | 약 39×39px |
| 쏘기 탄 | 12×42 | 약 8×28px |
| 들어가기 플레이어 | 42×42 | 약 28×28px |

따라서 일반적인 Canvas 스케일만으로 이 오브젝트들이 1px이 될 수 없다.

### 4.2 임포터 상태

- `Assets/Multitask/Sprites` 아래 SVG 메타는 총 58개다.
- Gate B 전에는 58개 모두 `svgType: 0`, `svgPixelsPerUnit: 100`이었다. Gate C 이후 58개 모두 `svgType: 1`이며 GUID, local file ID, Pivot이 보존됐다.
- 설치된 Unity `6000.3.15f1`의 `Unity.VectorGraphics.Editor.SVGType` 실제 enum 값은 다음과 같다.

```text
VectorSprite = 0
TexturedSprite = 1
Texture2D = 2
VectorImage = 3
UISVGImage = 4
```

- 같은 Unity 설치본의 API 문서는 `UISVGImage`를 “UI Canvas 마스킹 시스템과 호환되는 테셀레이션 Sprite”로 설명한다.
- 반면 현재 `Assets/Multitask/Editor/Phase2VisualAssetSetup.cs`의 `ApplyScratchPivot()`는 `m_SvgType`을 숫자 `0`으로 강제한다.

### 4.3 증상과 수치의 일치

월드용 Vector Sprite의 100 PPU를 그대로 적용하면 41px 클릭 버튼은 약 0.41 Unity 단위, 39px 받기 플레이어는 약 0.39 Unity 단위다. UI Canvas에서 이것이 화면 단위처럼 취급될 경우 두 자산 모두 한 픽셀 미만에서 래스터화될 수 있다. 첨부 화면의 “보이지 않는 것이 아니라 한 점이나 선으로 보이는” 현상과 일치한다.

### 4.4 아직 닫지 않은 보조 위험

- `shoot-player.svg`와 `shoot-target.svg`는 SVG 내부에 Base64 PNG `<image>`를 포함한다. UI 임포트 타입을 바로잡아도 이 두 파일은 별도 호환성 검사가 필요하다.
- Custom Pivot은 원본 Scratch 회전 중심을 보존하기 위해 적용되었다. 임포트 타입 변경 중 GUID와 Pivot 값을 유지해야 한다.
- 현재 충돌 판정은 RectTransform 크기를 사용한다. 시각 Sprite만 작고 판정 사각형은 큰 상태라면 보이지 않는 충돌이 발생할 수 있으므로 시각과 판정을 함께 확인해야 한다.
- 자동 테스트는 Sprite 참조 개수와 모듈 생성은 확인하지만, 실제 픽셀 점유 크기는 확인하지 않는다.

## 5. `SEED 1203`이 노출되는 이유

Gate C 이전에는 다음 세 경로가 직접 연결되어 있었다.

1. `Assets/Multitask/Runtime/UI/M3GameController.cs`의 `initialSeed` 기본값이 `1203`이었다.
2. `Assets/Multitask/Scenes/Main.unity`에도 `initialSeed: 1203`이 직렬화되어 있었다.
3. `M3GameController.UpdateHud()`가 `View.SeedText.text = $"SEED {currentSeed}"`를 매번 실행했다.

현재는 Seed Text 생성·갱신 경로를 제거했고 코드와 Scene 기본 시드를 `1`로 분리했다. `1203`은 FINAL 코드 경로에만 남아 있다.

별도로 `1203`은 다음 FINAL 진행 규칙에도 쓰인다.

- `DefaultFinalUnlockCode = "1203"`
- `Assets/Multitask/Data/Difficulties/06_최종.asset`의 `legacyUnlockCode: 1203`
- VERY HARD 성공 때만 공개하는 결과 카드

즉 하나의 숫자가 “숨겨진 제품 코드”와 “재현용 내부 RNG 시드” 두 역할을 동시에 맡고, 내부 시드용 Text가 제품 HUD에 남아 혼란을 만든 상태다.

### Phase 3 정책

- 플레이 HUD에는 `SEED`를 표시하지 않는다.
- 재현용 시드는 내부 세션 값과 자동 테스트/개발 로그에서만 유지한다.
- 개발 빌드에서 시드를 볼 필요가 생기면 기본 HUD가 아니라 명시적인 진단 옵션으로 분리한다.
- RNG 초기값은 FINAL 해제 코드와 의미를 분리한다. 구체 값은 대표 UI 수정과 함께 테스트가 깨지지 않는 중립값으로 정한다.
- 숫자 `1203`은 VERY HARD 성공 결과와 FINAL 해제 흐름에서만 플레이어에게 노출한다.

## 6. 현재 저장소와 폴더 상태

### Git

- 브랜치: `main`
- HEAD: `bb93538` (`docs: record preservation baseline completion`)
- 로컬 `origin/main` 참조: `e8c95f5`
- 기존 미커밋 tracked 변경: 26개 파일, 약 +990/-169줄
- 기존 untracked 항목: Editor 도구, PreservedStates, Worklog 등 8개 상태 항목
- Phase 3에서는 이 변경을 되돌리거나 정규화하지 않는다.
- 커밋, 푸시, 브랜치 생성은 이번 기획 단계 범위가 아니다.

### 실행 구조

```text
C:\Users\USER\Desktop\Unity\01. Unity_Project_Files\2d_multitask_scratch\
└─ 2d_multitask_scratch\                 실제 Git/Unity 프로젝트
   ├─ Assets\Multitask\                  게임 코드와 자산
   ├─ Docs\Phase3\                       이번 Phase 문서
   ├─ Packages\
   └─ ProjectSettings\

C:\Users\USER\Desktop\임시 multitask 자료\
└─ Scratch 원본 자료                     읽기 전용 비교 근거

C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\
├─ 2d_multitask_scratch_windows\          Windows 테스트 빌드 영역
│  ├─ 2d_multitask_scratch.exe             Gate D에서 확인한 사용자 최신 빌드
│  └─ 2d_multitask_scratch_Data\           EXE와 함께 보존할 런타임 데이터
└─ 2d_multitask_scratch_web_development\  Gate D에서 확인한 사용자 Web Development 빌드
```

Gate D 기준 Windows 빌드는 191개 파일, 약 150.4MB이고 Web 빌드는 19개 파일, 약 95.6MB다. 두 폴더 모두 사용자가 만든 결과물이며 이번 검증에서는 수정하지 않았다. 최초 기획의 `2d_multitask_scratch_web`과 실제 출력 폴더 `2d_multitask_scratch_web_development`를 구분한다.

## 7. Phase 3 목표와 비목표

### 목표

1. 모든 실제 게임 Sprite가 설계된 RectTransform 크기로 보이게 한다.
2. Custom Pivot, GUID, SpriteLibrary 참조, 충돌 판정을 보존한다.
3. `SEED 1203`을 제품 HUD에서 제거하고 내부 재현성과 FINAL 코드를 분리한다.
4. 사용자가 직접 비교할 수 있는 Windows 검증 빌드와 체크리스트를 제공한다.
5. Windows 테스트와 Web 작업 영역을 물리적으로 분리한다.

### 비목표

- 이번 기획 단계에서 코드, 씬, Sprite 메타를 수정하지 않는다.
- Phase 3 첫 수정 묶음에서 미니게임 규칙, 난이도, 입력 체계, BGM을 재설계하지 않는다.
- `2d_multitask_scratch_web`에서 빌드하거나 배포하지 않는다.
- 기존 Phase 2 변경을 삭제·이동·커밋하지 않는다.
- 짧은 자동 테스트만으로 원본 시각/플레이 감각 승인을 선언하지 않는다.

## 8. 구현 패키지

### P3-0. 기준선 고정

- 현재 스크린샷, Git 상태, SVG 58개의 임포트 타입, 대표 RectTransform 수치를 증거로 남긴다.
- 기존 Phase 2 변경과 Phase 3 변경을 파일 목록에서 구분한다.
- 대상 파일을 수정하기 전 Unity Editor가 Play Mode가 아닌지 확인한다.

완료 조건: 변경 전 상태를 다시 재현할 수 있고 사용자 작업 파일을 건드리지 않는다.

### P3-1. 대표 SVG A/B 검증 — 완료

- `click-button.svg` 한 개를 대표로 선택한다. 정상 절차형 게이지와 같은 패널에 있어 전후 비교가 쉽기 때문이다.
- `VectorSprite(0)` 상태의 화면 점유 크기를 기록한다.
- `UISVGImage(4)`는 기존 `UnityEngine.UI.Image` 경로에서 Sprite를 생성하지 못해 채택하지 않았다.
- `TexturedSprite(1)`는 GUID, local file ID, Pivot을 보존하면서 1×1px을 78×78px로 복구했다.
- 측정값과 자동 테스트는 `GATE_B_RESULT.md`에 기록했다.

중단 조건: Sprite가 여전히 점처럼 보이거나 Shader/Mask 오류가 나면 전체 58개를 바꾸지 않고 P3-1B 대안 평가로 이동한다.

### P3-1B. 대안 경로

우선순위는 다음과 같다.

1. 검증된 `TexturedSprite`를 기본 경로로 사용한다.
2. Base64 PNG를 포함한 특수 SVG는 별도 호환성 검사를 거친다.
3. 마지막 수단으로 호환되지 않는 자산만 런타임용 고해상도 PNG를 생성하되 SVG 원본은 보존한다.

Base64 PNG가 포함된 쏘기 자산은 다른 순수 벡터 자산과 별도 판정을 허용한다. 전체 자산을 한 가지 방식으로 억지로 통일하지 않는다.

### P3-2. 전체 SVG 임포트 정책 수정 — 완료

- 대표 A/B가 통과하면 58개 SVG의 생성 타입을 UI Canvas용으로 맞춘다.
- `Phase2VisualAssetSetup`의 숫자 `0` 강제를 제거하고 의미가 드러나는 enum 또는 검증된 상수로 바꾼다.
- 신규/재임포트 자산도 같은 정책을 따르도록 Editor 검증을 추가한다.
- GUID, SpriteID, Custom Pivot, `SpriteLibrary.asset` 참조를 전후 비교한다.
- 11개 가족의 기본/피격/경고/성공 상태를 모두 한 번 이상 표시한다.

완료 조건: 58/58 임포트 정책 검사가 통과하고, 실제 Play 화면에서 역할별 Sprite가 점이 아닌 의도 크기로 보인다.

결과: 58/58 `TexturedSprite`, GUID/local ID/Pivot 보존 검사와 첫 `Main` 조합 화면 확인을 통과했다. 11개 가족 전체 수동 확인은 Gate D에 남긴다.

### P3-3. 시드와 FINAL 코드 분리 — 완료

- `SeedText`의 제품 HUD 생성 또는 갱신을 제거한다.
- 필요하면 개발 전용 진단 옵션을 별도 bool과 개발 빌드 조건으로 만든다. 기본값은 꺼짐이다.
- `initialSeed`의 제품 기본값을 FINAL 코드와 분리한다.
- 같은 시드 재도전, 새 조합 시드 증가 규칙은 유지한다.
- VERY HARD 성공 이외의 화면에서 `1203`이 노출되지 않는 회귀 테스트를 추가한다.

완료 조건: 일반 플레이 HUD에 `SEED`가 없고, FINAL 해제/공개 규칙과 재현 가능한 재도전은 그대로 동작한다.

결과: Session HUD의 Seed 객체를 제거하고 기본 시드를 `1`로 바꿨다. PlayMode에서 일반 HUD 미노출, 새 조합 증가, VERY HARD 성공의 `1203` 공개가 모두 통과했다.

### P3-4. 자동 검증과 Windows 빌드

- Unity `6000.3.15f1` 배치 모드로 EditMode와 PlayMode를 실행한다.
- 외부 `dotnet build`는 사용하지 않는다.
- 테스트 결과 XML, Editor 로그, Sprite 임포트 검사 결과를 `Docs/Phase3/Evidence`에 정리한다.
- Windows 플레이어는 다음 위치에 만든다.

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows\Build\Phase3Validation\Multitask.exe
```

- 실행에는 EXE뿐 아니라 같은 폴더의 `_Data`, DLL, 런타임 파일 전체가 필요하다.
- `2d_multitask_scratch_web`에는 어떤 파일도 생성하지 않는다.

완료 조건: 빌드 성공, 15초 기동 오류 0, 1280×720 대표 스크린샷에서 Sprite 가독성 확인.

Gate D 재검증 결과: 사용자가 제공한 BMJUA 정적 TMP 폰트와 필요한 셰이더를 내장하고 UI를 TMP로 통일했다. 새 임시 Windows/WebGL 빌드는 `ValidationArtifacts`에만 생성했다. Unity 20/20 EditMode, 4/4 PlayMode, Windows 자체 검증, Web 브라우저 실제 `ShiftRight`와 자체 검증이 모두 통과했다. 자세한 내용은 `GATE_D_REVALIDATION_RESULT.md`에 있다.

### P3-5. 사용자 공동 승인

- 1280×720, 1600×900, 1920×1080의 창 모드에서 확인한다.
- 받기·쏘기·연타·들어가기와 나머지 7개 가족을 모두 확인한다.
- Sprite 외형과 실제 충돌 범위가 맞는지 확인한다.
- `SEED`가 보이지 않고 VERY HARD 성공에서만 `1203` 카드가 보이는지 확인한다.
- 실제 키보드로 WASD, 방향키, 오른쪽 Shift 동시 입력을 확인한다.
- 반복 재시도/새 조합을 포함해 10분 실행한다.

완료 조건: 사용자가 `USER_HANDOFF.md` 체크리스트에 승인 또는 구체 수정 요청을 남긴다.

## 9. 검증 행렬

| 검사 | 자동 | Play Mode | Windows 빌드 | 사용자 |
|---|:---:|:---:|:---:|:---:|
| SVG 58개 임포트 타입 | O |  |  |  |
| GUID/Pivot/SpriteLibrary 보존 | O | O |  |  |
| 대표 RectTransform과 실제 표시 크기 | 보조 | O | O | O |
| 11개 가족 상태 Sprite | 보조 | O | O | O |
| 충돌 범위와 외형 일치 | O | O | O | O |
| HUD `SEED` 미노출 | O | O | O | O |
| VERY HARD 성공의 `1203` 공개 | O | O | O | O |
| 같은 시드 재도전/새 시드 조합 | O | O | O | O |
| 세 해상도 가독성 |  | O | O | O |
| 실제 키 롤오버와 10분 안정성 |  |  |  | O |

자동 테스트는 “보인다”를 대신하지 않는다. 최종 완료에는 Windows 플레이어 스크린샷과 사용자의 실제 화면 확인이 필요하다.

## 10. 사용자 참여 게이트

1. Gate A: 이 기획서 검토와 수정 의견 — 승인 완료
2. Gate B: `click-button.svg` 한 개의 전/후 화면 비교 — 검증 완료
3. Gate C: 전체 SVG 및 Seed 정책 적용 결과 검토 — 구현 및 자동 검증 완료
4. Gate D: Windows/Web 빌드 자동 교차 검증 — 재검증 통과
5. Gate E: 실제 키보드 롤오버 및 최종 플레이 감각 사용자 승인 — **클로즈(2026-08-21)**

Gate E 클로즈 기록: `GATE_E_CLOSE.md`.

## 11. 완료 정의

Phase 3의 첫 시각 수정 묶음은 다음이 모두 충족되어야 완료다.

- [x] SVG 기반 오브젝트가 점/가는 선이 아닌 의도 크기로 보인다.
- [x] 11개 가족의 핵심 상태를 자동 PlayMode 카탈로그 검사와 빌드 런타임으로 확인한다.
- [x] 원본 Pivot과 참조가 유지된다.
- [x] 보이는 외형과 충돌 사각형이 일치한다.
- [x] 일반 HUD에서 `SEED`가 사라진다.
- [x] `1203`은 승인된 FINAL 흐름에서만 보인다.
- [x] EditMode/PlayMode/Windows/WebGL 검사가 통과한다.
- [x] 임시 테스트 빌드는 `ValidationArtifacts`에 있고 사용자 Windows/Web 폴더는 변경되지 않는다.
- [x] 사용자가 Gate E를 승인했다(`GATE_E_CLOSE.md`).
