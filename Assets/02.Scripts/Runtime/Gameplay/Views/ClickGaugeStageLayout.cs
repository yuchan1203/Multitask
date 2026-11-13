using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Click gauge as a campfire at night: pumping the bellows keeps the fire from going out. The fire's height, the warm
    /// light around it and how dark the slot gets all follow the gauge. Prefab: ClickGaugeStage.prefab (dressed by
    /// ClickGaugeStageThemeSetup). Sizes are reference pixels at a 400 x 300 play area; the module scales them to the slot.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClickGaugeStageLayout : MinigameStageLayout
    {
        /// <summary>The pictures the stage is built from; any of them may be missing (a plain box stands in).</summary>
        public struct Art
        {
            public Sprite Bellows;
            public Sprite Flame;
            public Sprite Hearth;
            public Sprite Forest;
            public Sprite Wind;
            public Sprite Glow;
            public Sprite Star;
            public Sprite Puff;
            public Sprite Vignette;
        }

        public static readonly Color NightSky = new Color32(0x1B, 0x24, 0x40, 0xFF);

        [Tooltip("슬롯에 무대를 보여 줄 때 쓰는 불투명 머티리얼(StageOpaque.mat). 비우면 어둠 막·빛이 슬롯 색과 섞여 안개처럼 보인다.")]
        public Material DisplayMaterial;

        [Header("모닥불 그림")]
        [Tooltip("풀무. 누를 때마다 눌렸다 펴진다.")]
        public StageSprite Bellows;
        [Tooltip("불꽃 바깥 층(가장 크고 붉다).")]
        public StageSprite FlameOuter;
        [Tooltip("불꽃 가운데 층.")]
        public StageSprite FlameMiddle;
        [Tooltip("불꽃 안쪽 층(가장 작고 밝다).")]
        public StageSprite FlameInner;
        [Tooltip("돌 화덕과 장작. 불꽃 앞에 놓인다.")]
        public StageSprite Hearth;
        [Tooltip("밤 숲 띠. 바닥에 깔린다.")]
        public StageSprite Forest;
        [Tooltip("불 주위의 따뜻한 빛.")]
        public StageSprite Glow;
        [Tooltip("불이 약할수록 짙어지는 어둠 막(슬롯 전체).")]
        public StageSprite Darkness;
        [Tooltip("위험할 때 조여 오는 가장자리 어둠(슬롯 전체).")]
        public StageSprite Vignette;
        [Tooltip("별 원본(비활성).")]
        public StageSprite StarTemplate;
        [Tooltip("연기 원본(비활성).")]
        public StageSprite SmokeTemplate;
        [Tooltip("풀무 바람 줄기 원본(비활성).")]
        public StageSprite WindTemplate;

        [Header("모닥불 밸런스 (보이는 것만 바꾼다. 규칙은 ClickGaugeModel)")]
        [Tooltip("게이지가 가득일 때 불꽃 높이(참조 픽셀, 400x300 기준).")]
        [Min(20f)] public float FireMaxHeightPx = 140f;
        [Tooltip("게이지가 0에 가까울 때 남는 잉걸불 높이(참조 픽셀).")]
        [Min(0f)] public float FireMinHeightPx = 14f;
        [Tooltip("이 비율 아래면 위험 구간(잉걸불 깜빡임, 비네트 맥박, 꺼질 듯한 소리).")]
        [Range(0.05f, 0.6f)] public float DangerThreshold = 0.25f;
        [Tooltip("이 비율 위면 활활 구간(흰 불티, 가장 밝음).")]
        [Range(0.6f, 1f)] public float BlazeThreshold = 0.9f;
        [Tooltip("꺼진 뒤 다시 붙는 연출 시간(초). 판정은 기다리지 않는다.")]
        [Range(0.05f, 1f)] public float RelightSeconds = 0.35f;
        [Tooltip("불이 거의 꺼졌을 때 어둠 막의 최대 알파.")]
        [Range(0f, 1f)] public float DarknessMaxAlpha = 0.6f;
        [Tooltip("누를 때 튀는 불씨 수.")]
        [Min(0)] public int EmberBurstCount = 5;
        [Tooltip("밤하늘 별 수.")]
        [Min(0)] public int StarCount = 14;

        /// <summary>The code-built campfire stage. ClickGaugeStageThemeSetup saves it with real pictures as the prefab.</summary>
        public static ClickGaugeStageLayout BuildDefault(Transform parent, Art art)
        {
            var stage = CreateRoot<ClickGaugeStageLayout>(parent, Data.MinigameModuleKind.ClickGauge, NightSky);
            Transform root = stage.transform;
            stage.Forest = StageSprite.Create("Forest", root, art.Forest, new Vector2(400f, 110f), -60, new Color32(0x15, 0x1D, 0x3A, 0xFF));
            stage.Darkness = StageSprite.Create("Darkness", root, null, new Vector2(400f, 300f), -30, new Color(0.03f, 0.04f, 0.1f, 0f));
            stage.Darkness.Stretch = true;
            stage.Glow = StageSprite.Create("Glow", root, art.Glow, new Vector2(300f, 300f), -20, new Color(1f, 0.6f, 0.25f, 0.4f));
            stage.Bellows = StageSprite.Create("Bellows", root, art.Bellows, new Vector2(110f, 62f), 10, new Color32(0xB9, 0x78, 0x4A, 0xFF));
            stage.FlameOuter = StageSprite.Create("FlameOuter", root, art.Flame, new Vector2(84f, 140f), 20, new Color(1f, 0.45f, 0.15f));
            stage.FlameMiddle = StageSprite.Create("FlameMiddle", root, art.Flame, new Vector2(60f, 100f), 21, new Color(1f, 0.7f, 0.2f));
            stage.FlameInner = StageSprite.Create("FlameInner", root, art.Flame, new Vector2(38f, 64f), 22, new Color(1f, 0.95f, 0.6f));
            stage.Hearth = StageSprite.Create("Hearth", root, art.Hearth, new Vector2(170f, 68f), 25, new Color32(0x7A, 0x4A, 0x2B, 0xFF));
            stage.Vignette = StageSprite.Create("Vignette", root, art.Vignette, new Vector2(400f, 300f), 40, new Color(0f, 0f, 0.05f, 0f));
            stage.Vignette.Stretch = true;

            stage.StarTemplate = Template("StarTemplate", root, art.Star, new Vector2(8f, 8f), -50, new Color(1f, 0.97f, 0.85f));
            stage.WindTemplate = Template("WindTemplate", root, art.Wind, new Vector2(40f, 10f), 15, new Color(1f, 1f, 1f, 0.75f));
            stage.SmokeTemplate = Template("SmokeTemplate", root, art.Puff, new Vector2(30f, 30f), 27, new Color(0.55f, 0.56f, 0.62f, 0.6f));
            stage.SpawnTemplate = Template("EmberTemplate", root, art.Puff, new Vector2(7f, 7f), 28, new Color(1f, 0.7f, 0.25f));
            return stage;
        }

        private static StageSprite Template(string name, Transform parent, Sprite sprite, Vector2 size, int order, Color color)
        {
            StageSprite template = StageSprite.Create(name, parent, sprite, size, order, color);
            // A real picture is drawn white by SetArt; templates keep their tint so every copy starts in it.
            template.Color = color;
            template.gameObject.SetActive(false);
            return template;
        }
    }
}
