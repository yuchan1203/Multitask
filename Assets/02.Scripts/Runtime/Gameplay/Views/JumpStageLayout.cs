using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Jump: a blob runs a meadow and hops spikes; coins heal. All balance values are public fields here. Prefab: JumpStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class JumpStageLayout : MinigameStageLayout
    {
        [Header("점프")]
        [Tooltip("플레이어가 맞았을 때의 그림. 없으면 붉게 물든다.")]
        public Sprite PlayerHitSprite;
        [Tooltip("점프 선수 그림: 달리기 프레임들 다음에 오르는 중, 내려오는 중 순서.")]
        public Sprite[] PlayerSprites = System.Array.Empty<Sprite>();
        [Tooltip("땅 타일 원본(비활성). 모듈이 바닥을 따라 깔고 가시와 같은 속도로 흘린다.")]
        public StageSprite Ground;
        [Tooltip("언덕 배경 층(뒤에서 앞 순서, 활성). 모듈이 같은 그림 한 장을 더 복제해 이어 붙이며 층마다 다른 속도로 흘린다.")]
        public StageSprite[] ParallaxLayers = System.Array.Empty<StageSprite>();
        [Tooltip("언덕 층마다 땅이 흐르는 속도의 몇 배로 흐를지(뒤에서 앞 순서).")]
        public float[] ParallaxSpeedScale = { 0.08f, 0.2f, 0.4f };
        [Tooltip("코인 원본(비활성). 가시 사이에 가끔 떠서 먹으면 체력을 회복한다. 비워도 된다.")]
        public StageSprite CoinTemplate;
        [Tooltip("도약·착지·가시 충돌 먼지의 원본(비활성). 비워도 된다.")]
        public StageSprite DustTemplate;

        [Header("점프 밸런스 (프리팹 인스펙터에서 바로 조절)")]
        [Tooltip("배경을 뺀 모든 요소(선수·가시·코인·땅)의 확대 배율. 점프 높이와 달리는 속도도 같이 커져서, 난이도는 그대로고 화면에서 크게만 보인다.")]
        [Min(0.5f)] public float JumpElementScale = 1.4f;
        [Tooltip("가시 크기 배율. 클수록 가시가 크고 넘기 어렵다.")]
        [Min(0.2f)] public float JumpSpikeScale = 1.5f;
        [Tooltip("가시마다 무작위로 곱하는 크기 범위(최소, 최대). 위 배율에 더해진다.")]
        public Vector2 JumpSpikeSizeRange = new(0.85f, 1.2f);
        [Tooltip("점프 힘(도약 속도 배율). 1이면 체공 1.2초·정점 156px, 0.75면 체공 0.9초·정점 약 88px. 중력은 실제 값 9.81 m/s²로 고정이다.")]
        [Range(0.3f, 1.5f)] public float JumpPower = 0.75f;
        [Tooltip("가시와 땅이 흘러오는 속도(참조 픽셀/초). 난이도 배율이 곱해진다.")]
        [Min(10f)] public float JumpScrollSpeedPx = 144f;
        [Tooltip("다음 가시가 나오기까지의 시간 범위(초, 최소·최대). 난이도 배율이 곱해진다. 기본은 예전(4~6초)의 1.5배 빠른 값.")]
        public Vector2 JumpSpikeIntervalSeconds = new(2.67f, 4f);
        [Tooltip("가시 판정 크기 비율(그림 크기 대비). 작을수록 너그럽다. 0.5는 그림의 절반 크기에 닿아야 맞는다.")]
        [Range(0.2f, 1f)] public float JumpSpikeHitForgiveness = 0.5f;
        [Tooltip("가시에 맞았을 때 피해량 범위(최소, 최대, 정수).")]
        public Vector2Int JumpSpikeDamage = new(4, 6);
        [Tooltip("가시 사이 중간 시점에 코인이 나올 확률.")]
        [Range(0f, 1f)] public float JumpCoinChance = 0.45f;
        [Tooltip("코인 하나가 회복하는 체력.")]
        [Min(0f)] public float JumpCoinHealth = 1f;
        [Tooltip("코인이 뜨는 발 위 높이 범위(최소, 최대, 확대 전 참조 픽셀).")]
        public Vector2 JumpCoinHeightPx = new(100f, 120f);
        [Tooltip("코인 판정 크기 비율. 1이면 그림 크기 그대로.")]
        [Range(0.3f, 1.5f)] public float JumpCoinForgiveness = 1f;
    }
}
