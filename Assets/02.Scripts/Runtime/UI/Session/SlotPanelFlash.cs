using Nobi.UiRoundedCorners;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Per-slot damage flash. Theme fills (panel + play-area Image.color) are never the flash layer: a dedicated
    /// red overlay covers the whole slot above everything the game draws (sprites, the world-stage picture), below
    /// the slot title, and fades out quickly while the panel Outline pulses with it. The overlay is a child of the
    /// slot, not of the play area, so rebuilding the minigame never deletes it.
    /// Nested Canvas / overrideSorting is forbidden — it breaks RectMask2D and can leak tint
    /// onto shared UI sprites after the overlay disables.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SlotPanelFlash : MonoBehaviour
    {
        private const float FlashSeconds = 0.5f;
        private const float OverlayPeakAlpha = 0.62f;
        // Reserved damage language (hue ~0°). Idle themes stay on other hues.
        private static readonly Color OverlayTint = new(1f, 0.12f, 0.12f, 1f);

        private static Sprite ownedOverlaySprite;

        // Serialized so the UI prefab keeps the wiring that Configure set up.
        [SerializeField] private int slotIndex = -1;
        [SerializeField] private Image panel;
        [SerializeField] private Image playAreaFill;
        [SerializeField] private Color panelBaseColor;
        [SerializeField] private Image overlay;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Color titleBaseColor;
        [SerializeField] private Outline outline;
        private float remaining;

        public int SlotIndex => slotIndex;

        public void Configure(int index, Image slotPanel, Image playArea, TMP_Text slotTitle, Color basePanelColor)
        {
            slotIndex = index;
            panel = slotPanel;
            playAreaFill = playArea;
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
            if (remaining <= 0f)
            {
                ApplyThemeFills();
            }
        }

        public void Trigger()
        {
            remaining = FlashSeconds;
            EnsureOverlay();
            ParentOverlayAbovePlayArea();
            if (overlay != null)
            {
                overlay.gameObject.SetActive(true);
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

            ParentOverlayAbovePlayArea();
            if (overlay != null)
            {
                Color color = OverlayTint;
                color.a = pulse * OverlayPeakAlpha;
                overlay.color = color;
            }

            ApplyThemeFills();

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

            ApplyThemeFills();

            if (title != null)
            {
                title.color = titleBaseColor;
            }

            if (outline != null)
            {
                outline.enabled = false;
            }
        }

        private void ApplyThemeFills()
        {
            if (panel != null)
            {
                panel.color = panelBaseColor;
                RefreshRoundedCorners(panel);
            }

            if (playAreaFill != null)
            {
                playAreaFill.color = panelBaseColor;
            }
        }

        private void EnsureOverlay()
        {
            Transform parent = OverlayParent();
            if (overlay != null)
            {
                StripNestedCanvas(overlay.gameObject);
                ParentOverlayAbovePlayArea();
                return;
            }

            RectTransform rect = UiFactory.CreateStretchRect("HitFlash", parent);
            overlay = rect.gameObject.AddComponent<Image>();
            overlay.sprite = GetOwnedOverlaySprite();
            overlay.type = Image.Type.Simple;
            overlay.raycastTarget = false;
            overlay.color = new Color(OverlayTint.r, OverlayTint.g, OverlayTint.b, 0f);
            StripNestedCanvas(rect.gameObject);
            ParentOverlayAbovePlayArea();
        }

        private void ParentOverlayAbovePlayArea()
        {
            if (overlay == null)
            {
                return;
            }

            Transform parent = OverlayParent();
            if (overlay.transform.parent != parent)
            {
                overlay.transform.SetParent(parent, false);
            }

            // Right above the play area (and so above every game visual), below the title and the slot cover.
            if (playAreaFill != null && playAreaFill.transform.parent == parent)
            {
                int areaIndex = playAreaFill.transform.GetSiblingIndex();
                int overlayIndex = overlay.transform.GetSiblingIndex();
                overlay.transform.SetSiblingIndex(overlayIndex < areaIndex ? areaIndex : areaIndex + 1);
            }
        }

        private Transform OverlayParent()
        {
            return transform;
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

            outline.effectDistance = new Vector2(8f, -8f);
            outline.useGraphicAlpha = true;
            outline.enabled = false;
        }

        private static void StripNestedCanvas(GameObject overlayObject)
        {
            if (overlayObject == null || !overlayObject.TryGetComponent(out Canvas leftover))
            {
                return;
            }

            leftover.overrideSorting = false;
            if (Application.isPlaying)
            {
                Destroy(leftover);
            }
            else
            {
                DestroyImmediate(leftover);
            }
        }

        private static Sprite GetOwnedOverlaySprite()
        {
            if (ownedOverlaySprite != null)
            {
                return ownedOverlaySprite;
            }

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "HitFlashTexture",
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            ownedOverlaySprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            ownedOverlaySprite.name = "HitFlashSprite";
            ownedOverlaySprite.hideFlags = HideFlags.HideAndDontSave;
            return ownedOverlaySprite;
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
