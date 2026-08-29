# 작업 내역서: Multitask 로컬 세이브를 bluepixel 클라우드 통신에 연결

- 완료 시각: 2026-08-29 21:49:53 KST
- 작업자: Cursor Grok 4.6
- 요청: 기존 문자열(PlayerPrefs/`MT6-`) 저장 구조를 유지한 채 백엔드(Supabase) 통신 구조로 변환
- 상태: 완료 (실 Supabase 연동은 §5·비밀 에셋 부재로 보류)

## 결정

- 게스트 플레이 유지. 로그인은 설정 `bluepixel 계정`. 클라우드 읽기/쓰기는 세션이 있을 때만.
- newer-wins. `clientUpdatedAt`을 `v=1` JSON에 추가. `Save(LocalOnly)`는 설정 화면 새로고침용, `StampAndUpload`만 클라우드 이벤트.
- REST + `UnityWebRequest`. 공식 C# SDK 없음.
- `MT6-`는 오프라인 백업으로 유지. 적용은 로컬 쓰기로 시각을 다시 찍음.
- anon key는 gitignore된 `Resources/SupabaseSecrets.asset`.

## 변경 내용

- `Docs/GAME_DESIGN_SPEC.md` §11·§12·§14
- `PlayerAccountState`/`PlayerAccountStore` — `clientUpdatedAt`, 마이그레이션, `AccountSaveKind`
- `Assets/Multitask/Runtime/Cloud/` — 계약 리졸버, 세션, REST, `CloudSyncService`
- 설정 UI 다섯 번째 묶음, `M3GameController` 훅
- EditMode `CloudSaveEditModeTests` 16건, PlayMode 설정 테스트 보강
- `.gitignore` 비밀 에셋, `Docs/BluepixelSaveIntegration/SUPABASE_SECRETS.md`
- 증거 `Docs/Evidence/BluepixelSave_2026-08-29/`

## 검증

- EditMode CloudSave 16/16, Phase6 25/25, 폰트 글리프 PASS
- PlayMode `Settings_AccountCodeRoundTripAndRemapUpdateLabels` PASS
- Play Mode `capture_game_view` source=screen: 게스트 상태·로그인 필드 확인
- 콘솔 오류 0
- 실계정 로그인·upsert는 비밀값 없어 생략

## 남은 위험과 다음 작업

- bluepixel이 테이블·CORS·Auth를 채우면 `SupabaseSecrets`를 넣고 테스트 계정으로 왕복 확인
- 설정 카드가 세로로 빽빽함. 웹에서 화면 행이 숨으면 여유가 생김
- 에디터 PlayerPrefs에 남은 클라우드 세션 키가 있으면 다음 Play에서 복원을 시도한다. 값이 없으면 연결 실패 메시지만 난다

## Git

커밋 없음 (요청 없음).
