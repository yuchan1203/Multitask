# 작업 내역서: 도감 루프 영상 나머지 10개 가족 제작·적용

- 완료 시각: 2026-10-30 16:28:06 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: 받기 외 나머지 미니게임 플레이 영상을 구워 도감에 적용
- 상태: 완료(11개 가족 모두 영상 있음)

## 결정

- 받기는 기존 방식(그릇 위치가 정확히 같은 지점에서 자름) 그대로 둠.
- 나머지 10개는 가족별 이음매 규칙을 만들지 않고 범용 방식으로 통일:
  1. 시드 1~6 × 봇 변형을 45초씩 돌려 피해가 가장 적은(처음 나온 무피해) 조합 선택.
  2. 84×38 썸네일로 렌더링, 7~11초 구간 중 "끝 다음 화면 ≈ 처음 화면"(평균 차 ≤ 2/255)이고 피해 없는 후보 수집.
  3. 후보 중 차이가 최소의 1.5배(또는 0.6) 이하인 것에서 화면 변화량이 가장 큰 구간 선택. 첫 시도에서 변화량 기준 없이 고르자 균형·들어가기·피하기 등이 멈춘 구간을 골라 추가함.
  4. 마지막 10프레임을 처음 직전 10프레임으로 점점 겹쳐 남은 차이를 지움.
- 봇은 화면에 보이는 것(플레이어, 풀링된 `"<템플릿> (Pooled)"` 물체, 목표)만 읽고 `TickGame`을 프레임마다 한 번 호출. 볼거리를 위해 균형은 공을 4초 주기로 좌우로 굴리고, 들어가기는 0.6초 반응 후 걷는 속도로 이동·목표 없을 때 가운데 복귀.
- 첫 녹화에서 개별 스프라이트(피하기 무거운 탄 등)를 null로 넘기던 문제 발견 → BootScene의 GameController 직렬화 값(GUID)을 읽어 실제 판과 같은 스프라이트로 모듈 생성. 피하기 플레이어가 파란 사각형인 것은 원본 SVG 그대로(정상).
- 날기는 막대(높이 180/376)가 커서 위로 넘을 때 천장 근처를 나는 것이 실제 규칙이라 그대로 둠.

## 변경 내용

- `Assets/02.Scripts/Editor/CatalogVideoBots.cs`(신규): 10개 봇.
- `Assets/02.Scripts/Editor/CatalogVideoRecorder.Search.cs`(신규): 범용 루프 탐색·크로스페이드 기록.
- `Assets/02.Scripts/Editor/CatalogVideoRecorder.cs`: partial화, `BuildRig(variantPath…)`, BootScene 스프라이트 사용, 메뉴 `Record Other Loop Frames`, `RecordFamily(-catalogFamily)`.
- `Assets/StreamingAssets/Catalog/*.mp4` 10개, `Assets/Resources/UI/CatalogPosters/*.png` 10개(+ meta).

| 가족 | 길이 | 크기 | 시드/변형 | 이음매 차 |
|---|---:|---:|---|---:|
| dodge | 9.9s | 234 KB | 3/0 | 0.74 |
| click | 7.5s | 565 KB | 1/0 | 0.56 |
| shoot | 7.0s | 127 KB | 1/0 | 0.59 |
| lane-dodge | 9.8s | 218 KB | 1/0 | 0.53 |
| balance | 7.1s | 217 KB | 1/0 | 0.60 |
| jump | 9.0s | 275 KB | 1/1 | 0.53 |
| archery | 7.0s | 86 KB | 1/0 | 0.00 |
| fly | 9.8s | 207 KB | 5/3 | 2.35 |
| enter | 7.0s | 106 KB | 1/0 | 0.52 |
| xy-dodge | 7.4s | 193 KB | 3/0 | 0.91 |

  모두 루프 안 피해 0. (이음매 차는 썸네일 평균 절대 차, /255)
- `Docs/GAME_DESIGN_SPEC.md` §6.3: 11개 가족 모두 영상, 두 가지 자르는 방식 명시.
- `Tools/CatalogVideo/README.md`: 범용 방식·봇 표·새 가족 추가 절차.
- 테스트: `Videos_EveryFamilyHasOneWithItsPoster`(모든 가족 mp4+포스터 필수), PlayMode 첫 페이지 영상 대체 문구 비표시로 수정.

## 검증

- EditMode 144/144, PlayMode 11/11 통과(Unity 6000.3.22f1 에디터).
- 플레이 모드 캡처: 점프 페이지 영상 재생(`IsShowingVideo=True`).
- 11개 가족 프레임 미리보기(`ValidationArtifacts/catalog-videos-preview.png`, Git 제외)로 내용 확인.
- 웹 빌드 재생·루프 이음매는 확인하지 않음.

## 남은 위험과 다음 작업

- 날기 이음매 차 2.35로 가장 큼(크로스페이드로 가림). 양궁·들어가기는 게임 특성상 기다리는 시간이 김.
- 영상 합계 약 2.4 MB(받기 포함) → 웹 빌드 크기 증가.

## Git

- 이 로그와 함께 main에 커밋. push 안 함.
