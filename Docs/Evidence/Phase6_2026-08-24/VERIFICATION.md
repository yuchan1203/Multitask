# 검증: Phase 6.2–6.4 난이도 횟수, 순차 해금, 계정 코드

- 날짜: 2026-08-24
- Unity: `6000.3.15f1`
- 씬: `Assets/Multitask/Scenes/Main.unity`
- 캡처: Play Mode, `capture_game_view source=screen`

## 화면

| 파일 | 내용 |
|---|---|
| `phase6-2-difficulty-counts.png` | 6.2 당시. 횟수 줄 + FINAL 코드 잠김 |
| `phase6-3-sequential-unlock.png` | 매우 쉬움만 활성. 나머지 5버튼 `잠김` + `이전 난이도를 클리어하세요`. Unlock 패널 없음 |
| `phase6-4-account-code.png` | 설정. `MT6-` 코드 입력칸, 복사/붙여넣기/적용 |

## 자동

- EditMode `Phase6` 18/18 Passed (진행 8 + 계정 코드 10)
- EditMode `RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs` Passed
- 컴파일 오류 0, Play 후 콘솔 error 0
- eval: `state=Settings prefix=True len=665` copy/paste/apply 버튼 존재

## 판정

**6.4 통과** — 설정에서 계정 코드를 내보내고, 잘못된 코드는 기존 세이브를 유지한다.
