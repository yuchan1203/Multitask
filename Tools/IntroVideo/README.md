# 인트로(타이틀) 영상 생성기

원본 Multitask 인트로를 코드로 그려 영상으로 만든다. 값은 `variants/*.json`에만 있고, 파일을 복사해 값을 바꾸면 새 버전이 된다.

## 연출 순서 (박자 단위)

1. `MULTITASK`가 한 글자씩 등장 (`wordStartBeat`부터 `letterStepBeats` 간격)
2. 글자가 사라지고(`wordClearBeat`) 화살이 가로선(`horizontalStartBeat`→`horizontalEndBeat`), 세로선(`verticalStartBeat`→`verticalEndBeat`)을 그림
3. 네 칸이 `quadrantBeats`의 박자마다 채워짐(왼쪽 위, 오른쪽 위, 왼쪽 아래, 오른쪽 아래)
4. `titleBeat`에 제목(`title.layout`이 `split`이면 위 두 칸에 MULTI / TASK, `quadrant`면 `title.quadrant` 칸 하나에 `title.text`), `promptBeat`에 시작 안내(문구가 비면 없음), `endBeat`에 끝

박자는 `music.bpm`과 `music.firstBeatSeconds`(첫 박이 나오는 초)로 초로 바뀐다. 편집 프로그램에서 잰 시각을 그대로 쓰려면 같은 항목 이름의 `...Seconds`(예: `quadrantSeconds`, `titleSeconds`, `endSeconds`)를 넣는다. 초 값이 있으면 박자 값보다 우선한다. `hidden.wav` 앞부분을 분석한 값은 105.04 BPM, 첫 박 0.10초다(한 박 0.571초).

## 실행

```bash
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --out ValidationArtifacts/IntroDrafts/original.mp4
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --sheet --out ValidationArtifacts/IntroDrafts/original-sheet.png
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --frame 9.3 --out frame.png
```

- 필요: Python 3 + Pillow, ffmpeg(PATH 또는 BluePixel 도구 폴더). `.webm`으로 저장하면 VP8/Vorbis로 인코딩한다.
- `ValidationArtifacts/`는 Git에 올라가지 않는다. 확정한 영상만 프로젝트 에셋으로 옮긴다.
- `--scale 1.5`는 1280×720 기준 값을 그대로 두고 1920×1080으로 그린다. mp4는 BT.709로 변환·표기해 Unity·브라우저가 메뉴와 같은 색으로 보여 준다.

## 게임에 넣기 (현재 확정본 B3)

```bash
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/game_theme_v3.json --scale 1.5 --no-audio --out Assets/StreamingAssets/Intro/multitask-intro.mp4
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/game_theme_v3.json --scale 1.5 --export-menu Assets/Resources/UI/MainMenu
```

- 영상의 마지막 화면이 곧 메인 메뉴다. `--export-menu`는 같은 화면의 제목(`title.png`), 칸 글자(`label-*.png`, 변형의 `menuLabel.items`), 칸 색·선 굵기·위치(`layout.json`)를 내보낸다. 글자 PNG는 `MainMenuSpriteImporter`가 UI 스프라이트로 가져온다.
- 내보낸 뒤 Unity에서 `Multitask > UI > Rebuild Main Menu In Title Prefab`을 실행하면 TitleUI 프리팹의 메인 메뉴만 새로 만든다(다른 프리팹 수정은 유지).
- Unity가 영상을 재생 중(Play 일시정지 포함)이면 mp4를 덮어쓸 수 없다. Play를 끝낸 뒤 렌더링한다.
- mp4는 모든 프레임을 키프레임(`-g 1`)으로 만든다. 게임이 끊김 뒤 영상을 음악 위치로 옮길 때 그 이동이 바로 끝나야 하기 때문이다(약 2.6MB).

## 주요 값

| 묶음 | 값 | 설명 |
|---|---|---|
| 전체 | `size`, `fps`, `supersample`, `background` | 해상도, 프레임, 계단 현상 줄이는 배율, 배경색 |
| `fonts` | `file`, `variation` | 글꼴 파일과 굵기(가변 글꼴). Windows 글꼴 또는 프로젝트 상대 경로 |
| `word` | `letterAnim` | `pop`(바로), `bounce`(튀어나옴), `drop`(위에서 떨어짐), `fade` |
| `word` | `letterColors`, `clearAnim` | 글자별 색 순환, `scatter`(위아래로 흩어지며 사라짐) |
| `lines` | `width`, `color`, `ease` | 선 굵기·색, `smooth` 또는 `linear` |
| `arrow` | `shaftColor`, `headColor`, `fletchColor`, `trail`, `scale` | 화살 색과 잔상 |
| `quadrants` | `colors`, `anim`, `flashWhite` | 네 칸 색, `instant`/`grow`(교차점에서 커짐)/`wipe`(옆으로 닦아냄), 흰 번쩍임 |
| `title` | `anim`, `stroke`, `shadow` | `instant`/`slam`/`drop`/`fade`, 외곽선·그림자 |
| `title` | `layout`, `text`, `quadrant` | `split`(MULTI / TASK) 또는 `quadrant`(한 칸에 한 단어, 0 왼쪽 위 ~ 3 오른쪽 아래) |
| `menuLabel` | `size`, `color`, `shadow`, `items` | `--export-menu`로 내보낼 메뉴 글자(`id`, `text`, `quadrant`). 영상에는 그리지 않는다 |
| `prompt` | `text`, `blinkBeats` | 시작 안내 문구와 깜빡임 주기(박) |
| `music` | `fadeOutSeconds` | 영상 끝 음악 페이드 길이(기본 1초) |
| `shake`, `flash` | `beats`, `pixels`, `strength` | 지정 박자에 화면 흔들림·번쩍임 |
