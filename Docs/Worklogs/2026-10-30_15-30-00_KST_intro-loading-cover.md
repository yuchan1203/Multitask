# 인트로 전 로딩 커버(1초)

## 요청
Play 직후 TitleScene이 잠깐 보이고 인트로 영상 앞 0.5초가 잘려 보임. 인트로 재생 전에 1초 정도 로딩 시간을 두자는 제안.

## 결정
- 새 `LoadingCover`(UI/Common): 모든 캔버스 위 검은 오버레이. `GameController.Awake`에서 즉시 생성해 TitleScene 로드 중 화면이 비치지 않게 함.
- `BeginIntro` → `PlayIntroAfterLoading`: 부팅 시작 후 `introLoadingSeconds`(기본 1초, 인스펙터 조절)가 지날 때까지 대기한 뒤 영상 재생 시작. 배치 모드는 대기 생략.
- 커버는 영상 첫 프레임 시작(음악 재생과 같은 시점), 영상 실패·종료, Esc 건너뛰기, 인트로 상태 이탈 시 제거.
- 기존 SettleFrames(부드러운 프레임 4개 대기)는 유지.

## 변경 파일
- `Assets/02.Scripts/Runtime/UI/Common/LoadingCover.cs`(+meta)
- `Assets/02.Scripts/Runtime/UI/Controllers/GameController.cs`

## 검증
- PlayMode 10개, UiPrefab EditMode 6개 통과.
- 깜빡임 소멸과 영상 앞부분 잘림 해소는 눈으로 확인하지 못함(사용자 확인 필요).

## 남은 위험
- 영상 앞부분 잘림 원인이 로딩 외에 음악 시계(ExternalTime) 쪽이면 1초 대기만으로 해결되지 않을 수 있음. 그 경우 인트로 음악 시작 시점과 `audioStartSeconds`를 조사해야 함.

## Git 상태
커밋하지 않음.
