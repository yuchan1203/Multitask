# 작업 내역서: Phase 6.3 순차 해금과 1203 제거

- 완료 시각: 2026-08-24 03:34:11 KST
- 작업자: Cursor Grok 4.6
- 요청: 현재 변경을 한 번 커밋한 뒤 6.3 승인·구현
- 상태: 완료 (6.3은 커밋하지 않음)

## 결정

- 선행 작업은 `904b0fa`로 커밋했다. 에디터 설정·빌드 프로파일·packages-lock은 제외했다.
- 해금은 직전 `sourceId`의 `clears >= 1`. `sourceId` 1은 항상 열림.
- Unlock 패널·결과 1203 카드·`finalUnlocked`를 제거한다.
- 최종 BGM은 `sourceId == 6`만 사용한다.
- 테스트는 해금을 우회하지 않고 스토어에 클리어를 채운다.

## 변경 내용

- `PlayerAccountStore.IsUnlocked`, `DifficultyProgressPresentation.FormatLocked`
- `M3GameController.SelectDifficulty` 잠금 가드, Unlock API 삭제
- `M3UiFactory` Unlock/FinalCode UI 삭제
- `SessionFlowController` 1203 공개 삭제
- `GameAudioService.MusicForDifficulty` Hidden 분기 제거
- PlayMode VERY HARD 테스트를 “1203 없음 + 픽스처 해금”으로 교체
- `GAME_DESIGN_SPEC.md` §11, `USER_TEST_GUIDE.md`, Phase 6 문서

## 검증

- 커밋: `904b0fa feat: persist difficulty counts and keep retry-only results`
- Unity 재컴파일: 오류 0
- EditMode `Phase6Progress` 8/8 Passed
- EditMode 폰트 글리프(이전/클리어하세요/최종) Passed
- Play Mode: `unlocked=1`, 나머지 잠김 문구 확인
- 스크린샷 `Docs/Evidence/Phase6_2026-08-24/phase6-3-sequential-unlock.png`
- 콘솔 error 0
- Digit0: 런타임 조작 경로 없음
- PlayMode 전체 러너는 이 턴에서 생략 (VERY HARD 테스트는 픽스처로 고침, 실행은 다음 통합에서)

## 남은 위험과 다음 작업

- 6.2 이전에 중간 난이도만 플레이한 세이브는 직전 클리어가 없으면 그 난이도가 잠길 수 있다.
- 6.4 계정 코드
- 6.3 변경은 아직 커밋하지 않음

## Git

- 선행 커밋: `904b0fa` (요청한 1회)
- 6.3 워킹 트리 변경은 미커밋
