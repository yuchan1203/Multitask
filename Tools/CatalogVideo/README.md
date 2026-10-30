# 도감 루프 영상

도감(`GAME_DESIGN_SPEC.md` §6.3) 오른쪽에 반복 재생하는 가족별 영상이다. 실제 미니게임 모듈과 뷰 프리팹을 자동 입력으로 돌려 녹화하므로, 게임 그림이 바뀌면 다시 녹화하면 된다.

## 결과물

| 파일 | 내용 |
|---|---|
| `Assets/StreamingAssets/Catalog/{familyId}.mp4` | 1676×752(실제 판 슬롯 놀이 영역 838×376의 2배), 30fps, 소리 없음, H.264 baseline, BT.709 표기 |
| `Assets/Resources/UI/CatalogPosters/{familyId}.png` | 영상 첫 프레임, 절반 크기. 영상이 준비될 때까지·재생할 수 없을 때 보여 준다. **포스터가 있는 가족만 영상을 튼다** |

## 만드는 순서

1. Unity 메뉴 `Multitask > Catalog > Record Catch Loop Frames`
   - 배치: `-executeMethod Multitask.EditorTools.CatalogVideoRecorder.RecordCatch`
   - `ValidationArtifacts/CatalogVideo/catch/frame_0000.png …`(Git 제외)와 포스터를 쓴다.
2. 인코딩

```bash
python Tools/CatalogVideo/encode_catalog_video.py catch
```

## 루프를 고르는 방법

`Assets/02.Scripts/Editor/CatalogVideoRecorder.cs`

- 놀이 영역(838×376, 슬롯 테마 색 §15)에 그 가족의 뷰 프리팹과 모듈을 판과 똑같이 만든다. 시드를 고정해 몇 번을 돌려도 같은 영상이 나온다.
- 자동 입력이 30fps 고정 간격으로 모듈을 진행시킨다(`TickGame`). 피해를 받지 않게 플레이한다.
- **자르는 지점**은 화면 밖에서 새 물체가 생기는 프레임이다(아직 보이지 않음). 연속한 자르는 지점 N개 구간 중, 처음과 끝에서 플레이어 위치 차이 1px 이하·속도 0인 구간을 찾는다. 그러면 마지막 프레임 다음이 곧 첫 프레임이라 이음매가 보이지 않는다.
- 같은 위치끼리 맞았더라도 플레이어가 거의 움직이지 않는 구간(벽에 붙은 채 반복 등)은 버린다(`ShowsEnough`).

| 가족 | 변형 | 구간 | 자동 입력 |
|---|---|---|---|
| 받기 `catch` | `catch-arrow`(위에서 떨어짐) | 음식 3개(약 9초) | 첫 음식 아래로 그릇을 옮긴 뒤 받은 자리에서 멈춤 |

## 새 가족 추가

1. `CatalogVideoRecorder`에 `ILoopScript` 구현(자동 입력, 자르는 지점, 이음매 상태, `ShowsEnough`)과 메뉴 항목을 더한다.
2. 위 순서로 녹화·인코딩한다. 포스터와 mp4가 함께 생기면 도감이 자동으로 영상을 튼다.
3. 영상에는 키 이름·설명 글자를 넣지 않는다(동작 키가 설정에서 바뀐다).
