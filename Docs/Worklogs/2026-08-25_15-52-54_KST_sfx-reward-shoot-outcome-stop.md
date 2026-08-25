# 작업 내역서: 받기/쏘기 SFX, 타이머 1회, 클리어·실패 즉시 중지

- 완료 시각: 2026-08-25 15:52:54 KST
- 작업자: Cursor Grok 4.6
- 요청: reward는 받기 수집, shoot은 레이저, 타이머는 3초 전 1회, 클리어/실패음은 화면 전환 시 즉시 중지
- 상태: 완료

## 결정

- `reward.wav` → 받기 음식 수집. 기존 `target-object-hit`는 양궁·들어가기 등에 유지.
- `shoot.wav` → 운석 쏘기 레이저 발사. 점프/날기/양궁 동작음은 `player-action` 유지.
- 타이머는 단계마다 남은 시간 3초 이하에서 한 번만.
- 클리어·실패는 전용 AudioSource로 Play. 결과 화면(Success/Failure)을 떠나면 Stop.

## 변경 내용

- `CatchMinigameModule.PlayCatchReward`, `ShootMinigameModule.PlayShootLaser`
- `GameAudioService` 클립·outcome 소스·`StopOutcome`
- `TimerWarningCue` 1회 창
- `Main.unity` catchReward/shootLaser 연결
- `GAME_DESIGN_SPEC.md`, `PROJECT_STRUCTURE.md`
- EditMode: 타이머 1회, AssignedEffectCount 17, reward/shoot 연결

## 검증

- 재컴파일 오류 0
- EditMode `TimerWarningCue_PlaysOnceWhenThreeSecondsRemain` PASS
- EditMode `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants` PASS
- Play Mode: reward/shoot 연결, PlayStageClear/Fail 후 StopOutcome 즉시 정지. 콘솔 오류 없음

## 남은 위험과 다음 작업

- 폴더에 `spawn.wav`, `miss.wav`, `stage-clear.wav`는 여전히 슬롯 없음.
- 클리어 MP3가 길어도 메뉴/재도전으로 나가면 끊긴다.

## Git

- 커밋하지 않음
