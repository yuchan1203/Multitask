# 작업 내역서: Phase 6.5 동작 키 리맵

- 완료 시각: 2026-08-24 13:19:04 KST
- 작업자: Cursor Grok 4.6
- 요청: 6.4를 커밋한 뒤 6.5 동작 키 리맵 구현
- 상태: 완료 (6.5는 커밋하지 않음)

## 결정

- 6.4는 `7e0ccdb`로 커밋했다. 에디터 설정·빌드 프로파일·packages-lock은 제외했다.
- 물리 키 두 개만 바꾼다. 논리 대역 `RightShiftAction` / `SpaceAction`은 분리 유지.
- 표시명·키캡·도감·단계 시작·모듈 입력은 `ActionKeyMap` 한 소스를 쓴다.
- 허용 목록 밖, Digit0, WASD, 방향키, Escape, 중복 키는 `그 키는 쓸 수 없습니다`.
- 설정에서 대기 중 Escape는 캡처만 취소하고 설정 화면을 닫지 않는다.

## 변경 내용

- `ActionKeyMap.cs`, `PlayerAccountStore.TryBindAction`
- `MinigameControlUtility` GameplayKeys/DefaultHint/ResolvedControlHint
- `MinigameModuleFactory.ActionKey`, `InputRouter` 허용 키
- 설정 동작 A/B 버튼, 인트로·도감 문구 동기화
- EditMode `Phase6ActionKeyEditModeTests`, Phase4 표시명 단언
- `GAME_DESIGN_SPEC.md` §3.4·§13, `USER_TEST_GUIDE.md`, Phase 6 문서

## 검증

- 커밋: `7e0ccdb feat: add pasteable MT6 account codes for progress and settings`
- Unity 재컴파일: 오류 0
- EditMode `Phase6` 22/22 Passed
- EditMode `AllVariants_StartKeyAndKeycapMatchControlScheme` Passed
- EditMode 폰트 글리프 Passed
- Play Mode eval: 동작 A RIGHT SHIFT, 동작 B SPACE
- 스크린샷 `Docs/Evidence/Phase6_2026-08-24/phase6-5-action-keys.png`
- 콘솔 error 0
- Digit0: 코덱 거부 경로만. 조작 경로 없음

## 남은 위험과 다음 작업

- 설정 화면이 빽빽하다. 작은 해상도에서 버튼 겹침은 6.6에서 볼 수 있다.
- PlayMode 전체 러너는 이 턴에서 생략했다.
- 6.6 통합 검증·사용자 승인
- 6.5 변경은 아직 커밋하지 않음

## Git

- 6.4 커밋: `7e0ccdb`
- 6.5 워킹 트리 변경은 미커밋
