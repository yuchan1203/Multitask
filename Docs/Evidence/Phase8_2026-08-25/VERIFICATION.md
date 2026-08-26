# Phase 8 검증: 2026-08-25

## 8.2 파스텔 테마 색

- EditMode: 88 통과 / 0 실패
- 콘솔 오류: 0
- 캡처: `phase8-2-theme-jump-balance.png` (`source=screen`, Play Mode)

### 측정 HSV

| 가족 | HEX | hue | sat | 빨강 대역 |
|---|---|---:|---:|---|
| Dodge | #DDEAFF | 216.8 | 0.132 | 아니오 |
| ClickGauge | #DDF6FF | 196.6 | 0.132 | 아니오 |
| LaneDodge | #FFD7F0 | 322.5 | 0.156 | 아니오 |
| GridDodge | #F6E1FF | 282.0 | 0.118 | 아니오 |
| Flight | #C6BCFF | 248.8 | 0.264 | 아니오 |
| Jump | #EBF2C7 | 69.8 | 0.178 | 아니오 |
| Shoot | #FFF8DA | 48.9 | 0.146 | 아니오 |
| Catch | #D6C5B0 | 34.0 | 0.179 | 아니오 |
| Archery | #DFFFEE | 148.7 | 0.127 | 아니오 |
| Balance | #C4F5EB | 167.8 | 0.200 | 아니오 |
| EnterTarget | #E9FFDB | 96.0 | 0.142 | 아니오 |

최소 hue 간격: Shoot–Catch 14.9°.

캡처 네 칸은 Jump idle, Balance idle, Jump 위 피격 오버레이(알파 0.36), 피격 원색이다. idle 두 칸은 빨강과 겹치지 않는다.

## 8.3 Release WebGL과 캔버스

- Release 빌드: `Succeeded`, 오류 0. 산출 `ValidationArtifacts/Phase8/web` (Git 제외)
- 제품 버전: `1.0.0`. 캔버스 속성 1280 × 720. 템플릿 16:9 contain, 레터박스 `#111`
- Playwright: 뷰포트 1280 × 800. 캔버스 CSS 적용 전후 1280 × 720. `passed: true`
- 설정에 `창/전체 화면`·`해상도 변경` 없음. 한글 TMP 보임. page error 0
- 캡처: `phase8-3-web-loaded.png`, `phase8-3-web-settings.png`
- 리포트: `phase8-3-web-validation.json`

## 8.4 itch zip과 경고 분류

- zip: `ValidationArtifacts/Phase8/multitask-1.0.0-webgl.zip` (40.7 MB, 루트에 `index.html`)
- 페이지 초안: `Docs/Phase8/ITCH_PAGE.md` (Title Multitask, 임베드 1280 × 720)
- 경고 분류: `Docs/Phase8/PHASE8_8_4_RESULT.md`. page error 0. 플레이 차단 없음
- 업로드는 사용자
- 릴리스 노트: `Docs/Phase8/RELEASE_NOTES.md`

## 8.5 고대비와 승인

- EditMode: 88/88
- 동작 키 기본값 Right Shift / Space
- 고대비 on/off 캡처: `phase8-5-menu-contrast-off.png`, `phase8-5-menu-contrast-on.png`, `phase8-5-settings-contrast-off.png`, `phase8-5-settings-contrast-on.png`
- 고대비 켬: 강조 `게임 시작`이 밝은 파랑으로 올라가 기본 버튼과 구분이 줄어든다. 알려진 문제로 남김
- 사용자 8.5 승인: 2026-08-26



