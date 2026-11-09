using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Lane dodge: the player moves between lanes of a board. Prefab: LaneDodgeStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class LaneDodgeStageLayout : MinigameStageLayout
    {
        [Header("칸피하기")]
        [Tooltip("칸피하기 보드(길).")]
        public StageSprite Board;
        [Tooltip("플레이어가 맞았을 때의 그림. 없으면 붉게 물든다.")]
        public Sprite PlayerHitSprite;
        [Tooltip("탄이 오기 전에 깜빡이는 예고 표시.")]
        public Sprite WarningSprite;

        [Header("세로 변형 (칸피하기 W/S·↑↓)")]
        [Tooltip("세로 변형일 때 보드 크기. 보드는 90도 돌아간다.")]
        public Vector2 VerticalBoardSizePx = new(380f, 95f);
        [Tooltip("세로 변형일 때 플레이어 크기.")]
        public Vector2 VerticalPlayerSizePx = new(28f, 68f);
    }
}
