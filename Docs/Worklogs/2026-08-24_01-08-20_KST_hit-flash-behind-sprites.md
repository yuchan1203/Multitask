# 작업 내역서: 피격 오버레이가 스프라이트를 빨갛게 물들이던 문제

- 완료 시각: 2026-08-24 01:08:20 KST
- 작업자: Cursor Grok 4.6
- 요청: 배경색은 정상인데 피격 효과가 오브젝트 색을 오염시킴
- 상태: 완료

## 결정

- 원인은 데미지 스프라이트가 아니라 `SlotPanelFlash`의 `HitFlash`였다. 중첩 Canvas(`overrideSorting` 200+)가 슬롯 전체를 덮어 밝은 스프라이트(균형 판·공, 경고 아이콘 등)를 빨갛게 합성했고, 반복 피격 시 거의 상시 켜져 색이 고정된 것처럼 보였다.
- 테마 배경은 유지한다. 피격 빨강은 **플레이 스프라이트 뒤**의 슬롯 여백 워시 + 패널 외곽선만 사용한다. 중첩 Canvas는 제거한다.

## 변경 내용

- `Assets/Multitask/Runtime/UI/SlotPanelFlash.cs`: HitFlash를 첫 형제로 고정, nested Canvas 제거, 유휴 시 비활성
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`: 오버레이가 PlayArea보다 뒤에 있고 Canvas가 없는지 검증

## 검증

- EditMode `SlotPanelFlash_HitOverlayStaysBehindPlaySpritesWithoutNestedCanvas` 통과
- Play Mode: 4슬롯 HitFlash `canvas=False`, `sibling=0`. 피격 트리거 후 PlayArea 자식 Image는 모두 기존 색(플레이어/템플릿 `#FFFFFF`, 테마 필 유지). `redSprites=0`
- 스크린샷 `Docs/Evidence/HitFlash_2026-08-24/hit-flash-behind-sprites.png`: 기체·받기통·점프 플레이어가 빨강으로 덮이지 않음
- 콘솔 오류 없음

## 남은 위험과 다음 작업

- 피격 워시는 슬롯 여백(제목 아래·플레이 영역 밖)에서만 강하게 보인다. 스프라이트가 슬롯을 가득 채우면 피드백이 약해질 수 있어, 그때는 테두리만 더 키우면 된다.
- 칸피하기 `!` 경고 아이콘은 원본 스프라이트 색이 빨강일 수 있다. 피격 틴트와 별개다.

## Git

- 커밋 없음 (요청 없음)
