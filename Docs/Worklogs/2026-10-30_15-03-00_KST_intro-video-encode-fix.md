# 인트로 영상 인코딩 경고 수정

## 요청
Unity 실행 시 인트로 mp4에서 나는 두 경고(타임스탬프 skew, Color primaries 0)의 원인 해석과 인코딩 수정·확인.

## 결정
- 기존 `StreamingAssets/Intro/multitask-intro.mp4`를 ffprobe로 확인: High 프로파일(has_b_frames=2), color_space=bt709만 있고 primaries/transfer는 unknown.
- `Tools/IntroVideo/render_intro.py`: `setparams`로 프레임에 bt709 태그를 직접 찍고, `-profile:v baseline -level 4.2 -bf 0` 추가.
- 새 영상은 `ValidationArtifacts/IntroDrafts/multitask-intro-baseline.mp4`에만 렌더링. `StreamingAssets` 영상은 덮어쓰지 않음.

## 변경 파일
- `Tools/IntroVideo/render_intro.py`

## 검증
- 새 파일 ffprobe: Constrained Baseline, has_b_frames=0, space/primaries/transfer 모두 bt709, range tv, 1920x1080, 258프레임 8.6초, 163KB(기존 125KB).
- Unity에서 실제로 경고가 사라지는지는 미확인(영상 교체 전).

## 남은 위험
- 영상 교체 후 Unity 재생에서 경고 소멸·색·음악 싱크 확인 필요.

## Git 상태
커밋하지 않음.
