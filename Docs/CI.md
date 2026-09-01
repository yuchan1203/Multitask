# Unity CI

정본 Unity 버전은 `ProjectSettings/ProjectVersion.txt`의 `6000.3.22f1`이다.
`.github/workflows/unity-tests.yml`은 pull request, `main` push, 수동 실행에서
EditMode와 PlayMode Test Runner를 각각 실행하고 결과 XML과 로그를 artifact로 보관한다.
기존 `lightweight-validation.yml`의 30개 조합 검증은 별도 빠른 게이트로 유지한다.

GameCI Personal 라이선스 실행에는 저장소 Actions secrets인 `UNITY_LICENSE`,
`UNITY_EMAIL`, `UNITY_PASSWORD`가 필요하다. 값은 저장소나 로그에 기록하지 않는다.
fork pull request에는 secrets가 전달되지 않으므로 신뢰된 브랜치에서 다시 실행한다.

로컬 완료 기준도 같은 버전의 Unity Test Runner다. Phase 22 기준 회귀 베이스라인은
EditMode 111개와 PlayMode 6개이며, 테스트 수가 달라지면 성공 수보다 실패 0건을 우선 확인한다.

