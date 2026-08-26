# Multitask 1.0.0 릴리스 노트

- 날짜: 2026-08-26
- 플랫폼: itch.io HTML5 (WebGL)
- Unity: 6000.3.15f1

## 이 버전

네 개의 미니게임을 한 화면에 동시에 버티는 키보드 게임입니다. 매 판 조작 해석이 달라집니다.

itch 페이지 제목은 `Multitask`입니다. 임베드는 1280 × 720, 화면비 16:9 contain입니다. 창이 16:9가 아니면 레터박스가 생기고 게임 화면은 늘어나지 않습니다.

## 조작

- 이동: W A S D, 방향키
- 동작 A 기본: 오른쪽 Shift
- 동작 B 기본: Space
- 단계 시작: 그 판에 배정된 키 아무거나
- 설정에서 동작 A·B 물리 키를 바꿀 수 있습니다. WASD·방향키·Escape는 동작 키로 쓸 수 없습니다.

itch 페이지(iframe)에서는 오른쪽 Shift를 브라우저가 가로챌 수 있습니다. 안 먹으면 설정에서 동작 A를 다른 키로 바꾸세요.

전체 화면은 브라우저 또는 itch 버튼을 쓰세요. 웹 설정에는 창/해상도 항목이 없습니다.

## 알려진 문제

고대비는 캡처로만 확인했습니다. 메뉴 기본 버튼이 이미 밝아서, 고대비를 켜면 강조 `게임 시작`이 밝은 파랑으로 올라가 기본 버튼과 구분이 줄어듭니다. 알고리즘은 이 버전에서 바꾸지 않았습니다.

브라우저 콘솔에 아래 엔진/WebGL 안내가 나올 수 있습니다. 플레이를 막지 않습니다.

- `WebGL: INVALID_ENUM: getInternalformatParameter`
- URP `Hidden/CoreSRP/CoreCopy`, `Hidden/Universal/HDRDebugView` 미지원
- TMP Distance Field 폴백 셰이더 안내
- `JS_FileSystem_Sync` deprecation
- `Trying to get length of sound which is not loaded yet`

## 업로드

zip: `ValidationArtifacts/Phase8/multitask-1.0.0-webgl.zip`  
페이지 초안: `Docs/Phase8/ITCH_PAGE.md`  
업로드는 저장소 밖에서 사용자가 합니다.
