# 작업 내역서: Phase 22 클라우드 동기화 순서 보강

- 완료 시각: 2026-09-01 14:45:35 KST
- 작업자: Codex
- 요청: BluePixel Phase 22 구조 개선 보고서에 따라 Multitask 클라우드 저장 경합과 파싱 결함을 수정
- 상태: 완료

## 결정

- 최초 로그인·수동 동기화의 cloud GET이 끝나기 전에는 로컬 저장 업로드를 시작하지 않는다.
- newer-wins 결과로 cloud snapshot을 적용하면 대기 중이던 로컬 업로드는 취소한다.
- 업로드 또는 토큰 갱신 실패 시 로그인 세션이 살아 있다면 로컬 변경을 유실하지 않고 다음 drain 기회까지 보존한다.
- Supabase `updated_at`을 해석하지 못하면 epoch 0 성공으로 간주하지 않고 parse 실패로 처리한다.

## 변경 내용

- `CloudSyncService.cs`: cloud baseline 확인 상태와 sync/upload 직렬화, 실패 시 queue 보존을 추가했다.
- `SupabaseRestBackend.cs`: 잘못된 `updated_at`을 `CloudKind.Parse`로 반환하도록 변경했다.
- `CloudSaveEditModeTests.cs`: 지연 GET 중 업로드 금지 및 timestamp parse failure 회귀 테스트를 추가했다.

## 검증

- Unity `6000.3.22f1` Edit Mode Test Runner: 111/111 Passed, failed/skipped 0.
- 결과: `BluePixel/artifacts/phase22/multitask-editmode/`.
- 변경 파일 대상 `git diff --check` 통과(LF/CRLF 안내 경고만 존재).

## 남은 위험과 다음 작업

- 실제 Supabase 계정에서의 오프라인 복귀·토큰 만료·두 탭 경합은 Phase 22 최종 A/B 브라우저 검증에서 확인한다.
- 서버 측 compare-and-swap은 현재 계약에 없으므로 이번 변경은 클라이언트 최초 동기화 순서와 queue 보존에 한정한다.

## Git

- 커밋은 이 로그 작성 직후 Phase 22 관련 파일만 별도 생성한다.
- 기존 `slot-bias-report.md` 및 `ProjectSettings` 변경은 사용자 작업으로 간주하여 포함하지 않는다.
