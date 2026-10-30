using UnityEngine;
using UnityEngine.EventSystems;

namespace Multitask.UI
{
    /// <summary>
    /// One coloured cell of the main menu. The whole cell is the button; this adds the hover / keyboard-selection
    /// highlight and tells <see cref="QuadrantMenu"/> when the pointer is over it (for the hover label reveal).
    /// Alpha goes through CanvasGroups so the high-contrast colour pass never fights the animation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuadrantMenuItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private CanvasGroup label;
        [SerializeField] private CanvasGroup highlight;
        [SerializeField, Range(0f, 1f)] private float highlightAlpha = 0.22f;
        [SerializeField, Min(0f)] private float hoverScale = 1.06f;

        private float labelTarget;
        private float highlightTarget;
        private bool pointerInside;
        private bool selected;

        public CanvasGroup Label => label;
        public CanvasGroup Highlight => highlight;
        public bool IsFocused => pointerInside || selected;

        public void Bind(CanvasGroup labelGroup, CanvasGroup highlightGroup)
        {
            label = labelGroup;
            highlight = highlightGroup;
        }

        /// <summary>Sets where the label alpha is heading; <paramref name="instant"/> jumps there.</summary>
        public void SetLabelTarget(float alpha, bool instant)
        {
            labelTarget = alpha;
            if (instant && label != null) label.alpha = alpha;
        }

        public void Step(float deltaAlpha)
        {
            highlightTarget = IsFocused ? highlightAlpha : 0f;
            if (label != null)
            {
                label.alpha = Mathf.MoveTowards(label.alpha, labelTarget, deltaAlpha);
                float scale = Mathf.MoveTowards(label.transform.localScale.x, IsFocused ? hoverScale : 1f, deltaAlpha * 0.5f);
                label.transform.localScale = new Vector3(scale, scale, 1f);
            }

            if (highlight != null) highlight.alpha = Mathf.MoveTowards(highlight.alpha, highlightTarget, deltaAlpha);
        }

        public void ResetFocus()
        {
            pointerInside = false;
            selected = false;
            if (highlight != null) highlight.alpha = 0f;
            if (label != null) label.transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => pointerInside = true;
        public void OnPointerExit(PointerEventData eventData) => pointerInside = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;
    }
}
