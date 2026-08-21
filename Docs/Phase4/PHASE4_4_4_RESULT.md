# Phase 4.4 결과: 조작·키캡·입력 무결성

- 수행일: 2026-08-21 KST
- 상태: **완료**(자동·코드). 실하드웨어 롤오버는 Phase 3 Gate E 승계 + 4.6 최종 재확인
- EditMode: **32/32 PASS** (`Evidence/4_4/editmode.xml`)

## 백로그

| ID | 결과 |
|---|---|
| B44-1 | InputRouter로 WASD+방향키+RIGHT SHIFT 동시 홀드·Space 비허용 자동 검증. 실키보드 롤오버는 Gate E(2026-08-21) 승계 |
| B44-2 | 피하기·쏘기·받기·날기·양궁·점프·들어가기 Factory 기동 스모크 PASS |
| B44-3 | 축전환 16변형 기동 + Catch/Shoot 진행축 플립 테스트 PASS |
| B44-4 | 26변형 StartKey↔Keycap 일치. `ControlHintFor` id-휴리스틱 제거(오안내 방지) |
| B44-5 | 위 스모크로 회귀 잠금(별도 버그 수정 없음) |

## 코드 변경

- `SessionHudPresenter.ControlHintFor`: 스킴/`ControlHint`만 사용(잘못된 id 부분일치 제거)
- `Phase4ControlEditModeTests.cs` 신규
- `Catch_ProgressAxisFlips…` 캐처 위치 수정(축 판정이 수집에 가려지지 않도록)

## Evidence

`Docs/Phase4/Evidence/4_4/`

- `editmode.xml`
- `editmode-harness.log`
- `control-consistency.md` (26변형 startKey·keycap 표)

## 확정 버그

조작 불능·키캡 불일치로 수정이 필요한 **제품 버그 0건**.

다음: **4.5 Scratch 골자 대비**.
