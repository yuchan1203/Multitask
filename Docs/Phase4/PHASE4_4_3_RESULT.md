# Phase 4.3 결과: 랜덤 슬롯 · 랜덤 키 출현 보장

- 수행일: 2026-08-21 KST
- 상태: **완료**
- 선행: Gate P4-B(4.2) 승인

## 결론

| 항목 | 결과 |
|---|---|
| 조합 무충돌 1,000시드 | PASS (실패 0) |
| 26변형 관측 5,000시드 | PASS (26/26) |
| 다시 도전(동일 시드) / 새 조합(시드+n) | PASS |
| 축·진행 공변 자동 검사 | PASS (EditMode 신규 테스트 포함) |
| 슬롯·손 편향 리포트 | 작성 완료 |
| EditMode 전체 | **25/25 PASS** |

## 구현

1. `MinigameControlUtility.UsesVerticalPlayAxis` 추가, Factory가 동일 정책 사용.
2. `Dodge`/`Shoot`/`Catch`/`LaneDodge`에 `UsesVerticalPlayAxis` 공개.
3. EditMode 추가:
   - `ControlScheme_VerticalPlayAxisMatchesDesignSpec`
   - `AxisSwitchFamilies_FactoryBindsPlayAxisToControlScheme` (16변형)
   - `Catch_ProgressAxisFlipsWithVerticalControlScheme`
   - `CombinationGenerator_RetryKeepsSeedAndNewCombinationIncrementsSeedContract`
   - `CombinationGenerator_WritesSlotBiasReportForPhase4`
4. `Tools/Validation/Invoke-Phase4CombinationEvidence.ps1` — 조합기 미러 Evidence(에디터 잠금 시 보조).

## Evidence

경로: `Docs/Phase4/Evidence/4_3/`

| 파일 | 내용 |
|---|---|
| `editmode.xml` | Unity EditMode 25/25 |
| `editmode-harness.log` | 하네스 실행 로그 |
| `combination-summary.json` | PS 조합 요약 |
| `slot-bias-report.md` | PS 편향 리포트 |
| `slot-bias-report-editmode.md` | EditMode 테스트가 쓴 편향 리포트 |

메인 프로젝트가 에디터에 열려 batchmode가 잠겨, 외부 하네스(`_phase4_editmode_harness`)에서 EditMode를 실행했다.

## 백로그

| ID | 상태 |
|---|---|
| B43-1 | 완료 |
| B43-2 | 완료 |
| B43-3 | 완료 |
| B43-4 | 완료 |

다음: **4.4 조작 이상**(실키보드·미관측 가족 실조작).
