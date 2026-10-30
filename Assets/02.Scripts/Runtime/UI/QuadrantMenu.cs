using UnityEngine;

namespace Multitask.UI
{
    /// <summary>How the PLAY / GUIDE / SETTING words appear on the quadrant main menu.</summary>
    public enum QuadrantLabelReveal
    {
        /// <summary>All labels fade in one after another when the menu opens.</summary>
        OnEnter,
        /// <summary>A label shows only while its cell is hovered or selected.</summary>
        OnHover
    }

    /// <summary>
    /// The main menu that continues the intro's last frame: four colour cells, MULTITASK in the top right, and
    /// PLAY / GUIDE / SETTING in the other three. The intro shows only the title, so the labels fade in here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuadrantMenu : MonoBehaviour
    {
        [SerializeField] private QuadrantLabelReveal labelReveal = QuadrantLabelReveal.OnEnter;
        [Tooltip("Wait before the first label starts (lets the intro cross-fade finish).")]
        [SerializeField, Min(0f)] private float revealDelaySeconds = 0.25f;
        [SerializeField, Min(0f)] private float staggerSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.45f;
        [SerializeField] private QuadrantMenuItem[] items = System.Array.Empty<QuadrantMenuItem>();

        private float openedAt;

        public QuadrantLabelReveal LabelReveal
        {
            get => labelReveal;
            set => labelReveal = value;
        }

        public float RevealDelaySeconds => revealDelaySeconds;
        public float StaggerSeconds => staggerSeconds;
        public float FadeSeconds => fadeSeconds;
        public QuadrantMenuItem[] Items => items;

        public void Bind(QuadrantMenuItem[] menuItems)
        {
            items = menuItems ?? System.Array.Empty<QuadrantMenuItem>();
        }

        /// <summary>Seconds after opening until every label is fully shown (OnEnter mode).</summary>
        public float FullyRevealedAfter => revealDelaySeconds + staggerSeconds * Mathf.Max(0, items.Length - 1) + fadeSeconds;

        private void OnEnable()
        {
            openedAt = Time.unscaledTime;
            foreach (QuadrantMenuItem item in items)
            {
                if (item == null) continue;
                item.ResetFocus();
                item.SetLabelTarget(0f, instant: true);
            }
        }

        private void Update()
        {
            float elapsed = Time.unscaledTime - openedAt;
            float step = Time.unscaledDeltaTime / fadeSeconds;
            for (int index = 0; index < items.Length; index++)
            {
                QuadrantMenuItem item = items[index];
                if (item == null) continue;
                bool shown = labelReveal == QuadrantLabelReveal.OnEnter
                    ? elapsed >= revealDelaySeconds + staggerSeconds * index
                    : item.IsFocused;
                item.SetLabelTarget(shown ? 1f : 0f, instant: false);
                item.Step(step);
            }
        }
    }
}
