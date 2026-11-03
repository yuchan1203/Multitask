# Unity CI

정본 Unity 버전은 `ProjectSettings/ProjectVersion.txt`의 `6000.3.22f1`이다.
`.github/workflows/unity-tests.yml`은 **수동 실행으로만** EditMode와 PlayMode Test Runner를 실행하고
결과 XML과 로그를 artifact로 보관한다. 비공개 저장소라 Actions 사용 시간이 과금되므로 push로는 실행되지 않는다
(2026-10-30 사용자 결정). 실행은 GitHub Actions 탭의 `Unity tests` → `Run workflow`, 또는
`gh workflow run "Unity tests" --ref main`. 평소 검증은 로컬 Unity 배치 테스트로 하고, 로컬로 확인할 수 없는
경우(리눅스 러너, 깨끗한 checkout, LFS, 헤드리스 실행 속도)에만 돌린다.
develop 브랜치는 쓰지 않으며 커밋은 main에 바로 올린다(2026-10-27 사용자 결정).
기존 `lightweight-validation.yml`의 30개 조합 검증은 별도 빠른 게이트로 유지한다.

GameCI Personal 라이선스 실행에는 저장소 Actions secrets인 `UNITY_LICENSE`,
`UNITY_EMAIL`, `UNITY_PASSWORD`가 필요하다. 값은 저장소나 로그에 기록하지 않는다.

로컬 완료 기준도 같은 버전의 Unity Test Runner다. Phase 22 기준 회귀 베이스라인은
EditMode 111개와 PlayMode 6개이며, 테스트 수가 달라지면 성공 수보다 실패 0건을 우선 확인한다.

## Gemini 코드 리뷰

`.github/workflows/gemini-commit-review.yml`은 3DFPSGame의 Gemini 코드 리뷰를 가져온 것으로, **수동 실행으로만** 돈다.
`Assets/02.Scripts`의 C# 변경만 diff로 만들어 Gemini에 보내고, `Docs/GEMINI.md`·`Docs/CodeReviewGuide.md`의 기준
(Critical/High/Medium/Low 중요도 분류)으로 리뷰한 결과를 Actions 요약과 커밋 댓글로 남긴다. 파일을 고치거나 커밋하지 않는다.
실행은 Actions 탭의 `Gemini Commit Review` → `Run workflow`(검토할 커밋 SHA를 비우면 고른 브랜치의 최신 커밋), 또는
`gh workflow run "Gemini Commit Review" --ref main [-f commit=<SHA>]`. 그 커밋에 `Assets/02.Scripts`의 `.cs` 변경이 없으면 실패로 끝난다.
저장소 Actions secret `GEMINI_API_KEY`가 필요하다. 값은 저장소나 로그에 기록하지 않는다.
