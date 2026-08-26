# Phase 8.5 결과: 통합 검증과 버전 1 승인

- 완료일: 2026-08-26 KST
- 선행: 8.4 itch zip (`5c8d069`)
- 승인: 사용자 "8.5 승인합니다" (2026-08-26)

## 범위

- EditMode 88/88 재확인
- 고대비 on/off 메뉴·설정 캡처. 알고리즘은 고치지 않음
- 동작 키 기본값(Right Shift / Space)으로 증거 촬영
- `RELEASE_NOTES.md`, 버전 `1.0.0` 통일, 종료 보고

태그는 사용자 요청이 없어 만들지 않았다.

## 검증

| 항목 | 결과 |
|---|---|
| EditMode | **88/88** 통과, 실패 0 |
| Play Mode 콘솔 오류 | 0 (게임 코드) |
| 동작 키 | 설정 라벨 `동작 A \| RIGHT SHIFT`, `동작 B \| SPACE` |
| `bundleVersion` | `ProjectSettings` `1.0.0`, Release 프로필 `1.0.0` |
| Development 프로필 | `0.4.0` 유지 (로컬 디버그). 공개 버전 문자열이 아님 |

## 고대비 관찰

`CaptureAndApplyVisualSettings`는 TMP를 흰색 쪽으로 25% 옮기고, 채움 Graphic은 최댓값 채널로 스케일한다. 지그재그 배경과 슬롯 테마는 건너뛴다.

- **끔:** 강조 `게임 시작`은 남색 채움 + 흰 글자. 기본 버튼은 밝은 하늘색.
- **켬:** 강조 채움이 밝은 파랑(측정 RGBA ≈ 0.48, 0.64, 1.00)이 되어 기본 버튼과 구분이 줄어든다. 제목은 거의 그대로다. 설정 버튼은 더 선명한 시안이 되고 라벨은 읽힌다.

메뉴 기본 채움이 이미 밝아서 고대비가 대비를 크게 키우지 않는다. **알려진 문제로 남긴다.** 코드는 바꾸지 않았다.

증거:

- `Docs/Evidence/Phase8_2026-08-25/phase8-5-menu-contrast-off.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-5-menu-contrast-on.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-5-settings-contrast-off.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-5-settings-contrast-on.png`

에디터 설정 화면에는 창/해상도가 보인다. 웹에서 숨김은 8.3 WebGL 증거로 잠갔다.

## 완료 조건 대조

- [x] EditMode 88/88
- [x] 고대비 on/off 캡처와 메모
- [x] 동작 키 기본값 증거
- [x] `RELEASE_NOTES.md`
- [x] 버전 `1.0.0`
- [x] 사용자 8.5 승인
