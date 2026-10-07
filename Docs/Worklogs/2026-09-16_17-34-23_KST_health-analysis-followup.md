# 작업 내역서: 프로젝트 현황 분석 후속 검증

- 완료 시각: 2026-09-16 17:34:23 KST
- 작업자: Codex
- 요청: 앞선 프로젝트 분석을 이어서 수행.
- 상태: 완료 (현황 분석 및 선별 진단)

## 결정

- 기존 요청의 분석 범위를 유지했다. 제품 코드 수정, LFS 복원, 파일 삭제, 프리팹/씬 제작, 역할 분담 개선 보고서는 진행하지 않았다.
- 앞선 조사 기록은 `2026-09-16_12-28-29_KST_project-health-analysis.md`이며 수정하지 않았다.
- 실제 인증 저장소를 건드리지 않도록 클라우드 진단에는 가짜 응답과 메모리 전용 PlayerAccountStore만 사용했다.

## 변경 내용

- 이 작업 이력 1개 추가. 제품 소스/씬/자산 설정을 직접 수정하지 않았다.
- 추가 검사 시작 시 원래 프로젝트 Pipeline은 응답하지 않고 다른 프로젝트만 연결돼 있었다. 실제 프로세스의 projectPath를 확인한 뒤 Unity CLI로 `C:/Unity/2d_multitask_scratch`를 6000.3.22f1에서 다시 열었다. 다른 프로젝트를 조작하지 않았다.
- 진단용 에디터 로그는 Git에서 제외된 `Logs/connection-audit-editor.log`에 기록됐다.
- 재연결된 Pipeline 포트는 7802이며 Main 씬은 종료 점검 시 rootCount=2, isDirty=false였다.

## 검증

### 선별 Test Runner

- 같은 Unity 6000.3.22f1의 연결된 에디터 Test Runner에서 실행했다. 외부 dotnet build는 사용하지 않았다.
- Phase6 이름의 EditMode 테스트: 26/26 통과. 진행 저장, 계정 코드, 동작 키 리맵 관련 검사.
- M3UiFactoryEditModeTests: 1/1 통과. 화면, 설정 컨트롤, 슬롯 구성 검사.
- InputRouterEditModeTests: 5/5 통과.
- 이번 후속 실행은 32 통과/0 실패. 앞선 자산 경로 검사 1 실패를 포함한 조사 전체의 선별 실행 합계는 32 통과/1 실패다. 전체 회귀 테스트 실행 결과는 아니다.
- 특히 기존 ActionKeyMap 테스트는 B=Digit0/A=Numpad0 허용을 기대하고 InputRouter 테스트는 두 키의 별칭을 기대한다. 두 동작이 겹치는 통합 경계를 검사하지 않으므로 개별 테스트 통과가 충돌 부재를 보장하지 않는다.

### 클라우드 지연 응답 재현

- 기존 테스트의 DelayedGetBackend를 reflection으로 생성해 실제 CloudSyncService.SyncFromCloud/GET 완료 콜백을 실행했다.
- 실제 로그인/로그아웃 API나 CloudSessionStore.Bind/Load/Clear는 호출하지 않았다. 네트워크, 실제 계정, 저장된 인증값에 접근하지 않았다.
- 요청 대기 후 서비스의 메모리 필드만 Logout과 같은 비로그인 상태(session=null, 큐/진행 플래그=false)로 바꾸고 응답을 완료했다.
- 결과: 응답 대기=true, 완료 전 HasSession=false, 플레이 횟수 0→9, 완료 후에도 HasSession=false. 이전 GET 응답은 세션이 없어도 로컬 상태를 교체했다.
- 진단은 로그아웃 메모리 상태를 모사한 것이며 실제 UI 로그인/로그아웃 및 원격 서버 E2E 검사는 아니다. 임시 객체는 finally에서 제거하고 정적 동작 키 배정도 복원했다.
- 관련 위치: CloudSyncService.cs:162(RequestCloudSave), :220(ApplyCloudBlob), :230(ReplaceState).

### 클라우드 저장 스키마 불일치 재현

- SupabaseRestBackend.ParseGet에 v=999, 난이도 1 플레이=9인 합성 JSON 응답을 전달했다.
- CloudParseAccepted=true, AcceptedVersion=999, IncomingPlays=9였다.
- 동일 SaveData를 JSON으로 직렬화해 실제 PlayerAccountStore.Parse(재시작 시 로컬 읽기 경로)에 전달하면 v=1 기본 상태, 플레이=0으로 바뀌었다.
- 클라우드 파서/적용 경로는 지원 버전을 검증하지 않지만 로컬 파서는 지원하지 않는 버전을 기본 상태로 초기화한다. 미지원 클라우드 저장이 로컬에 적용되면 다음 로드에서 진행 손실로 이어질 수 있다.
- 실제 파일/PlayerPrefs 쓰기나 서버 호출은 하지 않았다. 이 결과는 합성 응답 기반의 실제 파서 실행 결과다.
- 관련 위치: SupabaseRestBackend.cs:263/302, PlayerAccountStore.cs:83, CloudSyncService.cs:230.

### 테스트 및 빌드 구성 추가 관찰

- CoreEditModeTests.CombinationGenerator_WritesSlotBiasReportForPhase4는 `Docs/Phase4/Evidence/4_3/slot-bias-report.md`를 StreamWriter(..., false)로 덮어쓴다(:1063/:1066). 저장소의 역사 자료 읽기 전용 규칙과 충돌한다. 해당 테스트는 실행하지 않았다.
- 위 테스트는 가족별/슬롯별 등장 여부를 검사하지만 통계적 선택 편향 허용 범위를 단언하지 않는다.
- CloudSaveEditModeTests setup/teardown은 제품과 동일한 CloudSessionStore.Clear를 호출한다(:21/:29). 전체 테스트를 사용자 에디터에서 실행하면 저장된 로그인 상태가 지워질 수 있어 격리가 필요하다. 이번 작업에서 해당 fixture는 실행하지 않았다.
- 에디터에서 현재 WebGL.template=APPLICATION:Default, decompressionFallback=false, active profile=Web - Desktop - Development를 확인했다.
- Phase8ValidationBuild.BuildWebGlRelease만 PROJECT:Multitask 및 decompressionFallback=true를 설정한다(:28/:29). 일반 에디터 빌드와 전용 릴리스 메서드의 설정이 다르므로 빌드 진입점 통합이 개선 후보다. 실제 WebGL 빌드는 하지 않았다.
- TMP_SDF.shader:324의 fallback shader TextMeshPro/Mobile/Distance Field를 찾지 못한다는 재기동 경고가 있었다. UI 생성 테스트는 통과했다. 현재 텍스트 렌더링 전체가 깨졌다는 뜻으로 확대 해석하지 않는다.
- 후속 분석 종료 시에도 LFS는 포인터 159개/실체 1개로 동일했다.

## 남은 위험과 다음 작업

- 현재 구조에 대한 결론: 기능별 코드와 데이터 기반은 있으나, LFS 자산 미복원, 이동 전 경로, 리맵 충돌, 풀/Graphic 캐시 수명, 클라우드 응답 및 저장 검증 경계의 정리가 필요하다.
- 단일 씬은 현재 제품의 규모/구조상 그 자체로 결함이 아니다. 에디터 작업이 가능하도록 UI 화면/슬롯/가족별 뷰를 프리팹으로 전환할 생성/바인딩 구조를 먼저 마련하는 것이 적합하다.
- 추가 확인 전 삭제 후보를 불필요한 파일로 단정하지 않는다. 원본 보존 자산, 사용 중인 vFolders, 패키지/Resources 의존성은 별도로 다뤄야 한다.
- 전체 테스트/새 배치 빌드, 실제 장시간 플레이/메모리 프로파일, 오디오 청감, WebGL 배포, 실제 클라우드 계정/서버 검증은 수행하지 않았다.
- 개선 보고서와 사용자/에이전트 역할 분담은 이후 별도 요청에서 작성한다.

## Git

- HEAD: 6c86d27(docs: 미커밋 사항 반영). 에이전트 커밋 없음.
- 후속 조사 시작 시 이미 vFolders Data.asset 변경과 미추적 .idea/가 있었다. 건드리지 않았다. .idea는 개발 도구 설정으로 Git 포함/ignore 정책 검토 후보다.
- 종료 직전 기존 vFolders Data.asset의 1줄 삭제, 미추적 .idea/, 앞선 작업 이력이 관측됐다. 에이전트가 추가한 추적 후보 파일은 두 작업 이력뿐이다.
