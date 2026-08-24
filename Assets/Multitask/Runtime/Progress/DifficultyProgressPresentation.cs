using Multitask.Data;

namespace Multitask.Progress
{
    public static class DifficultyProgressPresentation
    {
        public static string FormatUnlocked(DifficultyDefinition difficulty, int plays, int clears)
        {
            string name = difficulty != null ? difficulty.DisplayName : "난이도";
            float health = difficulty != null ? difficulty.StartingHealth : 0f;
            float seconds = difficulty != null ? difficulty.FullRunSeconds : 0f;
            return FormatUnlocked(name, health, seconds, plays, clears);
        }

        public static string FormatUnlocked(string displayName, float health, float seconds, int plays, int clears)
        {
            return $"{displayName}\nHP {health:0} | {seconds:0}초\n플레이 {plays} · 클리어 {clears}";
        }

        public static string FormatLocked(DifficultyDefinition difficulty)
        {
            string name = difficulty != null ? difficulty.DisplayName : "난이도";
            return FormatLocked(name);
        }

        public static string FormatLocked(string displayName)
        {
            return $"{displayName} | 잠김\n이전 난이도를 클리어하세요";
        }
    }
}
