using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Enter target: the player moves into a shrinking target. Prefab: EnterTargetStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class EnterTargetStageLayout : MinigameStageLayout
    {
        [Header("들어가기")]
        [Tooltip("들어가기 목표.")]
        public StageSprite Target;
        [Tooltip("들어가기 플레이어 상태 그림(평소, 실패, 성공).")]
        public Sprite[] PlayerSprites = System.Array.Empty<Sprite>();
        [Tooltip("들어가기 목표 카운트다운 그림(남은 초가 많은 것부터).")]
        public Sprite[] TargetSprites = System.Array.Empty<Sprite>();
    }
}
