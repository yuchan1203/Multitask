# 작업 내역서: Unity 연결 및 프로젝트 현황 조사

- 완료 시각: 2026-09-16 12:28:29 KST
- 작업자: Codex
- 요청: Unity 플러그인/CLI 연결을 먼저 확인하고 폴더, 불필요한 파일, 씬/프리팹, 코드 결함 및 리팩토링 여지를 분석. 사용자 에디터 작업과 에이전트 작업을 구분하는 개선 보고서는 아직 작성하지 않음.
- 상태: 완료 (현황 조사 범위)

## 결정

- 현재 사용자 요청과 GAME_DESIGN_SPEC.md를 기준으로 분석했다. 제품 코드, 에셋, 패키지, 설정을 수정하지 않았다.
- 활성 Unity CLI 스킬을 읽고 기존 Pipeline을 통해 열린 에디터를 조회했다. 추가 설치, 업그레이드, MCP 설정 변경은 필요하지 않았다.
- 개선 계획/역할 분담 보고서는 보류했다. 이 파일은 AGENTS.md와 Worklogs/README.md에 따른 필수 조사 이력이다.
- LFS 복원, 경로 수정, 파일 정리, 프리팹/씬 생성은 수행하지 않았다.

## 변경 내용

- 추가: 이 작업 이력 1개.
- Unity Test Runner는 무시되는 Temp 영역에 진단 결과를 기록했다. 게임 코드와 자산은 변경하지 않았다.

## 검증

### 연결과 구조

- Unity CLI 1.0.0-beta.9, Unity Editor 6000.3.22f1, com.unity.pipeline 0.6.0-exp.1 연결 성공. 프로젝트 버전과 열린 에디터 버전 일치. 에디터 상태 ready, Play mode stopped. 노출 명령 149개.
- 활성 씬: Assets/01.Scenes/Main.unity. Main Camera와 MultitaskCore 두 루트만 존재. 조사 전후 isDirty=false, rootCount=2.
- Assets의 씬은 총 3개: 제품 Main, 300Mind Demo Scene, URP2DSceneTemplate. 실제 빌드의 활성 씬은 Main 하나. 프리팹 0개. 03.Prefabs/05.Animations는 빈 폴더.
- 런타임 C# 81개/12,762줄, 테스트 C# 12개, 프로젝트 Editor C# 3개. Runtime과 EditMode/PlayMode 테스트 asmdef가 분리돼 있다.
- 데이터는 난이도 6개, 가족 11개, 변형 30개. 게임 SVG는 63개.
- Assets 파일/폴더의 누락 meta 0개, 대응 파일 없는 meta 0개, 중복 GUID 0개.
- 활성 씬 컴포넌트와 07.Datas ScriptableObject 등 63개 객체의 참조 속성 538개 조사. 누락 스크립트는 없고 오디오 참조 24개가 유효 객체로 해석되지 않았다.

### 확인한 문제와 근거

- **로컬 LFS 자산 미복원:** git lfs ls-files 160개 중 포인터 159개, 실체 1개. Assets 포인터 90개, Docs 포인터 69개. 게임 오디오 27개 모두 포인터 텍스트다. 에디터 GameAudioService의 유효 음악/효과음 수는 각각 0/0(기대 7/17). GUID 경로는 현재 Sounds 경로로 해석되므로 우선 실제 파일 복원 문제다. 원격 LFS 객체 존재 여부와 복원 가능성은 미검증.
- **폴더 이동 후 경로 불일치:** README, PROJECT_STRUCTURE, 현재 문서 인덱스, 테스트, Phase2VisualAssetSetup, 조합 검증 PowerShell에 Assets/Multitask 경로가 남아 있다. 현재 글로벌 Build Settings의 Main 경로는 정상이다. Web Build Profile의 이전 경로는 PlayerSettings 템플릿 문자열에 남아 있으며, 별도 씬 목록을 덮어쓰지는 않는다.
- **Test Runner 재현:** 연결된 고정 버전 에디터에서 CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants 1종 실행. 0 통과/1 실패. 이전 DifficultyFolder에서 기대 6개, 실제 0개(CoreEditModeTests.cs:1212). 전체 테스트 실패 수로 확대 해석하지 않는다.
- **키 리맵 충돌:** InputRouter.cs:148의 AlternateControlFor는 Numpad0와 Digit0를 서로 별칭 처리한다. ActionKeyMap.cs:53은 enum 값의 동일성만 검사한다. 에디터에서 격리된 상태로 B=Digit0 배정을 확인한 결과 A=Numpad0/B=Digit0 배정이 허용되고 두 물리 입력 집합이 같았다. 실제 사용자 배정은 finally에서 복원했다. 기존 InputRouter 테스트도 별칭을 기대하므로 기본 키 정책과 테스트의 일치 여부를 정리해야 한다.
- **풀 수명 관리:** M3GameController.cs:399는 조합 재생성 시 템플릿 자식들을 삭제한다. PoolService의 available/origins는 템플릿별 항목을 해제하는 경로가 없다. 임시 객체로 Rent→Return→원본 삭제를 20회 실행한 결과 템플릿 버킷 20개, 인스턴스 매핑 20개, 비활성 객체 20개가 남았다. 진단 객체는 finally에서 전부 제거했고 Main은 dirty가 되지 않았다. 실제 장시간 플레이의 메모리 증가량을 프로파일링한 결과는 아니다.
- **UI 참조 누적 위험:** GameUiPresenter.baseGraphicColors는 재생성된 Graphic을 계속 추가하고 파괴된 항목을 제거하지 않는다. 코드 확인 사항이며 별도 장시간 프로파일링은 하지 않았다.
- **효과음 제어 범위:** GameSettingsService.cs:131은 효과음 설정으로 AudioListener.volume을 변경한다. 음악 소스도 같은 전체 볼륨의 영향을 받는 구조다. 음원이 미복원돼 청감 검증은 하지 않았다.
- **클라우드 지연 응답 위험:** CloudSyncService의 로그인/토큰 갱신/GET 콜백에 로그아웃 및 새 세션을 구별하는 세대 검사/취소 처리가 없다. 이전 응답이 세션 또는 저장 상태에 뒤늦게 적용될 수 있다. ApplyCloudSettings는 현재 진행 상태 확인 없이 모듈을 재생성한다. 코드 검토에서 찾은 위험이며 실제 서버/네트워크 재현은 하지 않았다. 현재 AssetDatabase에서 SupabaseConfig 자산은 발견되지 않았다.

### 유지할 부분과 리팩토링 여지

- 현재 자산을 로드해 실제 CombinationGenerator를 5,000개 시드에서 실행: 유효성 위반 0건, 변형 30개 모두 관측. 이 검사는 충돌과 도달성 검사이며 선택 분포의 통계적 무편향성이나 플레이 감각까지 증명하지 않는다.
- Gameplay/Input/Session/Progress/Cloud/UI 책임 구분, 순수 모델, ScriptableObject 데이터, 이벤트 해제, 객체 풀, 테스트 기반은 이미 있다. 전면 재작성보다는 경계와 수명 관리 보강이 적합하다.
- M3UiFactory와 MinigameModuleFactory가 화면과 미니게임 뷰를 절차적으로 조립한다. 단일 씬 자체만으로 결함은 아니지만 에디터 배치/프리팹 편집에 제약이 크다. UI 화면/공통 슬롯/가족별 뷰의 프리팹화와 바인딩 구조가 우선 검토 대상이다.
- MinigameDefinition의 Prefab/StartAction/SelectionWeight 공개값은 프로젝트 실행 코드에서 소비되지 않는다. Inspector에서 값을 바꿔도 현재 생성/선택 코드에 반영되지 않는 필드다. Prefab만 생성해서 연결하는 것으로 이행이 끝나지 않는다.
- M3/Phase2/verticalSlice 명칭과 테스트용 Runtime/Validation 코드가 현재 제품 코드에 남아 있다. 런타임과 검증 전용 구성 분리 후보다.
- 메인 씬의 재귀 의존성에 포함되지 않은 게임 SVG 13개, SFX 3개(miss.wav, spawn.wav, stage-clear.wav)를 확인했다. spawn과 target-object-spawn은 동일 LFS 객체를 가리킨다. 원본 보존/도구용 자산일 수 있으므로 즉시 삭제 대상으로 확정하지 않았다.
- Main의 직렬화 의존성에 ThirdParty 자산은 없었다. 300Mind 데모/폰트/UI 원본, Casual Game Sounds 원본은 별도 보관 후보이고, vFolders는 실제 에디터 도구이므로 이를 근거로 불필요하다고 단정하지 않는다. 코드/패키지/Resources/전역 설정 의존성은 단순 씬 의존성 밖에도 존재한다.
- Library/Temp/Logs/Builds는 로컬 자동 생성 폴더이고 Git 추적 대상이 아니다. 추적 중인 자동 생성 slnx는 정리 후보다. Docs 역사 스냅샷과 SourceAudit는 보존 자료이며 삭제/수정하지 않았다.

## 남은 위험과 다음 작업

- 이번 검사는 전반 현황 파악이다. 전체 회귀 테스트, 새 배치 컴파일/빌드, 실제 장시간 플레이, WebGL/itch 환경, 클라우드 서버 동작 검증은 수행하지 않았다.
- 전체 테스트를 열린 에디터에서 바로 돌리지 않았다. 자산/경로 문제가 확인됐고 CloudSaveEditModeTests는 실제 CloudSessionStore PlayerPrefs를 지우는 setup/teardown을 사용하므로 추가 검증은 격리된 환경을 마련하는 것이 적합하다.
- 기능 변경과 역할 분담 문서 작성은 사용자 후속 요청 범위에서 진행한다. 우선 자산 복원 및 검증 경로 정상화가 필요하고, 그 뒤 에디터 작업을 지원할 프리팹 생성/바인딩 경계를 설계할 수 있다.

## Git

- 조사 시작 HEAD: fba40aa(refactor: 폴더 구조 알기 쉽게 변경). Main.unity와 vFolders Data.asset에 기존 미커밋 변경이 있었다.
- 조사 중 외부에서 HEAD가 6c86d27(docs: 미커밋 사항 반영)로 변경됐고 기존 두 변경은 커밋에 포함된 상태가 됐다. 에이전트가 커밋하거나 되돌린 변경은 없다.
- 작업 이력 추가 직전 git status --short는 깨끗했다. 에이전트의 최종 추가 파일은 이 작업 이력 하나이며 커밋은 만들지 않았다.
