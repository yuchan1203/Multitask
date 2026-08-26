# itch.io 페이지 초안

- 기준: `Docs/GAME_DESIGN_SPEC.md`
- 버전: `1.0.0`
- 업로드 파일: `ValidationArtifacts/Phase8/multitask-1.0.0-webgl.zip` (약 40.7 MB, Git 제외)
- 업로드는 사용자가 한다. 에이전트는 itch에 로그인하지 않는다.

아래 칸을 itch 프로젝트 편집 화면에 그대로 옮긴다.

---

## 프로젝트 메타

| itch 칸 | 값 |
|---|---|
| Title | `Multitask` |
| Classification | Games |
| Kind of project | HTML |
| Release status | Released |
| Pricing | Free |
| Visibility | 사용자가 정함 (Draft → Public) |

태그 제안: `unity`, `webgl`, `keyboard`, `arcade`, `multitasking`, `korean`

---

## HTML 임베드

| itch 칸 | 값 |
|---|---|
| This file will be played in the browser | 켜기 |
| Embed in page | 켜기 |
| Viewport width | `1280` |
| Viewport height | `720` |
| Automatically start on page load | 사용자 선택. 첫 공개는 꺼 두고 클릭 후 시작해도 된다 |
| Enable SharedArrayBuffer support (COOP/COEP) | **끄기**. 이 빌드는 WebGL Threads를 쓰지 않는다 |
| Fullscreen button | **켜기**. 전체 화면은 itch·브라우저가 담당한다. 게임이 `SetFullscreen`을 부르지 않는다 |

zip을 풀었을 때 **루트에 `index.html`**이 있어야 한다. 지금 zip은 그 구조다.

```text
index.html
favicon.ico
Build/web.data
Build/web.framework.js
Build/web.loader.js
Build/web.wasm
```

---

## Short description / tagline

네 개의 규칙을 동시에 버텨 보세요.

---

## Description (본문)

```text
네 개의 미니게임을 한 화면에 동시에 버팁니다. 매 판 조작 해석이 달라져서, 이전 판의 손가락 기억만으로는 통과하기 어렵습니다.

키보드 전용입니다. 마우스·터치·게임패드는 쓰지 않습니다.

조작
- 이동: W A S D, 방향키
- 동작 A 기본: 오른쪽 Shift
- 동작 B 기본: Space
- 단계 시작: 그 판에 배정된 키 아무거나
- 설정에서 동작 A·B 물리 키를 바꿀 수 있습니다. WASD·방향키·Escape는 동작 키로 쓸 수 없습니다.

itch 페이지(iframe)에서는 오른쪽 Shift를 브라우저가 가로챌 수 있습니다. 안 먹으면 설정에서 동작 A를 다른 키로 바꾸세요.

화면
- 임베드 크기 1280 × 720
- 화면비 16:9. 창이 다르면 레터박스가 생기고, 게임 화면은 늘어나지 않습니다
- 전체 화면은 브라우저·itch 버튼을 쓰세요. 게임 설정에는 창/해상도 항목이 없습니다

진행은 계정 코드로 옮길 수 있습니다. 설정에서 복사·붙여넣기·적용을 합니다.
```

---

## Instructions (조작 칸이 따로 있으면)

```text
W A S D와 방향키로 이동합니다.
동작 A는 기본 오른쪽 Shift, 동작 B는 기본 Space입니다. 설정에서 바꿀 수 있습니다.
단계가 안내를 보여 주면, 그 판에 배정된 키 중 하나로 시작합니다.
오른쪽 Shift가 안 먹으면 설정에서 동작 A를 다른 키로 바꾸세요.
전체 화면은 itch 또는 브라우저 기능을 사용하세요.
```

---

## 업로드 절차 (사용자)

1. itch에서 새 프로젝트 또는 기존 초안을 연다.
2. Title을 `Multitask`로 둔다. Kind of project는 HTML.
3. Uploads에 `multitask-1.0.0-webgl.zip`을 올린다. “This file will be played in the browser”를 켠다.
4. Embed 크기를 1280 × 720으로 맞춘다. SharedArrayBuffer는 끈다. Fullscreen 버튼은 켠다.
5. 위 본문·조작 문구를 붙여 넣는다.
6. Draft로 한 번 열어 로드·16:9·설정의 화면 항목 없음을 확인한 뒤 Public으로 바꾼다.
