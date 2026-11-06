using TMPro;
using UnityEngine;

namespace Multitask.UI
{
    /// <summary>
    /// Slot title lying on top of the game picture: white text on a translucent dark pill that is exactly as wide as
    /// the text, so it reads on any family's background without a title strip taking space from the play area.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public sealed class SlotTitleStyle : MonoBehaviour
    {
        private const float SidePadding = 16f;

        [SerializeField] private RectTransform backing;
        private TMP_Text text;
        private RectTransform rect;

        public void SetBacking(RectTransform value)
        {
            backing = value;
        }

        private void Awake()
        {
            text = GetComponent<TMP_Text>();
            rect = (RectTransform)transform;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Fits the pill to the current text. Runs every frame; call it to preview in edit mode.</summary>
        public void Refresh()
        {
            text ??= GetComponent<TMP_Text>();
            rect ??= (RectTransform)transform;
            if (backing == null || text == null)
            {
                return;
            }

            bool visible = text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text);
            backing.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            // The pill hugs the left-aligned text: from the title's left edge to the end of the text plus padding.
            var parent = (RectTransform)rect.parent;
            float width = Mathf.Min(text.preferredWidth + 2f * SidePadding, parent.rect.width * (rect.anchorMax.x - rect.anchorMin.x));
            backing.anchorMin = rect.anchorMin;
            backing.anchorMax = rect.anchorMax;
            backing.offsetMin = new Vector2(-SidePadding, 0f);
            backing.offsetMax = new Vector2(-SidePadding - (parent.rect.width * (rect.anchorMax.x - rect.anchorMin.x) - width), 0f);
        }
    }
}
