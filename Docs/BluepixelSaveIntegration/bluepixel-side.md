# [bluepixel 담당 에이전트용] 유니티 게임 세이브 연동

> **다른 채팅의 웹 백엔드 에이전트에게는 [`BLUEPIXEL_BACKEND.md`](BLUEPIXEL_BACKEND.md)만 복사한다.** 이 파일은 유니티 저장소 내부용이다.

## 이 문서의 대상

이 문서는 **bluepixel 웹서비스를 개발 중인 에이전트**를 위한 것이다. 유니티 게임(Roll Over It 2, Multitask 1) 코드는 대상이 아니다.

공통 스펙은 **[`api-contract.md`](api-contract.md)를 먼저** 읽고 그대로 따른다. 테이블명, 컬럼, RLS, `game_id`, newer-wins, 비밀값 기입 규칙을 여기서 재정의하지 않는다.

게임 에이전트에게 넘길 산출물은 이 문서가 아니라 **채워진 `api-contract.md` §5**다.

---

## 작업 방식

의뢰인은 생성된 코드를 직접 읽거나 리뷰하지 않는다.

- 작성한 뒤 실제로 실행·테스트하고, 확인 근거를 한국어로 남긴다.
- bluepixel은 **이미 학생/관리자 계정과 데이터가 있는 운영 서비스**다. 기존 테이블·기존 RLS·기존 Auth 설정을 바꾸지 않는다. `game_saves`만 추가한다.
- 스키마 변경은 되돌릴 수 있는 마이그레이션으로 한다. 적용 전에 백업 또는 마이그레이션 파일로 롤백 경로를 남긴다.
- **배포·DB 적용 후 보고는 생략하지 않는다.** 무엇을 했는지 / 왜 / 무엇을 확인했는지 / 남은 위험을 적는다.
- 기존 유저 행을 지우거나, 다른 기능(예: 초등 사칙연산)의 테이블을 재사용·개조하지 않는다.

---

## 0단계: 접근 권한과 Auth 확인 (가장 먼저)

코드베이스와 Supabase에 연결되어 있다고 알려져 있으나, 끊겼을 수 있다. **확인 없이 새 저장소나 다른 Supabase 프로젝트를 만들지 않는다.**

확인할 것:

1. 연결된 git 저장소가 bluepixel 웹서비스가 맞는지.
2. Supabase MCP가 살아 있는지, 프로젝트 ID/이름이 운영 프로젝트와 같은지.
3. **Authentication 제공자.** 이메일+비밀번호가 켜져 있는지. 꺼져 있고 Google 등만 있으면 `api-contract.md` §1을 수정하고 의뢰인에게 보고한 뒤, 게임 쪽 이메일 로그인을 진행시키지 않는다.
4. `auth.users`와 앱이 쓰는 프로필 테이블 이름, 기존 RLS 패턴.
5. 이미 게임 세이브와 비슷한 테이블이 있으면 새로 만들지 말고 계약서와 맞춰 보고한다.

연결이 없거나 대상이 틀리면 작업을 멈추고, 필요한 저장소/프로젝트 이름을 구체적으로 적어 보고한다.

---

## 프로젝트 개요

- 유니티 게임은 bluepixel 사이트에 임베드되지 않는다. 독립 배포(Multitask 1은 itch.io WebGL 포함)다.
- bluepixel이 할 일은 (1) **Supabase에 `game_saves` + RLS + `updated_at` 트리거** (2) **마이페이지에 게임별 연동 시각 표시**다.
- 새 인증 시스템을 만들지 않는다. 기존 Supabase Auth를 그대로 쓴다.
- `save_data` JSON은 **열거나 편집하는 UI를 만들지 않는다.** 내용은 게임 전용이다.

게스트로 게임을 하는 학생은 이 테이블에 행이 없다. 로그인한 뒤에만 행이 생긴다 (`api-contract.md` §4).

---

## 해야 할 작업

### 1. 기존 구조 파악

- 유저 식별자가 `auth.users.id`와 어떻게 연결되는지 (보통 `profiles.id = auth.uid()`).
- 기존 기능이 Supabase 클라이언트를 쓰는 방식, 마이그레이션 폴더, 네이밍. 새 스타일을 도입하지 않는다.
- Auth 이메일 확인(confirm)이 필수인지. 미확인 계정이 게임에 로그인할 수 있는지도 기록한다. 확인 필수면 계약서에 한 줄을 추가하고 게임 에이전트가 오류 메시지를 맞출 수 있게 한다.

### 2. DB 스키마 추가

`api-contract.md` §2의 컬럼·유니크·RLS·트리거를 마이그레이션으로 만든다.

필수:

- `user_id uuid NOT NULL DEFAULT auth.uid()` + FK (`auth.users` 또는 확인된 동등 대상) `ON DELETE CASCADE`
- `UNIQUE (user_id, game_id)`
- RLS 활성화, `authenticated`만 본인 행 CRUD. `anon` 없음
- `updated_at`은 트리거로만 갱신
- 기존 테이블/정책/함수 이름과 충돌하지 않게 트리거·정책 이름을 `game_saves_` 접두사로 둔다

GRANT: `authenticated`에 SELECT/INSERT/UPDATE/DELETE. 게임은 유저 JWT로 호출한다.

완료 후 `api-contract.md` §5를 채운다. **anon key 원문은 계약서에 적지 않는다.** 의뢰인에게 “전달 완료 여부”와, 게임 에이전트가 받을 비밀 채널을 보고한다.

### 3. CORS

Multitask 1 WebGL이 itch 임베드에서 GoTrue·PostgREST를 호출한다. Supabase 프로젝트에 다음을 허용한다 (실제 임베드 origin을 브라우저 개발자 도구로 한 번 확인해서 정확히 넣는다).

- itch 임베드 origin (예: `https://html-classic.itch.zone`)
- 필요하면 `https://*.itch.io`
- 로컬 확인용 localhost (에디터/로컬 웹 서버를 쓸 때만)

Windows 빌드는 CORS가 필요 없다. CORS를 과하게 `*`로 열지 않는다.

§5의 “CORS에 허용한 origin”에 실제 목록을 적는다.

### 4. 웹사이트 연동 상태 표시

로그인한 유저의 마이페이지(또는 기존 계정 화면에 맞는 자리)에 작은 섹션을 추가한다.

게임마다 한 줄:

| 표시 | 출처 |
|---|---|
| 게임 이름 | `roll_over_it_2` → Roll Over It 2, `multitask_1` → Multitask 1 |
| 연동 상태 | 해당 `game_id` 행이 있으면 연동됨, 없으면 아직 없음 |
| 마지막 저장 | 행의 `updated_at` (사용자 시간대) |

- `save_data`를 화면에 출력하거나 JSON 편집기를 만들지 않는다.
- 관리자가 다른 학생 세이브를 웹에서 고치는 기능은 이번 범위가 아니다.
- 조회는 로그인한 본인 세션으로만. service role을 브라우저에 넣지 않는다.

### 5. 검증

운영 데이터가 아닌 **테스트 계정**으로만 한다.

1. 계정 A로 `game_saves`에 `game_id = multitask_1` 행을 넣는다 (대시보드 또는 웹 클라이언트로 upsert).
2. 같은 브라우저에서 계정 B로 로그인하면 A의 행이 SELECT되지 않는지.
3. 계정 B가 A의 `id`로 UPDATE/DELETE를 시도해 거부되는지.
4. `user_id`를 타인 UUID로 INSERT 시도 → RLS 또는 CHECK에 막히는지.
5. upsert 후 `updated_at`이 서버 시각으로 바뀌는지. 클라이언트가 보낸 과거 시각이 남으면 트리거가 잘못된 것이다.
6. 마이페이지의 연동 시각이 그 행과 같은지.

근거(쿼리 결과 요약, 정책 이름, 스크린샷 경로)를 보고서에 남긴다. 토큰·키 원문은 남기지 않는다.

---

## 결과물

- [ ] 0단계 접근·Auth 제공자·FK 대상 보고
- [ ] 기존 구조 메모 (마이그레이션 위치, 프로필 테이블명, 이메일 확인 정책)
- [ ] `game_saves` 마이그레이션 + RLS + `updated_at` 트리거
- [ ] CORS origin 설정
- [ ] `api-contract.md` §5 채움 (키 원문 제외, 전달 여부만)
- [ ] 마이페이지 연동 상태 UI (최소)
- [ ] RLS·upsert 검증 보고
- [ ] 게임 에이전트가 알아야 할 것은 계약서 §5로만 전달된다는 최종 요약

---

## 하지 말 것

- 게임 `save_data` 스키마를 bluepixel 타입으로 재정의
- 학생 실계정으로 테스트 행을 남긴 채 방치. 테스트 행은 테스트 계정에서만, 끝나면 삭제하거나 남겨도 되는지 보고
- service role 키를 프론트엔드·게임 계약서에 복사
- 기존 Auth 제공자를 게임 때문에 끄기
