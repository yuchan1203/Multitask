# 검증: Phase 6.2 난이도 플레이·클리어 횟수

- 날짜: 2026-08-24
- Unity: `6000.3.15f1`
- 씬: `Assets/Multitask/Scenes/Main.unity`
- 캡처: Play Mode, `capture_game_view source=screen`

## 화면

| 파일 | 내용 |
|---|---|
| `phase6-2-difficulty-counts.png` | 난이도 선택. 해금 5버튼에 `플레이 0 \| 클리어 0`, FINAL은 `FINAL \| 잠김` |

## 자동

- EditMode `Phase6Progress` 6/6 Passed
- EditMode `RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs` Passed
- EditMode `Lane_` 3/3 Passed
- 컴파일 오류 0, Play 후 콘솔 error 0

## 판정

**통과** — 해금된 난이도에 횟수 줄이 보이고, FINAL 잠금 문구는 유지된다. 순차 해금·1203 제거는 6.3.
