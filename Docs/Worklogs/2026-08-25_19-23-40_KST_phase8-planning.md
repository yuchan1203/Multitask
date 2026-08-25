# 작업 내역서: Phase 8.1 웹 배포와 버전 1 기획

- 완료 시각: 2026-08-25 19:23:40 KST
- 작업자: Cursor Grok 4.6
- 요청: Phase 7 작업 내역을 바탕으로 Phase 8을 기획하고, 이전 기획서와 같은 형식·작업 방식으로 기획서를 작성한다.
- 상태: 완료 (8.1 산출물 작성. 런타임 코드 변경 없음)

## 결정

기획 착수 전에 사용자에게 물어 확정한 항목이다.

1. 배포 대상은 **WebGL만**, 호스트는 **itch.io**, 임베드 **1280 × 720**, 화면비 **16:9 레터박스**. Windows는 버전 1에 넣지 않는다.
2. 버전 1을 막는 제품 작업은 **Jump/Balance 파스텔 재색 + EditMode 88/88**이다. 고대비는 캡처 확인만, WebGL 경고는 분류만 한다.
3. 이번 묶음 이름은 **Phase 8**. **8.1 = 기획**, **8.2 이후 = 개발·검증**.

Phase 7 인계 7항목은 기획서 §1 표에서 한다 / 확인만 / 제품 결함 아님으로 나눴다. 패키지는 의존을 따라 8.2(색) → 8.3(Release WebGL·실제 브라우저) → 8.4(itch zip) → 8.5(승인) 순이다. 8.2와 8.3은 파일이 겹치지 않아 한 주기에 겹칠 수 있으나 기록은 나눈다.

| 단계 | 성격 | 내용 |
|---|---|---|
| 8.1 | 기획 | 범위·성공 조건·호스팅·캔버스·테마 규칙·패키지 경계 확정 |
| 8.2 | 개발 | Jump/Balance 재색, 채도 하한, SPEC 병합, EditMode 88/88 |
| 8.3 | 개발·검증 | Release 프로필, 16:9 템플릿, 실제 WebGL에서 화면 제어·캔버스 확인 |
| 8.4 | 배포 준비 | itch zip·페이지 초안, WebGL 경고 분류 |
| 8.5 | 검증·승인 | 고대비 캡처, 릴리스 노트, 버전 `1.0.0`, 사용자 승인 |

게이트는 Gate P8-A(기획 인정), P8-B(8.2~8.3), P8-C(8.4~8.5) 셋이다.

## 조사에서 확인한 사실

기획 근거로 확인한 현재 상태다.

- `Docs/Phase7/PHASE7_COMPLETION_REPORT.md` Phase 8 인계: WebGL 실빌드 확인, 파스텔 테마 임계값, 고대비 대비, 로컬 키 리맵, WebGL 경고, 호스팅·캔버스, 릴리스 노트·태그.
- `MinigameThemePalette.asset`: Jump는 RGB가 같아 무채색, Balance는 hue 359°로 피격 빨강 대역(350~12)과 겹친다. 채도 하한 0.22는 GridDodge sat ≈ 0.118 등 파스텔과 맞지 않는다.
- `GameSettingsService.ScreenControlsSupported`는 런타임 플랫폼 검사라 에디터에서는 항상 `true`. 7.3의 웹 확인은 Phase 8 착수 조건으로 이월된 상태 그대로다.
- Web 빌드 프로필은 Development만 있다. `webGLDecompressionFallback: 0`, `webGLThreadsSupport: 0`, 템플릿은 Unity Default. `bundleVersion`은 ProjectSettings `1.0`과 Development 프로필 `0.4.0`이 어긋난다.
- Phase 3 Gate D 재검증에서 웹 한글 TMP는 해결됐다. 사용자 배포 폴더 `02. Unity_Build_Profiles\2d_multitask_scratch_web`은 에이전트가 손대지 않는 관례가 있다.
- 로컬 PlayerPrefs의 `NUMPAD 0` / `E`는 검증 기계 상태다. 테스트 격리는 7.5에서 잠갔고, 제품 결함이 아니다.

## 변경 내용

신규 파일

- `Docs/Phase8/PHASE8_DETAILED_PLAN.md` — 상세 기획서. 사용자 확정 결정, 용어, Phase 7 인계 처리 표, 기준선, 목표/비목표, 성공 정의 체크리스트, 제품 규칙 초안(슬롯 테마·웹 캔버스·고대비 관찰·동작 키 증거), 패키지 분할, 검증 행렬, 승인 체크리스트, 실행 순서, 위험과 완화, 게이트, 이후 인계 메모, 권한 경계
- `Docs/Phase8/README.md` — Phase 8 문서 안내와 단계 번호 표

수정 파일

- `Docs/README.md` — 현재 기준에 `Phase8/` 진행 중 항목 추가. Phase 7은 레거시 스냅샷에 그대로 둔다
- `AGENTS.md` — 기준 문서 우선순위 3번에 `Docs/Phase8/PHASE8_DETAILED_PLAN.md`를 넣고 이후 번호를 당김. Phase 8 진행 문구로 교체

런타임 코드와 씬, 에셋, 빌드 프로필은 변경하지 않았다.

## 검증

- 문서 작업이므로 컴파일·테스트를 실행하지 않았다. 8.1은 런타임 코드 변경이 없는 슬라이스다.
- 기획서에 인용한 인계 항목, 테마 실패 원인, WebGL 플레이어 설정, 배포 폴더 관례는 해당 문서·에셋·`ProjectSettings.asset`을 직접 읽어 확인했다.
- Phase 7 문서(`Docs/Phase7/README.md`, `PHASE7_DETAILED_PLAN.md`, `PHASE7_COMPLETION_REPORT.md`)의 절 구성과 표 형식을 확인하고 같은 형식을 따랐다.

## 남은 위험과 다음 작업

위험

- itch가 Gzip `Content-Encoding`을 안 보내면 로드가 실패한다. 8.3에서 Decompression Fallback을 켠다.
- Default 템플릿은 캔버스를 창에 늘린다. 8.3에서 커스텀 16:9 contain 템플릿을 둔다.
- Jump/Balance HEX는 취향이다. 8.2에서 제안값(`#EBF2C7`, `#C4EBF5`)을 넣고 슬롯 캡처로 시각 승인받는다.
- 워킹트리에 Phase 7 미커밋이 남아 있다. 이번 작업은 문서만 만졌고 그 변경과 섞지 않았다.

다음 작업

- Gate P8-A: 사용자가 이 기획을 8.2 진입 기준으로 인정하면 8.2에 착수한다.
- 8.2 착수 시 `MinigameThemePalette.asset`의 Jump/Balance를 고치고, `MinigameThemeColors_SpreadHuesAwayFromDamageRed`의 채도 하한을 약 0.10으로 낮춘 뒤 SPEC에 슬롯 테마 규칙을 병합한다.

## Git

커밋하지 않았다. 사용자 요청이 없었다.

이번 작업으로 추가·수정된 것은 아래다.

```text
?? Docs/Phase8/PHASE8_DETAILED_PLAN.md
?? Docs/Phase8/README.md
?? Docs/Worklogs/2026-08-25_19-23-40_KST_phase8-planning.md
 M Docs/README.md
 M AGENTS.md
```

`AGENTS.md`는 Phase 7 종료 때 이미 수정된 워킹트리 위에 Phase 8 실행 계획 항목을 더한 상태다.
