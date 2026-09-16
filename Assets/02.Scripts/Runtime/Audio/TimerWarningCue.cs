namespace Multitask.Audio
{
    /// <summary>
    /// Last 3 seconds of a running stage (next minigame or run end) play one warning.
    /// </summary>
    public static class TimerWarningCue
    {
        public const float WindowSeconds = 3f;

        public static bool ShouldPlay(float remainingTime) => remainingTime <= WindowSeconds;
    }
}
