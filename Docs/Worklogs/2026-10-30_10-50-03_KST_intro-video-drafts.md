# 작업 내역서: 인트로(썸네일) 영상 초안 3종

- 완료 시각: 2026-10-30 10:50:03 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 원본 썸네일(인트로)을 코드로 만든 영상 초안 몇 가지. 마음에 드는 쪽을 디벨롭해 Unity에 적용. 푸시는 썸네일 작업 후 한 번에.
- 상태: 초안 완료, 사용자 선택 대기

## 결정

- 자료(`C:\Users\hwang\Desktop\Multitask 썸네일\1~7.png`) 확인: MULTITASK 한 글자씩 → 화살이 가로선·세로선을 그림 → 빨·노·초·민트 사분면 → MULTI/TASK + PRESS ANY KEY TO START. 원본은 4:3, 이식판은 16:9(1280×720)로 맞춤.
- 방식: 팀 프로젝트 사례처럼 코드로 영상을 렌더링(Python + Pillow, ffmpeg 인코딩). 변형은 JSON 설정 파일로.
- 음악: `hidden.wav`(ADPCM, 22050Hz, 238초) 앞 40초를 ffmpeg로 PCM 변환해 온셋 분석 → 약 105.04 BPM, 첫 박 0.10초, 8분음 간격 0.286초. 9초 부근 에너지 상승. 박자 배치: 글자 0~4박(8분음마다), 선 6~10박, 사분면 12·13·14·15박, 타이틀 16박(≈9.24초), 끝 22박(≈12.67초).
- 글꼴: 저장소의 Oswald(ThirdParty)는 이 PC에서 LFS 포인터라 쓸 수 없어 Windows 글꼴(Noto Sans KR, Bahnschrift)을 사용.
- 화살은 원본 스크린샷의 색(주황 몸통, 파란 촉, 연한 파란 깃)을 따라 도형으로 그림.

## 변경 내용

- `Tools/IntroVideo/render_intro.py`: 렌더러(영상, 정지 프레임, 접촉 시트).
- `Tools/IntroVideo/variants/original.json`(A 원본 재현), `game_theme.json`(B 게임 메뉴 톤), `neon.json`(C 어두운 네온).
- `Tools/IntroVideo/README.md`.
- 산출물(Git 제외): `ValidationArtifacts/IntroDrafts/{original,game_theme,neon}.mp4`와 `-sheet.png`.

## 검증

- 세 영상 모두 h264 1280×720 30fps + AAC, 12.67초, 380프레임.
- 접촉 시트로 단계별 장면 확인. 글자 간격 버그(좁은 글자 I 위치) 발견 후 수정해 재렌더.
- Unity 코드 변경 없음(테스트 미실행).

## 남은 위험과 다음 작업

- 박자 정렬은 자동 분석 값이라 귀로 들어 보고 `firstBeatSeconds`·박 배치를 미세 조정할 수 있다.
- Unity 적용(첫 부팅 재생, ESC 건너뛰기, WebGL은 VideoClip 대신 StreamingAssets URL 재생 필요)은 초안 선택 후.
- 원본 빨강(#FF6666)은 인트로 화면이라 SPEC §15(미니게임 슬롯 색 규칙) 대상은 아니지만, 적용 시 SPEC에 인트로 색을 명시하는 것이 좋다.

## Git

- 로컬 커밋만. 푸시는 썸네일 작업 완료 후 한 번에(사용자 지시).
