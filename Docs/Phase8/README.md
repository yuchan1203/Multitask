# Phase 8 문서 안내

> **종료된 Phase입니다.** **제품 규칙은 항상 `GAME_DESIGN_SPEC.md`가 우선**한다.
> 웹 배포와 버전 1 릴리스. itch.io WebGL, 1280 × 720 16:9 레터박스, Jump/Balance 파스텔 재색.
> 종료 보고: `PHASE8_COMPLETION_REPORT.md`

- 기준일: 2026-08-26
- 상태: **완료 (8.5 승인 2026-08-26). Gate P8-A·P8-B·P8-C 통과**
- 실행 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity: `6000.3.15f1`

## 문서

- `PHASE8_DETAILED_PLAN.md`: 상세 기획서(8.1 산출물)
- `PHASE8_8_2_RESULT.md`: Jump/Balance 파스텔 재색, 채도 하한, EditMode 88/88
- `PHASE8_8_3_RESULT.md`: Release WebGL, 16:9 템플릿, 브라우저에서 화면 제어·캔버스 확인
- `PHASE8_8_4_RESULT.md`: itch zip·페이지 초안, WebGL 경고 분류
- `ITCH_PAGE.md`: itch.io 업로드 칸에 옮길 문구와 임베드 설정
- `PHASE8_8_5_RESULT.md`: 고대비 캡처, 버전 `1.0.0`, 사용자 승인
- `RELEASE_NOTES.md`: 버전 1 릴리스 노트
- `PHASE8_COMPLETION_REPORT.md`: 종료 보고

## 단계 번호

| 단계 | 성격 | 한 줄 | 상태 |
|---|---|---|---|
| **8.1** | 기획 | 범위·성공 조건·호스팅·캔버스·테마 규칙·패키지 경계 확정 | **완료** |
| **8.2** | 개발 | Jump/Balance 파스텔 재색, 채도 하한, EditMode 88/88 | **완료** |
| **8.3** | 개발·검증 | Release WebGL, 16:9 템플릿, 실제 브라우저에서 화면 제어·캔버스 확인 | **완료** |
| **8.4** | 배포 준비 | itch zip·페이지 초안, WebGL 경고 분류 | **완료** |
| **8.5** | 개발·승인 | 고대비 캡처, 릴리스 노트, 버전 `1.0.0`, 사용자 승인 | **완료** |

## 범위 밖

- Windows / macOS / 모바일 스토어
- 고대비 알고리즘 변경, WebGL 경고 제거
- 사용자 배포 폴더 `02. Unity_Build_Profiles\2d_multitask_scratch_web` 수정

선행 인계의 정본은 `Docs/Phase7/PHASE7_COMPLETION_REPORT.md`의 `Phase 8 인계` 절이다. 이번 페이즈에서의 처리 구분은 `PHASE8_DETAILED_PLAN.md` §1 표다.

## 권한 경계

- 커밋/푸시/태그는 사용자 요청 시에만
- itch 업로드는 사용자. 에이전트는 zip과 페이지 초안만 준비
- 임시 빌드: `ValidationArtifacts/Phase8/`
- 임시 스크린샷: `Assets/Temp/pipeline-screenshots/`
- 보관 스크린샷: `Docs/Evidence/Phase8_<날짜>/` (`Assets/Docs` 금지)
- Phase 3, Phase 4, Phase 6, Phase 7 Evidence는 덮어쓰지 않음
