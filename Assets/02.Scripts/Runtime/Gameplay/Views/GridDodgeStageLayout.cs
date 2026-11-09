using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Grid dodge: the player steps between cells of a grid. Prefab: GridDodgeStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class GridDodgeStageLayout : MinigameStageLayout
    {
        [Header("칸피하기XY")]
        [Tooltip("칸피하기XY 테두리.")]
        public StageSprite Border;
        [Tooltip("칸피하기XY 격자 바닥 판.")]
        public StageSprite Board;
    }
}
