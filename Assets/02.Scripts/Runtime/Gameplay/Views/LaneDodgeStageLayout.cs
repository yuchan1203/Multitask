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

        [Header("성채 복도 연출 (비워 두면 해당 연출만 건너뛴다)")]
        [Tooltip("무대 전체 바닥(돌바닥). 슬롯 크기에 맞춰 늘어난다.")]
        public Sprite FloorSprite;
        [Tooltip("무대 가장자리의 성벽. 화살이 날아오는 두 쪽에 놓이고, 화살이 닿으면 꽂힌다.")]
        public Sprite WallSprite;
        [Tooltip("먼지. 칸을 옮길 때와 맞았을 때 피어오른다.")]
        public Sprite DustSprite;
        [Tooltip("불꽃. 방패에 화살이 맞을 때 튄다.")]
        public Sprite SparkSprite;
        [Tooltip("바람줄. 옆 레인을 아슬아슬하게 스칠 때 화살 방향으로 남는다.")]
        public Sprite GustSprite;

        [Header("세로 변형 (칸피하기 W/S·↑↓)")]
        [Tooltip("세로 변형일 때 보드 크기. 보드는 90도 돌아간다.")]
        public Vector2 VerticalBoardSizePx = new(380f, 95f);
        [Tooltip("세로 변형일 때 플레이어 크기.")]
        public Vector2 VerticalPlayerSizePx = new(28f, 68f);
    }
}
