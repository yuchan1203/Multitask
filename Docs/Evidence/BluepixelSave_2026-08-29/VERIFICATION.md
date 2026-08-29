# Bluepixel 클라우드 세이브 UI 검증 — 2026-08-29

## 자동

| 항목 | 결과 |
|---|---|
| EditMode `CloudSaveEditModeTests` | 16/16 |
| EditMode Phase 6 (진행·계정 코드·동작 키) | 25/25 |
| EditMode 폰트 글리프 (신규 카피 포함) | PASS |
| PlayMode `Settings_AccountCodeRoundTripAndRemapUpdateLabels` | PASS (`CloudLoginButton`·게스트 상태 문구 포함) |
| `get_console_logs(types=["error"])` Play 후 | 0 |

## 시각 (Play Mode, `capture_game_view` source=screen)

- `settings-bluepixel-account.png` — 설정 카드에 `계정 코드`(MT6-)와 `bluepixel 계정`(이메일/비밀번호/로그인/로그아웃, 게스트 `로그인하지 않음`)이 같이 보인다. 강조는 `적용`만. 로그인 버튼은 기본 채움.

실 Supabase 연동은 `api-contract.md` §5와 `SupabaseSecrets` 에셋이 없어 이번 검증에서 생략했다.
