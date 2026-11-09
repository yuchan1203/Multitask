using Multitask.Data;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// What the six simple arcade stages (dodge, lane dodge, grid dodge, jump, enter target, click gauge) have in common:
    /// a backdrop, a player and the template of what keeps spawning. Each family adds its own pictures and tuning in its
    /// own layout class (<see cref="JumpStageLayout"/>, <see cref="DodgeStageLayout"/>, ...), which is the script on the
    /// prefab root (Assets/03.Prefabs/Minigames/Stage/*Stage.prefab). Positions, sizes and sprites are free to edit in the
    /// prefab; movement rules, keys and the vertical/horizontal orientation of a variant stay in code. Sizes are in
    /// reference UI pixels.
    /// </summary>
    public abstract class MinigameStageLayout : StageViewBase
    {
        [SerializeField] private MinigameModuleKind kind;

        [Tooltip("배경. 카메라 배경색은 렌더 텍스처에서 투명으로 나오므로 큰 사각형으로 색을 깐다.")]
        public SpriteRenderer Backdrop;

        [Header("공용")]
        [Tooltip("플레이어.")]
        public StageSprite Player;
        [Tooltip("계속 생성되는 오브젝트의 원본(비활성). 피하기 탄, 칸피하기 장애물, 점프 가시, 클릭 색종이.")]
        public StageSprite SpawnTemplate;

        public MinigameModuleKind Kind
        {
            get => kind;
            set => kind = value;
        }

        /// <summary>An empty stage of one family: a camera and a backdrop in the family's slot colour.</summary>
        public static T CreateRoot<T>(Transform parent, MinigameModuleKind kind, Color backdrop) where T : MinigameStageLayout
        {
            var root = new GameObject($"{kind}Stage");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            var layout = root.AddComponent<T>();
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
