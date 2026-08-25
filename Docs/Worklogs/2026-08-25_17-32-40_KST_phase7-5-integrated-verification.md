# Phase 7.5 통합 검증

- 일시: 2026-08-25 17:32:40 KST
- 범위: Phase 7.4 커밋, Phase 7.5 통합 검증

## 요청

"커밋하고 7.5 작업하세요."

## 한 일

### 1. Phase 7.4 커밋

`4e56ec5` — 설정 토글 버튼이 현재 값을 글자로 말하게 한다. 14파일.

### 2. EditMode 실패 5건 원인 규명

7.4까지 "기존 실패"로만 기록해 온 5건의 원인을 하나씩 특정했다. **Phase 7 변경 탓은 하나도 없었다.**

그 과정에서 `MinigameThemePalette`가 Unity 인스펙터에서 파스텔 톤으로 편집된 채 디스크에 저장되지 않은 상태(`isDirty=True`)임을 발견했다. 디스크의 `.asset`은 어두운 남색 계열, 에디터 메모리는 파스텔이었고 테마 테스트는 메모리 값을 읽어 실패하고 있었다. 사용자 작업이라 임의로 저장·되돌리지 않고 보고했다.

### 3. 사용자 결정

- 팔레트: **지금 저장**. 테마 테스트 임계값 조정은 별도 작업으로 이월
- 나머지 실패: **7.5에서 수정**. 테스트 코드만 손대고 게임 동작은 유지

### 4. 팔레트 저장

`AssetDatabase.SaveAssetIfDirty`로 파스텔 11색을 디스크에 기록했다.

### 5. 테스트 6건 수정

전체 실행 중 새 플래키 1건(`Catch_AllItems...`)이 추가로 드러나 함께 잠갔다.

| 테스트 | 원인 | 조치 |
|---|---|---|
| `GameplayKeys_WasdTwoAxis...` | 정적 `ActionKeyMap`에 로컬 세이브 리맵(`Numpad0`/`E`)이 누수 | `[SetUp] ResetActionKeys` 추가 |
| `VariantCatalog_HasExactly...` | 같은 원인 | 같은 조치 |
| `RuntimeSvgAssets_...` | SVG 5개 추가로 58 → 63 | 상수 63으로 갱신 |
| `Catch_InputGain...` | 45프레임이면 두 모델 모두 ±150 벽에 포화 | 경계 ±2000, 포화 여부 단언 추가 |
| `Archery_Charges...` | 과녁이 세 열 중 무작위. 오른쪽 열은 `x < 0`이 깨짐 | 불변조건 `target.x < bow.x`로 교체 |
| `Catch_AllItems...` | 1200px 바구니가 400px 놀이터보다 커서 클램프에 밀려 치우침 | 바구니를 놀이터 크기로 |

마지막 두 건은 확률의 근원을 계산으로 특정했다(`Archery` 약 2/3, `Catch` 약 15%).

### 6. Play Mode 통합 검증

- 카드 `(0.13, 0.12)..(0.87, 0.88)`, sibling index 1
- 섹션 라벨 4개, 상태 라벨 5개 모두 현재 값 표시
- 버튼 채움 12개 중 `#3A4D78` 11 + `#58E1FF` 1. 테두리는 전부 같아 채움을 읽어야 확인된다
- 결과 성공 문구 `RGBA(0, 0, 0, 1)`
- 계정 코드 왕복: 설정 5개·동작 키 2개·난이도 6개 수치 일치, 재인코딩이 원본과 동일
- 콘솔 오류 0

## 변경 파일

- `Assets/Multitask/Data/MinigameThemePalette.asset` — 파스텔 11색 저장
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs` — 테스트 6건 수정, `using Multitask.Progress` 추가
- `Docs/Phase7/PHASE7_7_5_RESULT.md` — 신규
- `Docs/Phase7/README.md`, `Docs/Phase7/PHASE7_DETAILED_PLAN.md` — 상태·체크리스트·Phase 8 인계 갱신
- `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md` — 7.5 절, 실패 원인 표
- `Docs/Evidence/Phase7_2026-08-25/phase7-5-settings-final.png`, `phase7-5-result-success.png` — 신규

## 검증 결과

- EditMode **88건 중 87 통과, 1 실패**. 7.4 시점 83/88에서 개선
- `recompile` 오류 0, `get_console_logs(types=["error"])` 0건
- 실패 1건은 `MinigameThemeColors_SpreadHuesAwayFromDamageRed`. 파스텔 팔레트와 임계값 불일치이며 사용자 결정으로 Phase 8 이월

## 남은 위험

- 테마 색 임계값이 파스텔과 맞지 않아 테스트 1건이 계속 빨갛다. 실제 색 문제(`Jump` 무채색, `Balance` 359°가 피격 빨강과 겹침)를 담고 있으므로 Phase 8에서 색 규칙과 함께 정리해야 한다
- 실제 WebGL 빌드에서 화면 제어 숨김·캔버스 크기 확인은 여전히 미검증(7.3 이월)
- 로컬 세이브에 동작 키 리맵(`Numpad0`/`E`)이 남아 있다. 테스트 격리는 잠갔지만 화면에는 그대로 보인다

## Git

작업 시작 시 `4e56ec5` 커밋. 이후 변경은 미커밋 상태로 사용자 승인 대기.
