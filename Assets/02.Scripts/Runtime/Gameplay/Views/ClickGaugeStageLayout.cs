using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Click gauge: press the button to fill the gauge before it drains. Prefab: ClickGaugeStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class ClickGaugeStageLayout : MinigameStageLayout
    {
        [Header("클릭 게이지")]
        [Tooltip("클릭 버튼.")]
        public StageSprite Button;
        [Tooltip("클릭 게이지 바탕(가로로 늘어나는 상자).")]
        public StageSprite GaugeBack;
        [Tooltip("클릭 게이지 채움(가로로 늘어나는 상자).")]
        public StageSprite GaugeFill;
    }
}
