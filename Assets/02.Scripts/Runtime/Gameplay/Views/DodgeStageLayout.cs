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
        [Tooltip("플레이어가 맞았을 때의 그림. 없으면 붉게 물든다.")]
        public Sprite PlayerHitSprite;

        [Header("도로 연출 (비워 두면 해당 연출만 건너뛴다)")]
        [Tooltip("무대 전체 도로(아스팔트와 차선). 슬롯 크기에 맞춰 늘어난다. 이 그림이 있어야 인도 연출이 켜진다.")]
        public Sprite RoadSprite;
        [Tooltip("인도. 플레이어가 선 가장자리에는 넓게, 반대쪽에는 좁게 놓인다. 연석이 위쪽에 그려진 그림을 쓴다.")]
        public Sprite SidewalkSprite;
        [Tooltip("깃털. 맞았을 때 흩날린다.")]
        public Sprite FeatherSprite;
        [Tooltip("쾅 하는 불꽃. 맞았을 때 튄다.")]
        public Sprite SparkSprite;
        [Tooltip("바람줄. 차가 아슬아슬하게 스칠 때 진행 방향으로 남는다.")]
        public Sprite GustSprite;
    }
}
