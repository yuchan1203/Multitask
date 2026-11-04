using Multitask.Data;
using UnityEngine;

namespace Multitask.Progress
{
    /// <summary>Text of the difficulty screen (GAME_DESIGN_SPEC §11): the detail card and the locked message.</summary>
    public static class DifficultyProgressPresentation
    {
        // Labels are bold and the values start at one column so the card reads as a table.
        private const string ValueColumn = "<pos=36%>";

        public static string FormatDetail(DifficultyDefinition difficulty, int plays, int clears, float bestClearHealth, float bestSeconds)
        {
            float health = difficulty != null ? difficulty.StartingHealth : 0f;
            float seconds = difficulty != null ? difficulty.FullRunSeconds : 0f;
            float speed = difficulty != null ? difficulty.ObjectSpeedMultiplier : 1f;
            return FormatDetail(health, seconds, speed, plays, clears, bestClearHealth, bestSeconds);
        }

        public static string FormatDetail(float health, float seconds, float speed, int plays, int clears, float bestClearHealth, float bestSeconds)
        {
            return Rules(health, seconds, speed)
                   + $"\n{Row("플레이", $"{plays}회")}"
                   + $"\n{Row("클리어", $"{clears}회")}"
                   + $"\n{Row("클리어 시 최고 체력", FormatBestClearHealth(bestClearHealth, health))}"
                   + $"\n{Row("최고 생존 기록", bestSeconds > 0f ? $"{bestSeconds:0.#}초" : "기록 없음")}";
        }

        public static string FormatLockedDetail(DifficultyDefinition difficulty, string previousName)
        {
            float health = difficulty != null ? difficulty.StartingHealth : 0f;
            float seconds = difficulty != null ? difficulty.FullRunSeconds : 0f;
            float speed = difficulty != null ? difficulty.ObjectSpeedMultiplier : 1f;
            return Rules(health, seconds, speed) + "\n\n" + FormatLockedMessage(previousName);
        }

        public static string FormatLockedMessage(string previousName)
        {
            return string.IsNullOrEmpty(previousName)
                ? "이전 난이도를 클리어하세요"
                : $"{previousName}을(를) 클리어하면 열립니다";
        }

        /// <summary>The best health left after a clear, as "left / starting", or "기록 없음" when there is none.</summary>
        public static string FormatBestClearHealth(float bestClearHealth, float startingHealth)
        {
            return bestClearHealth > 0f
                ? $"{Mathf.CeilToInt(bestClearHealth)} / {Mathf.CeilToInt(startingHealth)}"
                : "기록 없음";
        }

        public static string FormatLocked(string displayName)
        {
            return $"{displayName} | 잠김\n이전 난이도를 클리어하세요";
        }

        private static string Rules(float health, float seconds, float speed)
        {
            return $"{Row("기본 체력", $"{health:0}")}\n{Row("버텨야 하는 시간", $"{seconds:0}초")}\n{Row("물체 속도", $"{speed:0.##}배")}";
        }

        private static string Row(string label, string value) => $"<b>{label}</b>{ValueColumn}{value}";
    }
}
