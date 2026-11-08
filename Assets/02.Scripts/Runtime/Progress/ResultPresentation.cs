namespace Multitask.Progress
{
    public static class ResultPresentation
    {
        public static string FailureSummary(float survivedSeconds, int reachedGameCount, float bestSeconds, bool newBest)
        {
            string record = newBest ? "새 기록!" : $"최고 {bestSeconds:0.0}초";
            return $"버틴 시간 {survivedSeconds:0.0}초 - 게임 {reachedGameCount}/4\n{record}";
        }
    }
}
