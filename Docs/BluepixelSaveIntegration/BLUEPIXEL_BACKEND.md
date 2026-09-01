# bluepixel 웹 백엔드 — 유니티 게임 세이브 연동

이 파일 **하나만** 읽으면 된다. 유니티 코드는 대상이 아니다. 다른 채팅·저장소의 에이전트에게는 이 파일을 복사해 주면 된다.

의뢰인은 코드를 직접 리뷰하지 않는다. 실행·테스트하고 한국어로 보고한다. **publishable/public key·service role·토큰 원문을 git·이 파일·채팅에 붙이지 않는다.**

---

## 누가 무엇을 하나

유니티 게임(Roll Over It 2, Multitask 1)은 **별도 에이전트**가 만든다. 게임은 사이트에 임베드되지 않고 독립 배포된다(Multitask 1은 Unity WebGL 호스트).

bluepixel이 할 일:

1. 기존 Supabase Auth를 그대로 쓰고, **`game_saves` 테이블 + RLS + `updated_at` 트리거**만 추가한다.
2. 로그인한 마이페이지에 게임별 **연동 여부·마지막 저장 시각**만 보여 준다.

하지 말 것: 새 인증 서버, `save_data` JSON 해석/편집 UI, 기존 학생 테이블 개조, 기존 Auth 제공자 끄기, service role을 프론트에 넣기.

게임 클라이언트는 이미 로컬 세이브 + 설정 화면 로그인을 넣었다. 테이블·CORS·이메일 로그인이 준비되면 실연동만 하면 된다.

---

## 확정된 제품 규칙 (바꾸지 말 것)

사람이 2026-08-29에 정했다.

1. **게스트 플레이 허용.** 로그인 없이 게임을 할 수 있다. 클라우드 행은 **로그인한 뒤에만** 생긴다.
2. 충돌은 게임이 처리한다. bluepixel은 `save_data`를 해석하지 않는다. 행의 `updated_at`은 **항상 DB `now()`** 다. 클라이언트가 보낸 시각으로 덮지 않는다.

---

## 0단계 — 가장 먼저

연결이 끊겼을 수 있다. **확인 없이 새 저장소나 다른 Supabase 프로젝트를 만들지 않는다.**

1. 연결된 git이 **운영 중인 bluepixel 웹**이 맞는지.
2. Supabase MCP가 살아 있는지, 프로젝트 ID/이름이 운영과 같은지.
3. **Auth 제공자.** 이메일+비밀번호가 켜져 있는지. 꺼져 있고 Google만 있으면 게임을 이메일 로그인으로 맞출 수 없다. 작업을 멈추고 의뢰인에게 보고한다.
4. `auth.users`와 앱 프로필 테이블(`profiles` 등) 관계. 기존 RLS 패턴.
5. 이미 비슷한 세이브 테이블이 있으면 새로 만들지 말고 이 문서와 맞춰 보고한다.

운영 서비스다. 기존 테이블·기존 RLS·기존 유저 행을 바꾸거나 지우지 않는다. `game_saves`만 추가한다. 마이그레이션은 롤백 가능하게.

---

## 인증

- 주체: **이미 쓰는 Supabase Auth.** 커스텀 인증 서버 없음.
- 게임은 **로그인만** 한다. 회원가입·비번 재설정은 웹에서만.
- 게임은 같은 프로젝트 **URL + publishable/public key**로 GoTrue `grant_type=password`와 PostgREST를 직접 친다.
- Auth 요청에는 `apikey`만 사용하고, `game_saves` 요청에는 **유저 access token**을 조건부로 보낸다. 공개 키만으로 읽기/쓰기 불가.

이메일 확인(confirm)이 필수면, 미확인 계정이 게임에 로그인되는지도 보고에 적는다.

---

## 테이블 `game_saves`

커스텀 API 서버 없음. 게임이 REST로 이 테이블만 쓴다.

| 컬럼 | 타입 | 제약 | 설명 |
|---|---|---|---|
| `id` | UUID | PK, `gen_random_uuid()` | |
| `user_id` | UUID | `NOT NULL`, 기본값 `auth.uid()`, FK | 소유자. 클라이언트는 생략 |
| `game_id` | TEXT | `NOT NULL` | 아래 고정 문자열 |
| `save_data` | JSONB | `NOT NULL` | 게임 블롭. **웹은 해석하지 않음** |
| `updated_at` | TIMESTAMPTZ | `NOT NULL`, 기본값 `now()` | 서버 시각만 |

유니크: **`(user_id, game_id)`**. 한 유저·한 게임당 1행.

`user_id` FK 기본은 `auth.users(id) ON DELETE CASCADE`. 프로필 테이블이 있어도 `game_saves.user_id`는 **Auth uid**와 같아야 한다. 기존 유저 테이블을 바꾸지 않는다.

### game_id (철자·대소문자 고정)

| 게임 | game_id |
|---|---|
| Roll Over It 2 | `roll_over_it_2` |
| Multitask 1 | `multitask_1` |

### RLS (필수)

`authenticated`만, 본인 `user_id` 행만 CRUD. `anon`에 정책을 열지 않는다.

```sql
ALTER TABLE game_saves ENABLE ROW LEVEL SECURITY;

CREATE POLICY game_saves_select_own ON game_saves
  FOR SELECT TO authenticated
  USING (auth.uid() = user_id);

CREATE POLICY game_saves_insert_own ON game_saves
  FOR INSERT TO authenticated
  WITH CHECK (auth.uid() = user_id);

CREATE POLICY game_saves_update_own ON game_saves
  FOR UPDATE TO authenticated
  USING (auth.uid() = user_id)
  WITH CHECK (auth.uid() = user_id);

CREATE POLICY game_saves_delete_own ON game_saves
  FOR DELETE TO authenticated
  USING (auth.uid() = user_id);
```

정책·트리거 이름은 `game_saves_` 접두사. `authenticated`에 SELECT/INSERT/UPDATE/DELETE.

### `updated_at` 트리거

클라이언트가 보낸 `updated_at`은 무시한다.

```sql
CREATE OR REPLACE FUNCTION set_game_saves_updated_at()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  NEW.updated_at := now();
  RETURN NEW;
END;
$$;

CREATE TRIGGER game_saves_set_updated_at
  BEFORE INSERT OR UPDATE ON game_saves
  FOR EACH ROW EXECUTE FUNCTION set_game_saves_updated_at();
```

PostgreSQL 버전에 따라 `EXECUTE FUNCTION` 대신 `EXECUTE PROCEDURE`일 수 있다. 프로젝트 관례를 따른다.

### 게임이 쓰는 REST

- 조회: `GET /rest/v1/game_saves?select=save_data,updated_at&game_id=eq.<game_id>&limit=1`
  `user_id` 필터 불필요. RLS가 본인만. 0건 또는 1건.
- 저장: `POST /rest/v1/game_saves?on_conflict=user_id,game_id`  
  헤더 `Prefer: resolution=merge-duplicates,return=representation`  
  body: `{ "game_id": "...", "save_data": { ... } }`  
  `user_id`·`updated_at` 넣지 않음.

---

## `save_data` (불투명)

bluepixel은 JSON을 **저장·반환만** 한다. 마이페이지는 `game_id`와 `updated_at`만 쓴다. 스키마를 TS 타입으로 재정의하거나 편집 UI를 만들지 않는다.

Multitask 1 (`game_id = multitask_1`)이 넣는 형태는 참고용이다. 필드 이름을 바꾸면 게임이 깨진다.

```json
{
  "v": 1,
  "clientUpdatedAt": 0,
  "difficulties": [
    { "sourceId": 1, "plays": 0, "clears": 0 },
    { "sourceId": 2, "plays": 0, "clears": 0 },
    { "sourceId": 3, "plays": 0, "clears": 0 },
    { "sourceId": 4, "plays": 0, "clears": 0 },
    { "sourceId": 5, "plays": 0, "clears": 0 },
    { "sourceId": 6, "plays": 0, "clears": 0 }
  ],
  "actionRightShift": "Numpad0",
  "actionSpace": "Space",
  "effectsVolume": 0.65,
  "effectsEnabled": true,
  "highContrast": false,
  "fullscreen": false,
  "resolutionIndex": 1
}
```

Roll Over It 2는 같은 테이블에 `game_id = roll_over_it_2`로 다른 JSON을 둘 수 있다. 이번 단계에서 그 JSON을 정하지 않는다.

---

## CORS (WebGL)

Multitask 1 웹 호스트는 Phase 21에서 확정한다. Unity Play/로컬 웹 서버 origin을 먼저 검증하고, 실제 배포 origin만 허용한다.

Supabase Authentication URL Configuration에 실제 origin을 넣는다. 브라우저로 한 번 확인한다. `*`로 열지 않는다. Windows 빌드는 CORS와 무관하다. 에디터 확인이 필요하면 localhost만 추가한다.

---

## 마이페이지 UI (최소)

로그인한 유저 화면(마이페이지 등)에 게임당 한 줄:

| 표시 | 규칙 |
|---|---|
| 이름 | `multitask_1` → Multitask 1, `roll_over_it_2` → Roll Over It 2 |
| 연동 | 해당 `game_id` 행 있으면 연동됨, 없으면 아직 없음 |
| 마지막 저장 | `updated_at` (사용자 시간대) |

`save_data`를 화면에 출력하지 않는다. 관리자가 다른 학생 세이브를 고치는 기능은 이번 범위가 아니다. 조회는 로그인한 본인 세션만.

---

## 검증 (테스트 계정만)

1. 계정 A로 `multitask_1` 행 upsert.
2. 계정 B로 로그인하면 A의 행이 SELECT되지 않음.
3. B가 A의 `id`로 UPDATE/DELETE 시도 → 거부.
4. 타인 UUID를 `user_id`로 INSERT → 거부.
5. upsert 후 `updated_at`이 서버 시각. 클라이언트가 보낸 과거 시각이 남으면 트리거 실패.
6. 마이페이지 시각이 그 행과 같음.

학생 실계정에 테스트 행을 남기지 않는다. 키·토큰 원문은 보고서에 적지 않는다.

---

## 작업 후 의뢰인에게 보고할 것

이 표의 **채움 여부**만. publishable/public key 원문은 비밀 채널로 게임 쪽에 넘기고, 보고에는 “전달했는지”만 적는다.

| 항목 | 적을 것 |
|---|---|
| Supabase 프로젝트 URL | |
| publishable/public key | 원문 금지. 게임 에이전트에게 전달했는지 예/아니오 |
| Auth 제공자 | 이메일+비밀번호 켜짐 여부 |
| 이메일 확인 필수 여부 | |
| `user_id` FK 대상 | 예: `auth.users` |
| `game_saves` + RLS + 트리거 | 완료 여부 |
| CORS origin 목록 | |

---

## 결과물 체크리스트

- [ ] 0단계: 저장소·Supabase 프로젝트·Auth 제공자 확인
- [ ] `game_saves` 마이그레이션 + RLS + `updated_at` 트리거
- [ ] CORS
- [ ] 마이페이지 연동 시각 (최소)
- [ ] RLS 검증 (테스트 계정)
- [ ] 의뢰인 보고 (URL, 전달 여부, Auth, CORS). **키 원문 없음**
