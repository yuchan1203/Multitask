using Multitask.Data;

namespace Multitask.Minigames
{
    public interface IMinigameModule
    {
        MinigameDefinition Definition { get; }
        bool IsInitialized { get; }
        bool IsRunning { get; }

        void Initialize(MinigameContext context);
        void StartGame();
        void StopGame();
        void ResetGame();
    }
}
