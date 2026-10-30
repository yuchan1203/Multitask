# 작업 내역서: 도감 화면 MP4 루프 재생 방식 검토

- 완료 시각: 2026-10-30 15:24:50 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: 난이도 선택·설정·도감 화면 개편 중, 도감을 미리 만든 이미지 대신 처음과 끝이 이어지는 MP4 루프 애니메이션으로 자동 재생하는 방식에 대한 의견
- 상태: 완료 (조사·의견만)

## 결정

- 사용자 결정은 아직 없음. 의견으로 "MP4 루프 채택, 단 아래 조건으로" 를 제안했다.
  - 키 이름·설명 문구는 영상에 굽지 않고 UI 텍스트로 겹친다(동작 A/B 키는 설정에서 바뀌고 `{ACTION_KEYS}` 치환을 이미 쓰고 있음).
  - 영상은 실제 게임 화면을 스크립트 입력으로 녹화하거나 `Tools/IntroVideo`처럼 코드로 렌더링해 재현 가능하게 만든다.
  - VideoPlayer 하나를 재사용하고 페이지마다 첫 프레임 포스터 이미지를 먼저 보여 준다(Prepare 지연 중 검은 화면 방지, 실패 시 대체).
  - 루프 이음매는 첫 프레임과 마지막 프레임을 같게 두지 말고(마지막 = 처음 직전 프레임) 조용한 순간에 둔다.
- 대안으로 미니게임 모듈을 봇 입력으로 실시간 구동하는 "데모 모드"를 언급했다(아트 변경 자동 반영, 대신 구현 비용 큼).

## 변경 내용

- 코드·에셋 변경 없음. 이 로그만 추가.

## 검증

- 근거로 읽은 파일: `Assets/02.Scripts/Runtime/UI/Menu/CatalogPresenter.cs`(현재 도감은 설명 텍스트만 표시), `Assets/02.Scripts/Runtime/Data/CatalogDefinition.cs`(11페이지, `RequiredPageCount`), `Assets/02.Scripts/Runtime/UI/Menu/IntroVideoPlayer.cs`(StreamingAssets URL 재생·WebGL 시작 시간 제한·오류 대체 패턴), `Tools/IntroVideo/README.md`(코드 렌더링 + BT.709 mp4 파이프라인), `Docs/GAME_DESIGN_SPEC.md` 웹 빌드 절.
- 빌드·테스트는 변경이 없어 실행하지 않음.

## 남은 위험과 다음 작업

- WebGL에서 `isLooping` 루프 지점에 브라우저별 짧은 끊김이 있을 수 있어 실제 웹 빌드로 확인 필요.
- 페이지 전환 시 Prepare 지연(수백 ms) 처리 방식은 시제품으로 측정 후 결정.
- 다음 작업: 한 페이지(예: 받기 게임) 시제품 영상과 재생기를 만들어 데스크톱·웹에서 이음매와 전환 지연 확인.

## Git

- 커밋 없음. 이 로그 파일만 작업 트리에 추가됨.
