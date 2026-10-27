namespace Multitask.Cloud
{
    public static class CloudUserMessages
    {
        public const string Guest = "로그인하지 않음";
        public const string LoggedIn = "로그인했습니다";
        public const string LoggedOut = "로그아웃했습니다";
        public const string NoCloudRow = "클라우드에 없음";

        public static string RememberSession(bool enabled) =>
            enabled ? "로그인 유지: 켬" : "로그인 유지: 끔";

        public static string For(CloudKind kind)
        {
            return kind switch
            {
                CloudKind.InvalidCredentials => "이메일 또는 비밀번호가 올바르지 않습니다",
                CloudKind.Timeout => "클라우드 응답이 늦습니다. 로컬 진행은 저장됐습니다",
                CloudKind.SessionExpired => "다시 로그인하세요",
                CloudKind.Server => "클라우드에 저장하지 못했습니다",
                CloudKind.NotConfigured => "클라우드에 연결하지 못했습니다",
                CloudKind.Network => "클라우드에 연결하지 못했습니다",
                CloudKind.Parse => "클라우드에 연결하지 못했습니다",
                CloudKind.UnsupportedVersion => "새 버전의 클라우드 세이브입니다. 게임을 업데이트하세요",
                _ => "클라우드에 연결하지 못했습니다"
            };
        }

        public static string Status(bool signedIn, string email, string lastSync)
        {
            if (!signedIn)
            {
                return Guest;
            }

            string who = string.IsNullOrWhiteSpace(email) ? LoggedIn : email.Trim();
            string sync = string.IsNullOrWhiteSpace(lastSync) ? NoCloudRow : lastSync;
            return who + " | " + sync;
        }
    }
}
