# 작업 내역서: 타이머·바인딩 실패·클리어 효과음과 기존 SFX 점검

- 완료 시각: 2026-08-25 15:40:20 KST
- 작업자: Cursor Grok 4.6
- 요청: 시계/꺼짐/성공 효과음 3개 연결, 기존 효과음 사용 여부 점검
- 상태: 완료

## 결정

- 시계: 실행 중 단계의 남은 시간(다음 게임 등장 또는 판 종료)이 3초 이하일 때 0.6초 간격으로 최대 5번. 클립 길이는 1.00초라 재생이 약간 겹친다.
- 꺼짐: 설정에서 동작 키 바인딩이 거절될 때만. ESC 취소는 실패가 아니므로 재생하지 않음.
- 성공: 기존 `SessionSucceeded` → `PlayStageClear()` 경로에 `session-clear.mp3`를 연결. 예전 `stage-clear.wav`는 폴더에 남기되 슬롯에서 뺌.
- 파일명은 Unity 경로용 ASCII: `timer-warning.wav`, `bind-fail.wav`, `session-clear.mp3`.

## 변경 내용

- `Assets/Multitask/Audio/SFX/` 위 3파일 + meta
- `TimerWarningCue.cs`, `GameAudioService` 클립·재생·Tick
- `SessionFlowController` 스테이지 실행 중 타이머 경고
- `M3GameController` 바인딩 실패 시 `PlayBindFail`
- `Main.unity` 클립 참조, `stageClearClip` → session-clear
- `Docs/GAME_DESIGN_SPEC.md` 한 판 진행, `Docs/PROJECT_STRUCTURE.md`
- EditMode: 5틱 스케줄, AudioClip 27, 씬 15개 효과 슬롯 연결

## 검증

- 재컴파일 오류 0
- EditMode `TimerWarningCue_PlaysFiveTicksAcrossLastThreeSeconds` PASS
- EditMode `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants` PASS (클립 27, 경고/실패/클리어 연결)
- Play Mode에서 세 클립 로드·PlayOneShot. 길이 경고 1.00s, 실패 0.18s, 클리어 8.41s
- 콘솔 오류 없음
- MCP로 실제 청취는 불가. 인게임 3초 구간 5틱은 스케줄 테스트로 확인

## 기존 SFX 점검

연결됨: avoid spawn/hit, jump roll, target spawn/hit/player-hit, mission-success(단계 통과), session-clear(판 클리어), stage-fail, catalog, screen-transition, button-click(버튼·칸 이동), player-action(점프/쏘기/날기/양궁/연타)

폴더에만 있고 슬롯 없음: `spawn.wav`, `miss.wav`, `reward.wav`, `shoot.wav`, (이제) `stage-clear.wav`. 예전 일반 이름이며 역할별 클립이 이미 연결됨.

## 남은 위험과 다음 작업

- 클리어 MP3가 8.4초라 결과 화면에서 길게 남는다. 짧으면 잘라 달라고 요청하면 됨.
- 시계 1초 클립 × 0.6초 간격이라 겹침. 간격 조정이 필요하면 알려 달라.
- PlayMode 음악 회귀는 HTTP 동기가 도메인 리로드로 거절되어 이번엔 생략.

## Git

- 커밋하지 않음
