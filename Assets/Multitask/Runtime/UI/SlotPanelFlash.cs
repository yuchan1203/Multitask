using Multitask.Feedback;
using Nobi.UiRoundedCorners;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Per-slot damage flash. A strong translucent red wash draws above minigame graphics
    /// while the panel fill and title keep their theme/base colors underneath.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SlotPanelFlash : MonoBehaviour
    {
        private const float FlashSeconds = 0.7f;
        private const float OverlayPeakAlpha = 0.78f;
        // Reserved damage language (hue ~0°). Idle themes stay on other hues.
        private static readonly Color OverlayTint = new(1f, 0.12f, 0.12f, 1f);

        private int slotIndex = -1;
        private Image panel;
        private Color panelBaseColor;
        private Image overlay;
        private Canvas overlayCanvas;
        private TMP_Text title;
        private Color titleBaseColor;
        private Outline outline;
        private float remaining;

        public int SlotIndex => slotIndex;

        public void Configure(int index, Image slotPanel, TMP_Text slotTitle, Color basePanelColor)
        {
            slotIndex = index;
            panel = slotPanel;
            title = slotTitle;
            panelBaseColor = basePanelColor;
            titleBaseColor = slotTitle != null ? slotTitle.color : Color.white;
            EnsureOverlay();
            EnsureOutline();
            ResetVisuals();
        }

        public void SetBasePanelColor(Color basePanelColor)
        {
            panelBaseColor = basePanelColor;
            if (remaining <= 0f && panel != null)
            {
                panel.color = panelBaseColor;
                RefreshRoundedCorners(panel);
            }
        }

        public void Trigger()
        {
            remaining = FlashSeconds;
            if (overlay != null)
            {
                overlay.gameObject.SetActive(true);
                overlay.transform.SetAsLastSibling();
            }

            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = 200 + slotIndex;
            }
        }

        private void LateUpdate()
        {
            if (remaining <= 0f)
            {
                return;
            }

            remaining -= Time.deltaTime;
            float normalized = Mathf.Clamp01(remaining / FlashSeconds);
            float pulse = normalized * normalized;

            if (overlay != null)
            {
                Color color = OverlayTint;
                color.a = pulse * OverlayPeakAlpha;
                overlay.color = color;
                overlay.transform.SetAsLastSibling();
            }

            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = 200 + slotIndex;
            }

            if (panel != null)
            {
                panel.color = panelBaseColor;
                RefreshRoundedCorners(panel);
            }

            if (title != null)
            {
                title.color = titleBaseColor;
            }

            if (outline != null)
            {
                outline.enabled = pulse > 0.04f;
                outline.effectColor = new Color(1f, 0.18f, 0.18f, Mathf.Clamp01(pulse * 1.2f));
            }

            if (remaining <= 0f)
            {
                ResetVisuals();
            }
        }

        private void ResetVisuals()
        {
            remaining = 0f;
            if (overlay != null)
            {
                Color color = OverlayTint;
                color.a = 0f;
                overlay.color = color;
                overlay.gameObject.SetActive(false);
            }

            if (panel != null)
            {
                panel.color = panelBaseColor;
                RefreshRoundedCorners(panel);
            }

            if (title != null)
            {
                title.color = titleBaseColor;
            }

            if (outline != null)
            {
                outline.enabled = false;
            }
        }

        private void EnsureOverlay()
        {
            if (overlay != null)
            {
                return;
            }

            RectTransform rect = M3UiFactory.CreateStretchRect("HitFlash", transform);
            overlay = rect.gameObject.AddComponent<Image>();
            overlay.sprite = M3UiFactory.GetUiWhiteSprite();
            overlay.type = Image.Type.Simple;
            overlay.raycastTarget = false;
            overlay.color = new Color(OverlayTint.r, OverlayTint.g, OverlayTint.b, 0f);

            overlayCanvas = rect.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 200 + Mathf.Max(0, slotIndex);
            rect.SetAsLastSibling();
        }

        private void EnsureOutline()
        {
            if (outline != null || panel == null)
            {
                return;
            }

            outline = panel.gameObject.GetComponent<Outline>();
            if (outline == null)
            {
                outline = panel.gameObject.AddComponent<Outline>();
            }

            outline.effectDistance = new Vector2(3f, -3f);
            outline.useGraphicAlpha = true;
            outline.enabled = false;
        }

        private static void RefreshRoundedCorners(Image panelImage)
        {
            if (panelImage != null && panelImage.TryGetComponent(out ImageWithRoundedCorners roundedCorners))
            {
                roundedCorners.Refresh();
            }
        }
    }
}
