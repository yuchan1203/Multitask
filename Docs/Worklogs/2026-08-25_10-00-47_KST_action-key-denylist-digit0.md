# 작업 내역서: 동작 키 허용 확대와 숫자 0 허용

- 완료 시각: 2026-08-25 10:00:47 KST
- 작업자: Cursor Grok 4.6
- 요청: 동작 키 목록을 늘린다. 숫자 0 금지는 소통 오류이므로 해제한다
- 상태: 완료

## 결정

- 동작 A/B는 작은 허용 목록 대신 **예약 키만 거부**한다.
- 예약: WASD, 방향키, Escape, None. 두 동작이 같은 키도 거부.
- 숫자 `0`/`Numpad0`은 동작 키로 쓸 수 있다. 기본 변형은 여전히 원본 0 → 오른쪽 Shift다.
- Digit0 정적 검색과 CI 금지 잡을 제거한다. `GAME_DESIGN_SPEC`이 현재 기준이다.
- 커밋은 요청하지 않아 만들지 않는다.

## 변경 내용

- `ActionKeyMap`: 허용 판정·표시명(`0`, `NUMPAD 0` 등)
- `AccountCodeCodec`: 허용 목록 배열 제거, `ActionKeyMap`에 위임
- `InputRouter`: 없는 키 컨트롤 null 가드. 리맵된 Digit0은 단계 시작에 포함
- EditMode 테스트: Digit0 왕복·리맵, WASD/Esc 거부
- `GAME_DESIGN_SPEC.md` §3·§10·§12·§13, `AGENTS.md`, `USER_TEST_GUIDE.md`
- `.github/workflows/lightweight-validation.yml` Digit0 스텝 삭제, `Assert-NoDigit0.ps1` 삭제

## 검증

- EditMode Phase6 24/24 Passed
- EditMode InputRouter 4/4 Passed
- EditMode AllVariants 키캡 Passed
- EditMode 폰트 글리프 Passed
- PlayMode 6/6 Passed
- 컴파일 오류 0

## 남은 위험과 다음 작업

- 웹 빌드에서 Alt·F1–F12 등 브라우저가 가로채는 키는 안 먹을 수 있다.
- 기본 조작은 그대로 WASD·방향키·Right Shift·Space다.
- 이번 변경과 미커밋 6.6 산출물이 워킹 트리에 함께 있다.

## Git

- 커밋 없음
- 삭제: `Tools/Validation/Assert-NoDigit0.ps1`
