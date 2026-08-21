# Phase 3 Gate D 재검증 결과

- 수행일: 2026-08-13 KST
- 상태: Windows/Web 자동 Gate 통과
- 사용자 외부 빌드 폴더 변경: 없음
- 최종 임시 빌드 위치: `ValidationArtifacts/Phase3/20260813-171752/builds`

## 결론

기존 Gate D를 막았던 Web 한글 누락과 인트로 겹침을 수정했다. 사용자가 제공한 `BMJUA_ttf SDF 2.asset`과 해당 TMP 셰이더 의존성을 프로젝트에 내장했고 모든 런타임 UI를 TMP로 통일했다. Windows와 WebGL 모두 한글이 정상 렌더링되며 일반 플레이 화면에 `SEED`와 `1203`이 노출되지 않는다.

## 검증 결과

| 검사 | 결과 | 증거 |
|---|---:|---|
| Unity 컴파일 | PASS | `ValidationArtifacts/Phase3/20260813-171547/unity-compile.log` |
| EditMode | PASS | 20/20, `ValidationArtifacts/Phase3/20260813-171547/editmode.xml` |
| PlayMode | PASS | 4/4, `ValidationArtifacts/Phase3/20260813-171547/playmode.xml` |
| Windows 임시 빌드 | PASS | `ValidationArtifacts/Phase3/20260813-171752/windows-build.log` |
| Windows 자체 검증 | PASS | `ValidationArtifacts/Phase3/20260813-171752/windows/phase3-validation.json` |
| WebGL 임시 빌드 | PASS | `ValidationArtifacts/Phase3/20260813-171752/web-build.log` |
| WebGL 자체 검증 | PASS | `ValidationArtifacts/Phase3/20260813-171752/web/web-phase3-validation.json` |
| Web 실제 `ShiftRight` | PASS | `ValidationArtifacts/Phase3/20260813-171752/web/run-code.stdout.log` |
| 누락 글리프 경고 | 0 | Web 자동 Gate가 경고 발생 시 실패 처리 |

Windows와 Web 런타임 보고서는 각각 TMP 텍스트 61개, Sprite 이미지 8개, 최소 Sprite 크기 32×34px, 오류 0건을 기록했다.

## 시각 확인

- Windows 인트로: `ValidationArtifacts/Phase3/20260813-171752/windows/01-intro.png`
- Windows 게임 준비: `ValidationArtifacts/Phase3/20260813-171752/windows/04-session-introduction.png`
- Web 인트로: `ValidationArtifacts/Phase3/20260813-171752/web/web-01-intro.png`
- Web RIGHT SHIFT 후 메뉴: `ValidationArtifacts/Phase3/20260813-171752/web/web-02-after-shift-right.png`
- Web 자동 세션 성공: `ValidationArtifacts/Phase3/20260813-171752/web/web-03-self-validation-result.png`

초기 Windows 캡처에서 자홍색 글자 블록이 발견되어 첫 구조상 PASS를 폐기했다. 원인은 폰트 머티리얼이 참조한 TMP Distance Field 셰이더가 프로젝트에 없었던 것이다. 셰이더 의존성을 추가하고 자동 테스트에 셰이더 지원 검사를 넣은 뒤 위 최종 증거로 다시 검증했다.

## 남은 승인

- 실제 Windows 키보드의 RIGHT SHIFT 및 동시 키 롤오버
- 사용자의 원본 대비 플레이 감각·시각 승인

따라서 구현 및 자동 Gate D는 완료됐지만, 제품 Phase 3 최종 Gate E는 사용자 확인 전까지 열려 있다.
