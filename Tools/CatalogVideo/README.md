# 도감 루프 영상

도감(`GAME_DESIGN_SPEC.md` §6.3) 오른쪽에 반복 재생하는 가족별 영상이다. 실제 미니게임 모듈과 월드 무대 프리팹을 자동 입력으로 돌려 녹화하므로, 게임 그림이 바뀌면 다시 녹화하면 된다.

## 결과물

| 파일 | 내용 |
|---|---|
| `Assets/StreamingAssets/Catalog/{familyId}.mp4` | 1676×752(실제 판 슬롯 놀이 영역 838×376의 2배), 30fps, 소리 없음, H.264 baseline, BT.709 표기 |
| `Assets/Resources/UI/CatalogPosters/{familyId}.png` | 영상 첫 프레임, 절반 크기. 영상이 준비될 때까지·재생할 수 없을 때 보여 준다. **포스터가 있는 가족만 영상을 튼다** |

## 만드는 순서

1. Unity 메뉴
   - `Multitask > Catalog > Record Catch Loop Frames`: 받기
   - `Multitask > Catalog > Record Other Loop Frames`: 나머지 10개(한 가족당 약 25초)
   - 배치: `-executeMethod Multitask.EditorTools.CatalogVideoRecorder.RecordFamily -catalogFamily dodge`
   - `ValidationArtifacts/CatalogVideo/<familyId>/frame_0000.png …`(Git 제외)와 포스터를 쓴다. 에디터 로그에 고른 시드·구간·이음매 차이가 남는다.
2. 인코딩

```bash
python Tools/CatalogVideo/encode_catalog_video.py catch
```

## 루프를 고르는 방법

공통: 놀이 영역(838×376, 슬롯 테마 색 §15)에 그 가족의 월드 무대 프리팹과 모듈을 판과 똑같이 만든다(BootScene GameController의 스프라이트 포함). 자동 입력이 30fps 고정 간격으로 모듈을 진행시키고(`TickGame`), 시드를 고정해 몇 번을 돌려도 같은 영상이 나온다.

월드 무대는 에디터에서 저절로 그려지지 않으므로 녹화 도구가 프레임마다 직접 그린다: 무대 카메라를 호스트의 렌더 텍스처로 먼저 그린 뒤, 그 텍스처를 보여 주는 UI 카메라를 그린다(`CatalogVideoRecorder.RenderRig`). 녹화용 카메라의 크기는 판의 오버레이 캔버스와 같은 배율(영상 폭 ÷ 슬롯 폭)이 되도록 잡는다. 또 판은 `Update`에서 `TickGame` 다음에 `TickEffects`(물결·색종이·바닥·벽처럼 규칙과 상관없는 그림 갱신, `IStageEffectsTicker`)를 부르므로, 봇도 프레임마다 같은 순서로 부른다(`CatalogBot.Advance`). 새 모듈에 이런 그림 전용 갱신을 두면 `IStageEffectsTicker`를 구현해야 영상에 나온다.

**받기**(`CatalogVideoRecorder.cs`, 정확한 이음매): 화면 밖에서 음식이 생기는 프레임을 자르는 지점으로 삼아, 음식 3개 구간 중 처음과 끝의 그릇 위치 차 ≤ 1px·정지 상태이고 그릇이 300px 이상 오가는 구간을 고른다.

**나머지 10개**(`CatalogVideoRecorder.Search.cs`, 범용):

1. 시드 1~6 × 봇 변형(반응 거리 등)을 45초씩 돌려 피해가 가장 적은 조합을 고른다(처음 나온 무피해 조합).
2. 그 조합을 84×38 썸네일로 렌더링하고, 7~11초 길이 구간 중 끝 다음 화면과 처음 화면 차이가 작고(평균 2/255 이하) 피해가 없는 후보를 모은다.
3. 후보 중 차이가 최소의 1.5배(또는 0.6) 이하인 것들에서 화면 변화량이 가장 많은 구간을 고른다(아무 일 없는 구간이 이기지 않게).
4. 마지막 10프레임을 처음 직전 10프레임으로 점점 겹쳐 남은 차이를 지운다.

| 가족 | 변형 | 자동 입력(`CatalogVideoBots.cs`) |
|---|---|---|
| 받기 | `catch-arrow` | 첫 음식 아래로 그릇을 옮긴 뒤 받은 자리에서 멈춤 |
| 피하기 | `dodge-arrow` | 다가오는 탄에서 가장 먼 위치로 |
| 클릭 | `click-right-shift` | 게이지가 기준 아래면 4프레임 간격으로 누름 |
| 쏘기 | `shoot-arrow` | 가장 낮은 운석 아래로(발사는 자동) |
| 칸피하기 | `lane-arrow` | 지금 칸에 화살이 오면 가장 가까운 안전한 칸으로 |
| 균형 | `balance-arrow` | 공을 4초 주기로 좌우로 굴리며 막대 위에 유지 |
| 점프 | `jump-right-shift` | 장애물이 일정 거리 안에 오면 점프 |
| 양궁 | `archery-right-shift` | 화살이 닿을 때 과녁이 활 높이를 지나도록 시간을 맞춰 당겼다 놓음 |
| 날기 | `fly-right-shift` | 다음 막대의 위나 아래 중 가까운 쪽으로 날갯짓 |
| 들어가기 | `enter-arrow` | 0.6초 뒤 걷는 속도로 목표에 들어가고, 없을 때는 가운데로 |
| 칸피하기XY | `grid-arrow` | 화살이 지나갈 행·열을 피해 가장 가까운 안전한 칸으로 |

## 새 가족 추가

1. `CatalogVideoBots.cs`에 `CatalogBot`을 더하고 `CatalogVideoRecorder.AllBots()`에 넣는다(화면에 보이는 것만 읽고 `TickGame`을 한 번 부르는 자동 입력).
2. 위 순서로 녹화·인코딩한다. 포스터와 mp4가 함께 생기면 도감이 자동으로 영상을 튼다.
3. 영상에는 키 이름·설명 글자를 넣지 않는다(동작 키가 설정에서 바뀐다).
