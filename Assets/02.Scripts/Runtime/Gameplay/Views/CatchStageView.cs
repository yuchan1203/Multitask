using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of the catch stage prefab (Assets/03.Prefabs/Minigames/Stage/CatchStage.prefab): a bowl, a fruit template
    /// with 40 fruit sprites, a backdrop and particle systems in world space. Everything is free to edit in the
    /// prefab; movement rules and keys stay in <see cref="CatchMinigameModule"/>. All colliders are circles.
    /// Sizes below are in reference UI pixels (1 world unit = 100 pixels).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CatchStageView : MonoBehaviour
    {
        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;

        [Header("바구니")]
        public SpriteRenderer Catcher;
        [Tooltip("바구니의 충돌 모양(원). 바구니 입구 쪽에 둔다.")]
        public CircleCollider2D CatcherShape;
        [Tooltip("바구니 크기(참조 픽셀). 아래쪽 변형은 위로, 옆 변형은 왼쪽으로 열린다.")]
        public Vector2 CatcherSizePx = new(92f, 60f);

        [Header("과일")]
        [Tooltip("떨어지는 과일의 원본(비활성). 원형 콜라이더를 가진다.")]
        public SpriteRenderer FruitTemplate;
        [Tooltip("받기에 쓰는 과일 40종. 하나씩 무작위로 떨어진다.")]
        public Sprite[] Fruits = System.Array.Empty<Sprite>();
        [Tooltip("과일 기본 크기(가장 긴 변, 참조 픽셀). 생성할 때 0.85~1.15배가 곱해진다.")]
        public float FruitSizePx = 60f;
        [Tooltip("과일 스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

        [Header("이펙트")]
        [Tooltip("받았을 때 터지는 별 모양 반짝이.")]
        public ParticleSystem CatchSparkle;
        [Tooltip("받았을 때 바구니 입구에서 번지는 고리.")]
        public ParticleSystem CatchRing;
        [Tooltip("놓쳐서 바닥에 터질 때의 과즙 입자.")]
        public ParticleSystem MissSplat;

        public const float FruitHitShrink = 0.8f;

        /// <summary>The code-built stage: bowl and fruit template only. The prefab adds the 40 fruits and particles.</summary>
        public static CatchStageView BuildDefault(Transform parent, Sprite catcher)
        {
            var root = new GameObject("CatchStage");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<CatchStageView>();

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            view.StageCamera = cameraObject.GetComponent<Camera>();
            view.StageCamera.nearClipPlane = 0.1f;
            view.StageCamera.farClipPlane = 50f;

            view.Backdrop = FlightStageView.CreateSprite("Backdrop", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            view.Backdrop.color = new Color32(0xF1, 0xE4, 0xCF, 0xFF);
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            view.Backdrop.transform.localScale = new Vector3(600f, 300f, 1f);
            view.Backdrop.transform.localPosition = new Vector3(0f, 0f, 1f);

            view.Catcher = FlightStageView.CreateSprite("Catcher", root.transform, catcher, 1);
            FlightStageView.FitToSize(view.Catcher.transform, catcher, view.CatcherSizePx);
            view.CatcherShape = AddBowlCircle(view.Catcher);

            view.FruitTemplate = FlightStageView.CreateSprite("Fruit", root.transform, null, 2);
            var fruitShape = view.FruitTemplate.gameObject.AddComponent<CircleCollider2D>();
            fruitShape.isTrigger = true;
            fruitShape.radius = 0.5f * FruitHitShrink;
            view.FruitTemplate.gameObject.SetActive(false);
            return view;
        }

        /// <summary>A circle over the mouth of the bowl: wide as the bowl, a little above its centre.</summary>
        public static CircleCollider2D AddBowlCircle(SpriteRenderer catcher)
        {
            var circle = catcher.GetComponent<CircleCollider2D>();
            if (circle == null)
            {
                circle = catcher.gameObject.AddComponent<CircleCollider2D>();
            }

            Sprite sprite = catcher.sprite;
            Vector2 native = sprite != null ? sprite.rect.size / sprite.pixelsPerUnit : Vector2.one;
            circle.isTrigger = true;
            circle.radius = Mathf.Max(native.x, native.y) * 0.5f * 0.8f;
            circle.offset = new Vector2(0f, native.y * 0.1f);
            return circle;
        }
    }
}
