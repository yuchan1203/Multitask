using UnityEngine;

namespace Multitask.UI
{
    /// <summary>
    /// 설정 화면 버튼은 동작 이름이 아니라 현재 값을 말한다. 포맷을 한곳에 모아
    /// 화면을 만드는 쪽과 갱신하는 쪽이 같은 문자열을 쓰게 한다.
    /// </summary>
    public static class SettingsLabelPresentation
    {
        public const string DefaultResolutionLabel = "1920 x 1080";

        public static string Volume(float volume)
        {
            return $"효과음 {Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f)}%";
        }

        public static string MusicVolume(float volume)
        {
            return $"배경음악 {Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f)}%";
        }

        public static string Effects(bool enabled)
        {
            return enabled ? "효과음 켜짐" : "효과음 꺼짐";
        }

        public static string Fullscreen(bool fullscreen)
        {
            return fullscreen ? "전체 화면" : "창 모드";
        }

        public static string Resolution(string resolutionLabel)
        {
            return $"해상도 {(string.IsNullOrEmpty(resolutionLabel) ? DefaultResolutionLabel : resolutionLabel)}";
        }
    }
}
