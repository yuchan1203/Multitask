# Phase 3 문서 안내

> **레거시 종료 기록입니다.** Phase 3(SVG·Seed·Web 폰트·Gate D/E)가 끝난 뒤의 스냅샷이며 **현재 제품 규칙이 아닙니다.**  
> **현재 규칙:** [`../GAME_DESIGN_SPEC.md`](../GAME_DESIGN_SPEC.md)

- 기준일: 2026-08-13(기술), Gate E: 2026-08-21
- 상태: **Phase 3 종료**(Gate D 자동 통과 + Gate E 사용자 승인)
- 실행 기준 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity 버전: `6000.3.15f1`

이번 채팅에서 시작한 작업을 `Phase 3`로 부른다. Phase 3의 첫 단계는 첨부 스크린샷에서 확인된 SVG 오브젝트의 1px 축소 표시와 플레이 HUD의 `SEED 1203` 노출을 바로 고치는 것이 아니라, 원인과 작업 경계를 문서로 확정하는 것이다.

## 문서

- `PHASE3_CURRENT_STATE_AND_PLAN.md`: 증상, 코드·자산 근거, 구현 순서, 완료 조건
- `GATE_B_RESULT.md`: 대표 SVG 한 개의 전후 렌더, 참조 보존, 자동 테스트 결과
- `GATE_C_RESULT.md`: 전체 SVG 전환, Seed/FINAL 분리, Unity Play 화면과 테스트 결과
- `GATE_D_RESULT.md`: 사용자가 만든 Windows/Web 최신 빌드의 교차 검증 결과와 차단 이슈
- `GATE_D_REVALIDATION_RESULT.md`: 내장 BMJUA 폰트 적용 후 Windows/Web 자동 재검증 결과
- `AUTOMATED_GATE_GUIDE.md`: 수동 Windows 조작 없이 검증하는 명령과 증거 읽는 법
- `PHASE3_COMPLETION_REPORT.md`: Phase 3 최종 판정(종료)
- `GATE_E_CLOSE.md`: Gate E 사용자 승인 및 Phase 4 이관
- `USER_HANDOFF.md`: 사용자가 Unity와 폴더를 직접 열어 볼 때 필요한 경로, Inspector 확인법, 체크리스트

## 이번 단계에서 확정한 권한 경계

- Gate C 승인에 따라 SVG 58개, SVG 재생성 정책, 제품 HUD의 Seed 경로를 수정했다.
- Gate D에서는 사용자가 만든 최신 Windows/Web 빌드를 읽기·실행만 했고 재빌드하거나 덮어쓰지 않았다.
- GPT가 만드는 향후 테스트용 Windows 빌드는 `C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows` 아래에만 둔다.
- `C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web`은 사용자의 빌드·배포 영역이며 GPT가 쓰거나 정리하지 않는다.
- 외부 원본 자료 `C:\Users\USER\Desktop\임시 multitask 자료`는 읽기 전용 근거로 취급한다.
- 기존 Phase 2 미커밋 변경은 사용자의 작업 자산으로 간주하고 보존한다.

## 현재 결론 한 줄

화면 전체의 Canvas 스케일이 아니라 SVG의 `VectorSprite` 임포트가 1px 표시의 원인이었다. 현재 SVG 58개는 모두 `TexturedSprite`이며 실제 `Main` 화면에서 첫 조합의 Sprite가 정상 크기로 보였다. 일반 HUD의 Seed Text는 제거했고 내부 기본 시드는 `1`, FINAL 코드는 `1203`으로 분리했다.

`UISVGImage`는 기존 `UnityEngine.UI.Image` 경로에서 Sprite를 생성하지 못해 채택하지 않았다. WebGL의 OS 폰트 의존은 사용자가 제공한 BMJUA 정적 TMP 폰트와 셰이더 내장으로 제거했다. Windows/Web 자동 Gate D는 통과했고, Gate E는 2026-08-21 사용자 승인으로 클로즈했다. 후속은 `Docs/Phase4/`를 본다.
