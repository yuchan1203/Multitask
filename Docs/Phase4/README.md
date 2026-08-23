# Phase 4 문서 안내

> **레거시 종료 기록입니다.** Phase 4(11가족 랜덤 슬롯/키·조작·Scratch 골자)가 끝난 뒤의 스냅샷이며 **현재 제품 규칙이 아닙니다.**  
> 당시에는 변형이 26개였고 Space는 빠져 있었습니다. 지금은 Space 대역이 분리되어 **30변형**입니다.  
> **현재 규칙:** [`../GAME_DESIGN_SPEC.md`](../GAME_DESIGN_SPEC.md)

- 기준일: 2026-08-21
- 상태: **Phase 4 종료** (`PHASE4_COMPLETION_REPORT.md`)
- 선행: Phase 3 Gate E 클로즈 완료 (`Docs/Phase3/GATE_E_CLOSE.md`)
- 실행 기준 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity 버전: `6000.3.15f1`

## 문서

- `PHASE4_COMPLETION_REPORT.md`: Phase 4 최종 판정
- `PHASE4_CLOSE.md`: 클로즈(커밋·푸시) 기록
- `PHASE4_DETAILED_PLAN.md`: 상세 기획서
- `PHASE4_4_2_BASELINE_AUDIT.md` ~ `PHASE4_4_5_SCRATCH_PARITY.md`: 패키지 결과
- `PHASE4_FIX_BACKLOG.md`: 백로그(4.3~4.5 완료)
- `FAMILY_ACCEPTANCE_MATRIX.md`: 11가족 승인 매트릭스
- `Evidence/4_3`, `4_4`, `4_6`: 자동 검증 증거

## 단계 번호

| 단계 | 성격 | 한 줄 | 상태 |
|---|---|---|---|
| **4.1** | 기획 | 기준·범위·패키지·완료 조건 확정 | 완료 |
| **4.2** | 개발 | 11가족×변형 기준선 감사와 갭 매트릭스 | 완료 |
| **4.3** | 개발 | 랜덤 슬롯·랜덤 키 출현·무충돌 보장 | 완료 |
| **4.4** | 개발 | 조작·안내·축 전환 이상 수정 | 완료 |
| **4.5** | 개발 | Scratch 골자 대비 보정(허용 오차 적용) | 완료 |
| **4.6** | 개발·승인 | 통합 검증과 Phase 4 사용자 승인 | **완료** |

## 권한 경계(Phase 3에서 유지)

- Windows 테스트 빌드: `…\02. Unity_Build_Profiles\2d_multitask_scratch_windows` (승인 후)
- Web 배포 영역: GPT가 쓰거나 정리하지 않음
- 임시 자동 검증: `ValidationArtifacts`만 사용
- 원본 Scratch 자료: 읽기 전용
- 커밋/푸시는 사용자 요청 시에만
