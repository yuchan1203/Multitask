# 작업 내역서: main 푸시 후 CI PlayMode 시간 초과 수정

- 완료 시각: 2026-10-30 09:50:03 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: main에 푸시하고 CI 테스트 통과를 확인한 뒤 개선 작업 이어가기
- 상태: 수정 푸시, CI 재실행 결과 대기

## 결정

- 사용자 지시로 `0bfdd6c..4fbe3d0`을 origin/main에 푸시(사용자 커밋 `b802909`, `4fbe3d0` 포함).
- CI 실행 40980634272: EditMode 137/137 통과(원격 LFS 음원 정상), PlayMode 6/9 실패. 실패 3건 모두 `PlayModeBoot.Wait`의 "Content scene did not finish loading".
- 원인: 대기 한도가 600 **프레임**이었다. 헤드리스 CI는 프레임 제한이 없어 1~4초 만에 600프레임이 지나 Additive 씬 로드가 끝나기 전에 실패했다. 로컬은 프레임이 느려 통과했다.
- 수정: 실제 시간 60초 한도(`Time.realtimeSinceStartup`)로 변경. 게임 코드 변경 없음.

## 변경 내용

- `Assets/02.Scripts/Tests/PlayMode/PlayModeBoot.cs`: `MaxFrames` → `TimeoutSeconds = 60f`, 두 대기 루프를 실제 시간 기준으로.
- 이 작업 내역서.

## 검증

- 로컬 Unity 6000.3.22f1 배치 PlayMode 9/9.
- CI 아티팩트 `editmode-results.xml`(137/137), `playmode-results.xml`(6/9, 위 3건) 확인.

## 남은 위험과 다음 작업

- 재실행 CI 결과 확인 후 개선 작업 진행.

## Git

- main에 커밋·푸시.
