# 작업 내역서: 키 표시 리맵, 슬롯 제목 색, 쏘기 속도, 도감 에셋

- 완료 시각: 2026-08-25 14:16:15 KST
- 작업자: Cursor Grok 4.6
- 요청: (1) 키매핑 후 상단 조작키 텍스트가 실제 입력과 다름 (2) 미니게임 좌상단 텍스트 검정 (3) 운석 쏘기 운석·레이저 1.5배 (4) 도감 설명을 에디터에서 수정
- 상태: 완료

## 결정

- 슬롯 제목·단계 안내의 `DisplayName`이 에셋에 적힌 `RIGHT SHIFT`/`SPACE`를 그대로 써서, 동작 A를 Enter로 바꿔도 제목은 Right Shift로 남았다. `ResolvedControlHint`와 같은 토큰 치환을 `ResolvedDisplayName`으로 제목·안내에도 적용한다.
- 좌상단은 슬롯 패널 제목(`SlotTitles`)으로 보고 색을 검정으로 통일한다. 세션 헤더 `게임 n/4`는 기존 시안을 유지한다.
- 쏘기 이동 속도만 1.5배. 예고 시간·발사 간격은 그대로 둔다.
- 도감 문구는 `Assets/Multitask/Data/Catalog.asset` ScriptableObject. `{ACTION_KEYS}`는 런타임에 동작 A/B 표시명으로 바뀐다.

## 변경 내용

- `MinigameControlUtility.ResolvedDisplayName` — `SessionHudPresenter` 안내·슬롯 제목
- `M3UiFactory.SlotTitle` / `UpdateSlotFocus` — 검정
- `ShootMinigameModule` — `BeamSpeed` 360→540, `MeteorSpeed` 60→90
- `CatalogDefinition` + `Data/Catalog.asset`, `Main.unity` 참조, `CatalogPresenter`가 에셋에서 페이지를 읽음
- `Docs/PROJECT_STRUCTURE.md` 수정 위치
- EditMode: 리맵 제목, 변형 표시명, 카탈로그 에셋 연결

## 검증

- Unity 재컴파일 오류 0
- EditMode Phase6ActionKey 7/7, AllVariants, CurrentGameAssets(Catalog 연결), Shoot 방향 PASS
- PlayMode `Settings_AccountCodeRoundTripAndRemapUpdateLabels` PASS (도감 ENTER)
- Play Mode: 동작 A=Enter, seed 9 `점프 | ENTER` / 키캡 ENTER / 제목 색 `000000FF`
- 스크린샷 `Docs/Evidence/HudCatalogFix_2026-08-25/`
- 콘솔 게임 오류 없음. MCP eval 타임아웃·파라미터 누락만 있음

## 남은 위험과 다음 작업

- 슬롯 배경이 어두워 검정 제목 대비가 게임마다 다를 수 있다. 헤더 `게임 n/4` 시안을 검정으로 바꾸라는 요청이면 추가 작업.
- 쏘기 1.5배는 상수 변경이며 플레이 체감 속도는 한 판으로 재확인하는 것이 좋다.
- `{ACTION_KEYS}`를 도감 문구에서 지우면 리맵 키가 그 페이지에 안 나온다.

## Git

- 커밋하지 않음
