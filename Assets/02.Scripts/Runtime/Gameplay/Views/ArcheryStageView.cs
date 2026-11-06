using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of the archery stage prefab (Assets/03.Prefabs/Minigames/Stage/ArcheryStage.prefab): a bow on the right, an
    /// arrow, a charge bar, a target template and particle systems in world space. Everything is free to edit in the
    /// prefab; the rules stay in <see cref="ArcheryMinigameModule"/>. Sizes are in reference UI pixels (100 per unit).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArcheryStageView : MonoBehaviour
    {
        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;

        [Header("활과 화살")]
        public SpriteRenderer Bow;
        [Tooltip("차징 단계별 활 그림(약한 것부터 4장). 비우면 Bow의 그림 하나만 쓴다.")]
        public Sprite[] BowSprites = System.Array.Empty<Sprite>();
        [Tooltip("활 크기(참조 픽셀, 위를 보는 그림 기준). 왼쪽을 보도록 90도 돌려 쓴다.")]
        public Vector2 BowSizePx = new(110f, 136f);
        public SpriteRenderer Arrow;
        [Tooltip("화살 크기(참조 픽셀, 위를 보는 그림 기준). 긴 변이 날아가는 길이다.")]
        public Vector2 ArrowSizePx = new(48f, 168f);
        [Tooltip("화살이 날아갈 때 뒤에 남는 속도선 입자.")]
        public ParticleSystem ArrowTrail;

        [Header("차징 게이지")]
        public SpriteRenderer ChargeBack;
        public SpriteRenderer ChargeFill;
        [Tooltip("게이지 전체 크기(참조 픽셀).")]
        public Vector2 ChargeBarSizePx = new(120f, 10f);

        [Header("규칙 (인스펙터에서 조정)")]
        [Tooltip("동시에 나오는 과녁 수. 게임이 시작할 때 이 수만큼 만든다.")]
        [Min(1)] public int TargetCount = 4;
        [Tooltip("점수가 1점 줄어드는 데 걸리는 시간(초). 작을수록 빨리 줄어든다.")]
        [Min(0.05f)] public float ScoreDrainSeconds = 0.5f;

        [Tooltip("화살을 한 발 쏠 때마다 깎이는 점수. 마구 쏘는 것을 막는다.")]
        [Min(0)] public int ShotCost = 1;
        [Tooltip("화살이 과녁에 맞지 못하고 지나갔을 때 깎이는 점수.")]
        [Min(0)] public int MissPenalty = 3;

        [Header("과녁")]
        [Tooltip("과녁의 원본(비활성). 맞은 위치는 중심에서의 거리로 점수를 매긴다. 원형 콜라이더를 가진다.")]
        public SpriteRenderer TargetTemplate;
        [Tooltip("과녁 크기(지름, 참조 픽셀).")]
        public float TargetSizePx = 96f;
        [Tooltip("스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

        [Header("이펙트")]
        public ParticleSystem HitBurst;
        public ParticleSystem BullseyeBurst;
        public ParticleSystem RespawnPuff;
        public ParticleSystem ChargeSparkle;

        /// <summary>The code-built stage: bow, arrow and one target template. The prefab adds the bars and particles.</summary>
        public static ArcheryStageView BuildDefault(Transform parent, Sprite bow, Sprite arrow, Sprite target)
        {
            var root = new GameObject("ArcheryStage");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<ArcheryStageView>();

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            view.StageCamera = cameraObject.GetComponent<Camera>();
            view.StageCamera.nearClipPlane = 0.1f;
            view.StageCamera.farClipPlane = 50f;

            view.Backdrop = FlightStageView.CreateSprite("Backdrop", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            view.Backdrop.color = new Color32(0xE4, 0xF4, 0xE6, 0xFF);
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            view.Backdrop.transform.localScale = new Vector3(600f, 300f, 1f);
            view.Backdrop.transform.localPosition = new Vector3(0f, 0f, 1f);

            view.Bow = FlightStageView.CreateSprite("Bow", root.transform, bow, 2);
            FlightStageView.FitToSize(view.Bow.transform, bow, view.BowSizePx);
            view.Arrow = FlightStageView.CreateSprite("Arrow", root.transform, arrow, 3);
            FlightStageView.FitToSize(view.Arrow.transform, arrow, view.ArrowSizePx);

            view.ChargeBack = FlightStageView.CreateSprite("ChargeBack", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), 4);
            view.ChargeBack.color = new Color(0f, 0f, 0f, 0.45f);
            view.ChargeFill = FlightStageView.CreateSprite("ChargeFill", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), 5);

            view.TargetTemplate = FlightStageView.CreateSprite("Target", root.transform, target, 1);
            var shape = view.TargetTemplate.gameObject.AddComponent<CircleCollider2D>();
            shape.isTrigger = true;
            Vector2 native = target != null ? target.rect.size / target.pixelsPerUnit : Vector2.one;
            shape.radius = Mathf.Max(native.x, native.y) * 0.5f;
            view.TargetTemplate.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Scales a bar sprite (a 4-pixel white square) to a width and height in reference pixels.</summary>
        public static void SizeBar(Transform bar, Vector2 sizePx)
        {
            // The white pixel sprite is 0.04 units wide at 100 pixels per unit.
            bar.localScale = new Vector3(sizePx.x * 0.01f / 0.04f, sizePx.y * 0.01f / 0.04f, 1f);
        }
    }
}
