# Supabase 비밀값 (게임 클라이언트)

publishable/public key와 프로젝트 URL은 git에 올리지 않는다.

1. Unity 메뉴: `Create → Multitask → Supabase Config`
2. 에셋을 `Assets/Multitask/Resources/SupabaseSecrets.asset`으로 저장
3. bluepixel 쪽에서 받은 프로젝트 URL과 publishable/public key를 붙인다
4. 이 파일은 `.gitignore`에 있다

에셋이 없거나 값이 비어 있으면 로그인은 “클라우드에 연결하지 못했습니다”로 끝난다. 게스트 플레이와 로컬 세이브는 그대로 동작한다.
