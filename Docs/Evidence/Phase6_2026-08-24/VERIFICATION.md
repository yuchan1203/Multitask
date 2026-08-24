# 검증: Phase 6.2–6.3 난이도 횟수와 순차 해금

- 날짜: 2026-08-24
- Unity: `6000.3.15f1`
- 씬: `Assets/Multitask/Scenes/Main.unity`
- 캡처: Play Mode, `capture_game_view source=screen`

## 화면

| 파일 | 내용 |
|---|---|
| `phase6-2-difficulty-counts.png` | 6.2 당시. 횟수 줄 + FINAL 코드 잠김 |
| `phase6-3-sequential-unlock.png` | 매우 쉬움만 활성. 나머지 5버튼 `잠김` + `이전 난이도를 클리어하세요`. Unlock 패널 없음 |

## 자동

- EditMode `Phase6Progress` 8/8 Passed (해금 계약 포함)
- EditMode `RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs` Passed
- 컴파일 오류 0, Play 후 콘솔 error 0

## 판정

**6.3 통과** — 클리어 0에서 매우 쉬움만 선택할 수 있고, 1203 입력 UI가 없다.
