using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of the shoot stage prefab (Assets/03.Prefabs/Minigames/Stage/ShootStage.prefab): a turret on the defence
    /// line, meteors falling toward it, a starry backdrop with a planet and a city skyline, and the particle systems
    /// that dress the shots, hits and impacts. Everything is free to edit in the prefab; the rules stay in
    /// <see cref="ShootMinigameModule"/>. Sizes are in reference UI pixels (1 world unit = 100 pixels).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShootStageView : MonoBehaviour
    {
        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;
        [Tooltip("멀리 번진 성운(없어도 된다).")]
        public SpriteRenderer Nebula;
        [Tooltip("성운 크기(참조 픽셀).")]
        public Vector2 NebulaSizePx = new(300f, 200f);
        [Tooltip("멀리 보이는 행성(없어도 된다).")]
        public SpriteRenderer Planet;
        [Tooltip("행성 크기(참조 픽셀).")]
        public Vector2 PlanetSizePx = new(86f, 86f);

        [Header("방어선")]
        [Tooltip("땅 띠. 운석이 이 띠의 윗면(방어선)에 닿으면 기지가 피해를 입는다.")]
        public StageSprite Ground;
        [Tooltip("땅 위의 도시 실루엣(가로로 늘어난다).")]
        public StageSprite Skyline;
        [Tooltip("방어선 위에서 은은하게 깜빡이는 에너지 실드 선. 운석이 닿으면 번쩍인다.")]
        public StageSprite ShieldLine;
        [Tooltip("땅 띠 두께(참조 픽셀). 방어선은 이 띠의 윗면이다.")]
        [Min(2f)] public float GroundThicknessPx = 16f;
        [Tooltip("도시 실루엣 높이(참조 픽셀).")]
        [Min(2f)] public float SkylineHeightPx = 40f;

        [Header("포탑")]
        [Tooltip("포탑 받침. 판정 크기이기도 하다.")]
        public StageSprite Player;
        [Tooltip("포탑이 맞았을 때의 그림. 없으면 받침 그림 그대로.")]
        public Sprite PlayerHitSprite;
        [Tooltip("받침 위로 나오는 포신(받침 뒤에 겹쳐 그려진다). 반동·기울기·가동 연출을 한다.")]
        public StageSprite Barrel;
        [Tooltip("받침 중심에서 포신 중심까지의 거리(참조 픽셀).")]
        public float BarrelForwardPx = 21f;
        [Tooltip("발사할 때 포신이 뒤로 밀리는 거리(참조 픽셀).")]
        [Min(0f)] public float RecoilPx = 7f;
        [Tooltip("움직이는 쪽으로 포신이 기우는 각도. 포탄은 항상 똑바로 나간다.")]
        [Range(0f, 15f)] public float LeanDegrees = 6f;

        [Header("운석과 포탄")]
        [Tooltip("포탄 원본(비활성).")]
        public StageSprite ShotTemplate;
        [Tooltip("운석 원본(비활성). 그림은 아래 MeteorSprites에서 무작위로 고른다.")]
        public StageSprite SpawnTemplate;
        [Tooltip("운석 그림 여러 종류. 비우면 SpawnTemplate의 그림 하나만 쓴다. 크기·판정은 같다.")]
        public Sprite[] MeteorSprites = System.Array.Empty<Sprite>();
        [Tooltip("큰 운석 그림. 맞으면 기본 운석 2개로 나뉜다. 비우면 큰 운석은 나오지 않는다.")]
        public Sprite BigMeteorSprite;
        [Tooltip("큰 운석이 나올 확률(0~1). 기본 운석보다 드물게 나온다.")]
        [Range(0f, 1f)] public float BigMeteorChance = 0.2f;
        [Tooltip("큰 운석 크기 배율. 낙하 속도와 피해는 기본 운석과 같다.")]
        [Min(1f)] public float BigMeteorScale = 1.6f;
        [Tooltip("운석이 오기 전에 가장자리에서 깜빡이는 예고 표시.")]
        public Sprite WarningSprite;
        [Tooltip("운석이 지나갈 줄을 옅게 보여 주는 길잡이 선의 원본(비활성, 늘어나는 상자).")]
        public StageSprite GuideTemplate;

        [Header("게임 필")]
        [Tooltip("운석을 맞혔을 때 잠깐 멈추는 시간(초). 0이면 멈추지 않는다.")]
        [Range(0f, 0.12f)] public float HitStopSeconds = 0.035f;

        [Header("이펙트")]
        public ParticleSystem MuzzleFlash;
        public ParticleSystem MuzzleSmoke;
        [Tooltip("날아오는 운석 뒤의 불꽃 꼬리. 모듈이 운석 위치마다 직접 내보낸다.")]
        public ParticleSystem MeteorTrail;
        public ParticleSystem MeteorBreak;
        public ParticleSystem MeteorDebris;
        public ParticleSystem MeteorSparks;
        public ParticleSystem ShockRing;
        public ParticleSystem TurretHitBurst;
        [Tooltip("맞은 포탑에서 잠시 피어오르는 연기.")]
        public ParticleSystem TurretSmoke;
        public ParticleSystem GroundImpact;
        public ParticleSystem DeployPuff;
        [Tooltip("멀리서 천천히 흐르는 작은 별. 모듈이 운석이 오는 쪽에서 내보낸다.")]
        public ParticleSystem StarsFar;
        [Tooltip("가까이서 조금 빠르게 흐르는 큰 별.")]
        public ParticleSystem StarsNear;

        [Tooltip("스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

        /// <summary>
        /// The code-built stage: turret, barrel, meteor and shot templates, defence line and a space backdrop, with plain
        /// boxes where a picture is missing. The prefab adds the real pictures and the particle systems.
        /// </summary>
        public static ShootStageView BuildDefault(Transform parent, Sprite player, Sprite playerHit, Sprite projectile, Sprite target, Sprite warning)
        {
            var root = new GameObject("ShootStage");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            var view = root.AddComponent<ShootStageView>();

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            view.StageCamera = cameraObject.GetComponent<Camera>();
            view.StageCamera.nearClipPlane = 0.1f;
            view.StageCamera.farClipPlane = 50f;

            view.Backdrop = FlightStageView.CreateSprite("Backdrop", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            view.Backdrop.color = new Color32(0x0B, 0x10, 0x33, 0xFF);
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            view.Backdrop.transform.localScale = new Vector3(600f, 300f, 1f);
            view.Backdrop.transform.localPosition = new Vector3(0f, 0f, 1f);

            view.Nebula = FlightStageView.CreateSprite("Nebula", root.transform, null, -90);
            view.Planet = FlightStageView.CreateSprite("Planet", root.transform, null, -85);

            view.GuideTemplate = StageSprite.Create("GuideTemplate", root.transform, null, new Vector2(4f, 100f), -60, new Color(1f, 0.25f, 0.3f, 0.25f));
            view.GuideTemplate.gameObject.SetActive(false);
            view.Ground = StageSprite.Create("Ground", root.transform, null, new Vector2(700f, view.GroundThicknessPx), -50, new Color32(0x11, 0x17, 0x2F, 0xFF));
            view.Skyline = StageSprite.Create("Skyline", root.transform, null, new Vector2(700f, view.SkylineHeightPx), -40, new Color32(0x1B, 0x22, 0x48, 0xFF));
            view.ShieldLine = StageSprite.Create("ShieldLine", root.transform, null, new Vector2(700f, 3f), -30, new Color(0.3f, 0.89f, 1f, 0.6f));

            view.Barrel = StageSprite.Create("Barrel", root.transform, null, new Vector2(20f, 46f), 1, new Color32(0x8F, 0xA3, 0xC7, 0xFF));
            view.Player = StageSprite.Create("Player", root.transform, player, new Vector2(58f, 58f), 3, new Color(0.35f, 0.9f, 1f));
            view.PlayerHitSprite = playerHit;
            view.ShotTemplate = CreateTemplate("ShotTemplate", root.transform, projectile, new Vector2(12f, 42f), new Color(0.35f, 0.9f, 1f));
            view.SpawnTemplate = CreateTemplate("TargetTemplate", root.transform, target, new Vector2(58f, 58f), new Color(1f, 0.31f, 0.64f));
            view.WarningSprite = warning;
            return view;
        }

        private static StageSprite CreateTemplate(string name, Transform parent, Sprite sprite, Vector2 sizePx, Color fallback)
        {
            StageSprite template = StageSprite.Create(name, parent, sprite, sizePx, 2, fallback);
            template.gameObject.SetActive(false);
            return template;
        }
    }
}
