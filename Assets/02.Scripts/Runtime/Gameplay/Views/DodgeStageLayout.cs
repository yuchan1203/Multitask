using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Dodge: the player slides along the bottom (or right) edge while hazards fall. Prefab: DodgeStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class DodgeStageLayout : MinigameStageLayout
    {
        [Header("피하기")]
        [Tooltip("피하기 큰 탄 그림.")]
        public Sprite HeavySprite;
        [Tooltip("탄이 오기 전에 깜빡이는 예고 표시.")]
        public Sprite WarningSprite;
    }
}
