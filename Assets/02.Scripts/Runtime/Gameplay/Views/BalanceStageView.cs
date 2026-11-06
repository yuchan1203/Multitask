using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of the balance stage prefab (Assets/03.Prefabs/Minigames/Stage/BalanceStage.prefab): a bar, a ball on it,
    /// a backdrop and particle systems in world space. Everything is free to edit in the prefab; the rules stay in
    /// <see cref="BalanceMinigameModule"/>. Sizes are in reference UI pixels (1 world unit = 100 pixels).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BalanceStageView : MonoBehaviour
    {
        [Header("난이도 (인스펙터에서 조정)")]
        [Tooltip("막대와 공이 움직이는 정도. 1.0이 예전 기준이고 클수록 어렵다(막대가 빨리 기울고 공이 빨리 구른다). 0.5는 절반 속도.")]
        [Range(0.1f, 3f)] public float MotionScale = 0.5f;

        [Header("공 등장")]
        [Tooltip("게임을 시작할 때와 공이 떨어진 뒤, 새 공이 나오기까지 기다리는 시간(초).")]
        [Min(0f)] public float RespawnDelaySeconds = 1f;
        [Tooltip("새 공이 나오는 높이(막대 중심 기준, 참조 픽셀). 항상 같다.")]
        public float SpawnHeightPx = 110f;
        [Tooltip("새 공이 나오는 가로 위치의 흔들림(±, 참조 픽셀). 막대 가운데 근처에서 무작위로 나온다.")]
        [Min(0f)] public float SpawnXRangePx = 50f;

        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;

        [Header("막대와 공")]
        public SpriteRenderer Bar;
        [Tooltip("막대 크기(참조 픽셀).")]
        public Vector2 BarSizePx = new(330f, 34f);
        [Tooltip("공을 싣는 받침. 막대 각도와 구르는 속도에 따라 기울고 납작해진다. 공 그림은 이 안에서 굴러 돈다.")]
        public Transform BallRig;
        public SpriteRenderer Ball;
        [Tooltip("공 크기(참조 픽셀).")]
        public Vector2 BallSizePx = new(48f, 48f);
        [Tooltip("스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;

        [Header("이펙트")]
        [Tooltip("공이 빠르게 구를 때 바닥에서 일어나는 먼지.")]
        public ParticleSystem RollDust;
        [Tooltip("공이 떨어질 때 터지는 입자.")]
        public ParticleSystem FallBurst;
        [Tooltip("새 공이 다시 나올 때의 입자.")]
        public ParticleSystem RespawnPuff;
        [Tooltip("공을 가운데에 오래 안정적으로 두었을 때의 반짝이.")]
        public ParticleSystem StableSparkle;

        /// <summary>The code-built stage: bar and ball only. The prefab adds the particles.</summary>
        public static BalanceStageView BuildDefault(Transform parent, Sprite bar, Sprite ball)
        {
            var root = new GameObject("BalanceStage");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<BalanceStageView>();

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            view.StageCamera = cameraObject.GetComponent<Camera>();
            view.StageCamera.nearClipPlane = 0.1f;
            view.StageCamera.farClipPlane = 50f;

            view.Backdrop = FlightStageView.CreateSprite("Backdrop", root.transform, Multitask.UI.UiFactory.GetUiWhiteSprite(), -100);
            view.Backdrop.color = new Color32(0xDD, 0xF3, 0xEC, 0xFF);
            // The white sprite is only 4 pixels (0.04 units) wide; scale it to cover far more than any play area.
            view.Backdrop.transform.localScale = new Vector3(600f, 300f, 1f);
            view.Backdrop.transform.localPosition = new Vector3(0f, 0f, 1f);

            view.Bar = FlightStageView.CreateSprite("Bar", root.transform, bar, 1);
            FlightStageView.FitToSize(view.Bar.transform, bar, view.BarSizePx);

            var rig = new GameObject("BallRig");
            rig.transform.SetParent(root.transform, false);
            view.BallRig = rig.transform;
            view.Ball = FlightStageView.CreateSprite("Ball", rig.transform, ball, 2);
            FlightStageView.FitToSize(view.Ball.transform, ball, view.BallSizePx);
            return view;
        }
    }
}
