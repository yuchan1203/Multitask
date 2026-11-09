using Multitask.Data;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of a world stage prefab for the simple "arcade" families (Assets/03.Prefabs/Minigames/Stage/*Stage.prefab):
    /// dodge, lane dodge, grid dodge, jump, enter target and click gauge (shoot has its own <see cref="ShootStageView"/>). It is the world-space successor of the
    /// UI view layout: a camera, a backdrop and the sprite objects the module drives. Each family uses only the roles it
    /// needs (see the tooltips). Positions, sizes and sprites are free to edit in the prefab; movement rules, keys and
    /// the vertical/horizontal orientation of a variant stay in code. Sizes are in reference UI pixels.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinigameStageLayout : MonoBehaviour
    {
        [SerializeField] private MinigameModuleKind kind;

        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;

        [Header("공용")]
        [Tooltip("플레이어(들어가기·칸피하기XY·점프·피하기 포함).")]
        public StageSprite Player;
        [Tooltip("플레이어가 맞았을 때의 그림(점프·칸피하기). 없으면 붉게 물든다.")]
        public Sprite PlayerHitSprite;
        [Tooltip("계속 생성되는 오브젝트의 원본(비활성). 피하기 탄, 칸피하기 장애물, 점프 장애물, 클릭 색종이.")]
        public StageSprite SpawnTemplate;
        [Tooltip("배경 판(칸피하기 보드, 칸피하기XY 격자).")]
        public StageSprite Board;

        [Header("가족별")]
        [Tooltip("칸피하기XY 테두리.")]
        public StageSprite Border;
        [Tooltip("점프 땅 타일 원본(비활성). 모듈이 바닥을 따라 깔고 가시와 같은 속도로 흘린다.")]
        public StageSprite Ground;
        [Tooltip("점프 언덕 배경 층(뒤에서 앞 순서, 활성). 모듈이 같은 그림 한 장을 더 복제해 이어 붙이며 층마다 다른 속도로 흘린다.")]
        public StageSprite[] ParallaxLayers = System.Array.Empty<StageSprite>();
        [Tooltip("점프 언덕 층마다 땅이 흐르는 속도의 몇 배로 흐를지(뒤에서 앞 순서).")]
        public float[] ParallaxSpeedScale = { 0.08f, 0.2f, 0.4f };
        [Tooltip("점프 코인 원본(비활성). 가시 위에 가끔 떠서 먹으면 체력 1을 회복한다. 비워도 된다.")]
        public StageSprite CoinTemplate;
        [Tooltip("점프 도약·착지·허들 먼지의 원본(비활성). 비워도 된다.")]
        public StageSprite DustTemplate;
        [Tooltip("들어가기 목표.")]
        public StageSprite Target;
        [Tooltip("클릭 버튼.")]
        public StageSprite Button;
        [Tooltip("클릭 게이지 바탕(가로로 늘어나는 상자).")]
        public StageSprite GaugeBack;
        [Tooltip("클릭 게이지 채움(가로로 늘어나는 상자).")]
        public StageSprite GaugeFill;
        [Tooltip("피하기 큰 탄 그림.")]
        public Sprite HeavySprite;
        [Tooltip("탄·화살이 오기 전에 깜빡이는 예고 표시.")]
        public Sprite WarningSprite;
        [Tooltip("들어가기 플레이어 상태 그림(평소, 실패, 성공). 점프는 달리기 프레임들 다음에 오르는 중, 내려오는 중 순서.")]
        public Sprite[] PlayerSprites = System.Array.Empty<Sprite>();
        [Tooltip("들어가기 목표 카운트다운 그림(남은 초가 많은 것부터).")]
        public Sprite[] TargetSprites = System.Array.Empty<Sprite>();
        [Tooltip("스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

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

        [Header("세로 변형 (칸피하기 W/S·↑↓)")]
        [Tooltip("세로 변형일 때 보드 크기. 보드는 90도 돌아간다.")]
        public Vector2 VerticalBoardSizePx = new(380f, 95f);
        [Tooltip("세로 변형일 때 플레이어 크기.")]
        public Vector2 VerticalPlayerSizePx = new(28f, 68f);

        public MinigameModuleKind Kind
        {
            get => kind;
            set => kind = value;
        }

        /// <summary>An empty stage of one family: a camera and a backdrop in the family's slot colour.</summary>
        public static MinigameStageLayout CreateRoot(Transform parent, MinigameModuleKind kind, Color backdrop)
        {
            var root = new GameObject($"{kind}Stage");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            var layout = root.AddComponent<MinigameStageLayout>();
            layout.kind = kind;

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            layout.StageCamera = cameraObject.GetComponent<Camera>();
            layout.StageCamera.nearClipPlane = 0.1f;
            layout.StageCamera.farClipPlane = 50f;

            layout.Backdrop = FlightStageView.CreateSprite("Backdrop", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            layout.Backdrop.color = backdrop;
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            layout.Backdrop.transform.localScale = new Vector3(600f, 300f, 1f);
            layout.Backdrop.transform.localPosition = new Vector3(0f, 0f, 1f);
            return layout;
        }
    }
}
