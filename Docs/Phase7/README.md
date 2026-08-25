# Phase 7 문서 안내

> **종료된 Phase입니다. 역사 스냅샷으로 읽는다.** **제품 규칙은 항상 `GAME_DESIGN_SPEC.md`가 우선**한다.
> Phase 7은 설정 UI 개선이었다. 카드 + 4섹션 재배치, 색 통일, 상태 표시 라벨, 웹 화면 제어 예외다.

- 기준일: 2026-08-25
- 상태: **완료 (2026-08-25 사용자 승인)**
- 실행 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity: `6000.3.15f1`

## 문서

- `PHASE7_DETAILED_PLAN.md`: 상세 기획서(7.1 산출물)
- `PHASE7_7_2_RESULT.md`: 설정 화면 골격 재구성
- `PHASE7_7_3_RESULT.md`: 웹 플랫폼 분기
- `PHASE7_7_4_RESULT.md`: 상태 표시와 라벨 단일화
- `PHASE7_7_5_RESULT.md`: 통합 검증과 버튼 색 재구성
- `PHASE7_COMPLETION_REPORT.md`: **Phase 7 종료 기록. 여기부터 읽으면 된다**

## 단계 번호

| 단계 | 성격 | 한 줄 | 상태 |
|---|---|---|---|
| **7.1** | 기획 | 범위·성공 조건·플랫폼 규칙·패키지 경계 확정 | **완료(본 폴더)** |
| **7.2** | 개발 | 설정 화면 카드 + 4섹션 골격, 색 2종, 결과 성공 문구 검정 | **완료** |
| **7.3** | 개발 | 웹에서 화면 제어 숨김과 해상도 미적용 | **완료** (실제 WebGL 빌드 확인은 Phase 8 이월) |
| **7.4** | 개발 | 토글 버튼이 현재 상태를 표시 | **완료** |
| **7.5** | 개발·승인 | 통합 검증, 버튼 색 재구성, 사용자 승인 | **완료** |

## 범위 밖

웹 배포와 버전 1 릴리스는 Phase 7에 포함하지 않았다. Phase 8로 분리한다. 인계 항목은 `PHASE7_COMPLETION_REPORT.md`의 `Phase 8 인계` 절에 있다.

## 권한 경계

- 커밋/푸시는 사용자 요청 시에만
- 임시 스크린샷: `Assets/Temp/pipeline-screenshots/`
- 보관 스크린샷: `Docs/Evidence/Phase7_<날짜>/` (`Assets/Docs` 금지)
- Phase 4, Phase 6 Evidence는 덮어쓰지 않음
