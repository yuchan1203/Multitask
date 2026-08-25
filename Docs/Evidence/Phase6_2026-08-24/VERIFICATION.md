# 검증: Phase 6.2–6.5 난이도 횟수, 순차 해금, 계정 코드, 동작 키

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
| `phase6-5-action-keys.png` | 설정. 동작 A `RIGHT SHIFT`, 동작 B `SPACE` |

## 자동

- EditMode `Phase6` 22/22 Passed (진행 8 + 계정 코드 10 + 동작 키 4)
- EditMode `AllVariants_StartKeyAndKeycapMatchControlScheme` Passed
- EditMode `RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs` Passed
- 컴파일 오류 0, Play 후 콘솔 error 0
- eval: `A=동작 A | RIGHT SHIFT B=동작 B | SPACE`

## 판정

**6.5 통과** — 설정에서 동작 키 두 개를 바꿀 수 있고, 안내·키캡·입력이 같은 소스를 쓴다.
