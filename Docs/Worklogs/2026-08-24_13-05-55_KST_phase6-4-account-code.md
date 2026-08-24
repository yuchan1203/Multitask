# 작업 내역서: Phase 6.4 계정 코드

- 완료 시각: 2026-08-24 13:05:55 KST
- 작업자: Cursor Grok 4.6
- 요청: 커밋한 뒤 6.4 계정 코드 구현
- 상태: 완료 (6.4는 커밋하지 않음)

## 결정

- 6.3은 이미 `9ad7819`로 커밋되어 있어 추가 커밋은 하지 않았다.
- 계정 코드는 `MT6-` + Crockford Base32(UTF-8 JSON + CRC16-CCITT). 대소문자·공백·I/L/O 혼동을 허용한다.
- 불러오기는 전체 덮어쓰기. 실패하면 피드백만 보이고 기존 세이브를 유지한다.
- 설정 값은 내보내기 때 `GameSettingsService`에서 스냅샷하고, 가져오기 때 `ApplyFrom`으로 적용한다. PlayerPrefs 키는 이 슬라이스에서 하나로 합치지 않는다.
- 동작 키 리맵 UI는 6.5. 이 슬라이스는 키 필드 저장·허용 목록 검증만 한다.
- 클립보드 실패 시 입력칸을 선택해 직접 복사하게 한다.

## 변경 내용

- `AccountCodeCodec.cs` Encode/TryDecode/피드백
- `GameSettingsService.CopyTo` / `ApplyFrom`
- 설정 UI: 계정 코드 입력칸, 복사/붙여넣기/적용
- `M3GameController` 복사·붙여넣기·적용
- EditMode `Phase6AccountCodeEditModeTests`
- `GAME_DESIGN_SPEC.md` §12, `USER_TEST_GUIDE.md`, Phase 6 문서

## 검증

- Unity 재컴파일: 오류 0
- EditMode `Phase6` 18/18 Passed
- EditMode 폰트 글리프(계정/복사/붙여넣기/적용/불러왔습니다/올바르지) Passed
- Play Mode eval: `state=Settings prefix=True len=665`, 복사/붙여넣기/적용 버튼 존재
- 스크린샷 `Docs/Evidence/Phase6_2026-08-24/phase6-4-account-code.png`
- 콘솔 error 0
- Digit0: 코덱이 바인딩 거부로만 등장. 조작 경로 없음

## 남은 위험과 다음 작업

- 설정 화면을 열면 현재 효과음/화면 값이 계정 JSON에 스냅샷된다.
- 키 필드는 코드에 들어가지만 설정에서 바꿀 UI는 없다(6.5).
- 6.4 변경은 아직 커밋하지 않음

## Git

- 선행 커밋: `9ad7819 feat: unlock difficulties in order and drop the 1203 code`
- 6.4 워킹 트리 변경은 미커밋
