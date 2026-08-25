# 검증: Phase 6.2–6.6 통합

- 날짜: 2026-08-25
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
| `phase6-6-difficulty-locked.png` | 6.6. 격리 세이브. 매우 쉬움만 활성, 나머지 잠김. 1203 없음 |
| `phase6-6-settings.png` | 6.6. `MT6-` 코드, 동작 A `RIGHT SHIFT`, 동작 B `SPACE` |
| `phase6-6-difficulty-imported.png` | 6.6. 코드 적용 후 매우 쉬움 `플레이 3 · 클리어 1`, 쉬움 해금, 보통 이하 잠김 |
| `phase6-6-settings-remapped.png` | 6.6. 코드 적용 후 동작 B `ENTER` |

## 자동

- EditMode `Phase6` 24/24 Passed
- EditMode `AllVariants_StartKeyAndKeycapMatchControlScheme` Passed
- EditMode `RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs` Passed
- PlayMode 6/6 Passed (`MainScene`, `Music`, `Phase6` 계정코드·리맵, `Retry` 제품 시드, `VeryHard` 1203 없음)
- 컴파일 오류 0, Play 후 콘솔 error 0

## eval

- 난이도(격리): `unlock2=False`, 버튼 0만 `on`
- 설정: `prefix=True len=665`, `동작 A | RIGHT SHIFT`, `동작 B | SPACE`
- 코드 적용: `plays1=3 space=Enter`, 버튼 0–1 `on`, 2 `off`
- 리맵 후 인트로: `RIGHT SHIFT | ENTER로 시작`

## 판정

**6.6 통과 · Phase 6 종료** — 사용자 체크리스트 전부 “예”, 커밋·푸시 클로즈 승인 2026-08-25.
