using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of the flight stage prefab (Assets/03.Prefabs/Minigames/Stage/FlightStage.prefab): a bird, an airplane
    /// template, cloud sprites and particle systems in world space. Positions, sprites, collider shapes and particles
    /// are free to edit in the prefab; movement rules and keys stay in <see cref="FlightMinigameModule"/>.
    /// Sizes below are in reference UI pixels (1 world unit = 100 pixels).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlightStageView : MonoBehaviour
    {
        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;

        [Tooltip("하늘. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 하늘색을 깐다.")]
        public SpriteRenderer Sky;

        [Header("새")]
        public SpriteRenderer Bird;
        [Tooltip("새의 충돌 모양(트리거 콜라이더). 눈에 보이는 윤곽보다 약간 작게 두면 아슬아슬하게 피한 것이 맞지 않는다.")]
        public Collider2D BirdShape;
        [Tooltip("판정·위치 계산에 쓰는 새 크기(참조 픽셀).")]
        public Vector2 BirdSizePx = new(84f, 79f);

        [Header("비행기")]
        [Tooltip("계속 생성되는 비행기의 원본(비활성). 콜라이더와 비행운 입자를 자식으로 가진다.")]
        public SpriteRenderer PlaneTemplate;
        [Tooltip("비행기가 오기 전에 깜빡이는 예고 표시.")]
        public Sprite WarningSprite;

        [Header("배경")]
        [Tooltip("하늘에 흐르는 구름. 모듈이 무작위 크기·높이로 흘려 보낸다.")]
        public Sprite[] Clouds = System.Array.Empty<Sprite>();
        [Tooltip("구름에 쓰는 스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

        [Header("이펙트")]
        public ParticleSystem FlapPuffs;
        public ParticleSystem FeatherBurst;

        /// <summary>The code-built stage: bird and airplane only. The prefab adds clouds and particles.</summary>
        public static FlightStageView BuildDefault(Transform parent, Sprite bird, Sprite plane, Sprite warning)
        {
            var root = new GameObject("FlightStage");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<FlightStageView>();

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            view.StageCamera = cameraObject.GetComponent<Camera>();
            view.StageCamera.nearClipPlane = 0.1f;
            view.StageCamera.farClipPlane = 50f;

            view.Sky = CreateSprite("Sky", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            view.Sky.color = new Color32(0x94, 0xD4, 0xFF, 0xFF);
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            view.Sky.transform.localScale = new Vector3(600f, 300f, 1f);
            view.Sky.transform.localPosition = new Vector3(0f, 0f, 1f);

            view.Bird = CreateSprite("Bird", root.transform, bird, 0);
            FitToSize(view.Bird.transform, bird, view.BirdSizePx);
            view.BirdShape = SpriteHitShape.FitSprite(view.Bird, 0.8f);

            view.PlaneTemplate = CreateSprite("Plane", root.transform, plane, 1);
            SpriteHitShape.FitSprite(view.PlaneTemplate, 0.85f);
            view.PlaneTemplate.gameObject.SetActive(false);
            view.WarningSprite = warning;
            return view;
        }

        public static SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, int sortingOrder)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>Scales a sprite object so it covers <paramref name="sizePx"/> (aspect kept when there is a sprite).</summary>
        public static void FitToSize(Transform target, Sprite sprite, Vector2 sizePx)
        {
            Vector2 world = sizePx / WorldStageHost.PixelsPerUnit;
            if (sprite == null)
            {
                target.localScale = new Vector3(world.x, world.y, 1f);
                return;
            }

            Vector2 native = sprite.rect.size / sprite.pixelsPerUnit;
            float scale = Mathf.Min(world.x / native.x, world.y / native.y);
            target.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
