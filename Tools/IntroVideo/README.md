# 인트로(타이틀) 영상 생성기

원본 Multitask 인트로를 코드로 그려 영상으로 만든다. 값은 `variants/*.json`에만 있고, 파일을 복사해 값을 바꾸면 새 버전이 된다.

## 연출 순서 (박자 단위)

1. `MULTITASK`가 한 글자씩 등장 (`wordStartBeat`부터 `letterStepBeats` 간격)
2. 글자가 사라지고(`wordClearBeat`) 화살이 가로선(`horizontalStartBeat`→`horizontalEndBeat`), 세로선(`verticalStartBeat`→`verticalEndBeat`)을 그림
3. 네 칸이 `quadrantBeats`의 박자마다 채워짐(왼쪽 위, 오른쪽 위, 왼쪽 아래, 오른쪽 아래)
4. `titleBeat`에 MULTI / TASK, `promptBeat`에 시작 안내, `endBeat`에 끝

박자는 `music.bpm`과 `music.firstBeatSeconds`(첫 박이 나오는 초)로 초로 바뀐다. 편집 프로그램에서 잰 시각을 그대로 쓰려면 같은 항목 이름의 `...Seconds`(예: `quadrantSeconds`, `titleSeconds`, `endSeconds`)를 넣는다. 초 값이 있으면 박자 값보다 우선한다. `hidden.wav` 앞부분을 분석한 값은 105.04 BPM, 첫 박 0.10초다(한 박 0.571초).

## 실행

```bash
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --out ValidationArtifacts/IntroDrafts/original.mp4
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --sheet --out ValidationArtifacts/IntroDrafts/original-sheet.png
python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --frame 9.3 --out frame.png
```

- 필요: Python 3 + Pillow, ffmpeg(PATH 또는 BluePixel 도구 폴더). `.webm`으로 저장하면 VP8/Vorbis로 인코딩한다.
- `ValidationArtifacts/`는 Git에 올라가지 않는다. 확정한 영상만 프로젝트 에셋으로 옮긴다.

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
| `prompt` | `text`, `blinkBeats` | 시작 안내 문구와 깜빡임 주기(박) |
| `music` | `fadeOutSeconds` | 영상 끝 음악 페이드 길이(기본 1초) |
| `shake`, `flash` | `beats`, `pixels`, `strength` | 지정 박자에 화면 흔들림·번쩍임 |
