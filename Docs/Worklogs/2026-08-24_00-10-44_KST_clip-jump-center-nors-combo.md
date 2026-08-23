# 작업 내역서: 테두리 클리핑 · Right Shift 중복 · 점프 중앙

- 완료 시각: 2026-08-24 00:10:44 KST
- 작업자: Cursor Grok 4.6
- 요청: (1) 플레이 오브젝트가 테두리에 묻힘 (2) Right Shift 점프와 Right Shift 양궁이 동시에 등장 (3) 점프 플레이어를 가운데로
- 상태: 완료

## 결정

- 마스크 밖으로 나가던 홈/이동 inset(0.28)을 스프라이트 반쪽(0.5) + 4px 안전 여백으로 되돌렸다. PlayArea 상단은 슬롯 제목(0.87–0.98) 아래 0.84로 내렸다.
- `Main.unity` 세로 슬라이스가 점프 Right Shift + 양궁 Right Shift라서 랜덤이 꺼지면 그대로 나왔다. 양궁을 Space 변형으로 바꿨다.
- 생성기와 세션 시작에 Right Shift/Space 각각 최대 1개 검증을 넣었다.
- 점프 플레이어 X는 플레이 영역 중앙(0)으로 두고, 왼쪽에서 오는 돌을 보도록 스케일은 -1을 유지했다.

## 변경 내용

- `JumpMinigameModule.cs`: 플레이어 X=0, 테스트/검증기 갱신
- `DodgeMinigameModule.cs`, `CatchMinigameModule.cs`, `ShootMinigameModule.cs`, `ArcheryMinigameModule.cs`, `FlightMinigameModule.cs`, `EnterTargetMinigameModule.cs`: 가장자리 inset
- `M3UiFactory.cs`: PlayArea `yMax` 0.84
- `CombinationGenerator.cs`, `M3GameController.cs`: 조합 유효성 재검증
- `Main.unity`: 세로 슬라이스 양궁을 Space로 교체
- `CoreEditModeTests.cs`, `DodgeWsOrientVerifier.cs`: 점프 중앙·이중 Right Shift 테스트
- Dodge `Update`에 `Context.Input` null 가드 (Verifier가 Input 없이 Tick할 때 NRE)

## 검증

- Unity 재컴파일: 오류 없음
- EditMode: CombinationGenerator 6개 통과(신규 NeverPairsTwoRightShift 포함), Jump 2개, Catch/Dodge 홈, Archery 충돌
- Play Mode `JumpMinigameVerifier.Run()`: `playerCentered=true`, `playerStartX=0`
- 1500 시드 스캔: dual Right Shift 0, dual Space 0
- 세로 슬라이스 런타임: `점프 · RIGHT SHIFT | 양궁 · SPACE`, `sliceValid=true`
- 스크린샷: `Docs/Evidence/ClipJumpCombo_2026-08-24/`
- Digit0: 게임플레이 바인딩이 아니라 “금지” 단언 테스트에만 등장

## 남은 위험과 다음 작업

- 랜덤 세션은 원래 생성기가 이중 Right Shift를 막는다. 사용자가 본 조합은 잘못된 세로 슬라이스 또는 이전 eval 강제 조합일 가능성이 크다.
- 가장자리 캐릭터는 벽 쪽에 붙어 보이지만 스프라이트 전체가 마스크 안에 들어가도록 맞췄다. 실제 스프라이트 `preserveAspect`가 rect보다 커 보이면 추가 여백이 필요할 수 있다.
- 세션 시작 시 `RebuildModules()`를 항상 호출한다. 이전 MCP eval처럼 Play Mode에서 모듈을 두 번 재빌드하면 View NRE가 날 수 있다.

## Git

- 커밋 없음 (요청 없음)
- 작업 트리에 이번 변경 외 기존 미커밋 파일이 많이 남아 있다
