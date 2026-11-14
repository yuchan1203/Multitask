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
        [Tooltip("플레이어가 맞았을 때의 그림. 없으면 붉게 물든다.")]
        public Sprite PlayerHitSprite;

        [Header("수영장 연출 (비워 두면 해당 연출만 건너뛴다)")]
        [Tooltip("물결 링. 칸을 옮길 때와 지느러미 뒤에 퍼진다.")]
        public Sprite RippleSprite;
        [Tooltip("물보라. 아슬아슬하게 지나갈 때와 맞았을 때 튄다.")]
        public Sprite SplashSprite;
        [Tooltip("거품. 맞았을 때 떠오른다.")]
        public Sprite BubbleSprite;
        [Tooltip("수면에 일렁이는 빛무늬. 두 겹이 서로 반대로 천천히 흐른다.")]
        public Sprite CausticsSprite;
    }
}
