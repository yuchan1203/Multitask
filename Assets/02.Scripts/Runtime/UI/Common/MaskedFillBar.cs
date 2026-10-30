using Nobi.UiRoundedCorners;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Solid-color bar whose visible length is controlled by a <see cref="RectMask2D"/> window
    /// so the bar visibly grows and shrinks (Image.Type.Filled needs a sprite to clip).
    /// </summary>
    public sealed class MaskedFillBar
    {
        private readonly RectTransform mask;
        private readonly RectTransform fill;
        private readonly Image fillImage;
        private readonly bool vertical;
        private readonly bool horizontalGauge;
        private readonly float fullWidth;
        private readonly float fullHeight;
        private readonly Vector2 horizontalAnchorMin;
        private readonly Vector2 horizontalAnchorMax;

        public Image Fill => fillImage;
        public RectTransform Mask => mask;
        public float Normalized { get; private set; } = 1f;

        private MaskedFillBar(
            RectTransform maskRect,
            RectTransform fillRect,
            Image image,
            bool verticalAxis,
            float width,
            float height,
            Vector2 hMin,
            Vector2 hMax,
            bool horizontalGaugeAxis = false)
        {
            mask = maskRect;
            fill = fillRect;
            fillImage = image;
            vertical = verticalAxis;
            horizontalGauge = horizontalGaugeAxis;
            fullWidth = width;
            fullHeight = height;
            horizontalAnchorMin = hMin;
            horizontalAnchorMax = hMax;
        }

        public static MaskedFillBar CreateVertical(Transform parent, Vector2 trackSize, Color fillColor, float bottomPadding = 8f)
        {
            RectTransform maskRect = CreateMask("GaugeMask", parent, trackSize, new Vector2(0.5f, 0f));
            maskRect.anchorMin = maskRect.anchorMax = new Vector2(0.5f, 0f);
            maskRect.pivot = new Vector2(0.5f, 0f);
            maskRect.anchoredPosition = new Vector2(0f, bottomPadding);

            Image fillImage = CreateFill("GaugeFill", maskRect, trackSize, fillColor, new Vector2(0.5f, 0f));
            fillImage.rectTransform.anchoredPosition = Vector2.zero;

            var bar = new MaskedFillBar(maskRect, fillImage.rectTransform, fillImage, true, trackSize.x, trackSize.y, default, default);
            bar.SetNormalized(1f);
            return bar;
        }

        public static MaskedFillBar CreateHorizontalGauge(Transform parent, Vector2 trackSize, Color fillColor, float leftPadding = 8f)
        {
            RectTransform maskRect = CreateMask("GaugeMask", parent, trackSize, new Vector2(0f, 0.5f));
            maskRect.anchorMin = maskRect.anchorMax = new Vector2(0f, 0.5f);
            maskRect.pivot = new Vector2(0f, 0.5f);
            maskRect.anchoredPosition = new Vector2(leftPadding, 0f);

            Image fillImage = CreateFill("GaugeFill", maskRect, trackSize, fillColor, new Vector2(0f, 0.5f));
            fillImage.rectTransform.anchoredPosition = Vector2.zero;

            var bar = new MaskedFillBar(
                maskRect,
                fillImage.rectTransform,
                fillImage,
                false,
                trackSize.x,
                trackSize.y,
                default,
                default,
                horizontalGaugeAxis: true);
            bar.SetNormalized(1f);
            return bar;
        }

        public static MaskedFillBar CreateHorizontal(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor, float cornerRadius = 0f)
        {
            RectTransform maskRect = CreateMask("HealthMask", parent, Vector2.zero, new Vector2(0f, 0.5f));
            maskRect.anchorMin = anchorMin;
            maskRect.anchorMax = new Vector2(anchorMin.x, anchorMax.y);
            maskRect.pivot = new Vector2(0f, 0.5f);
            maskRect.offsetMin = Vector2.zero;
            maskRect.offsetMax = Vector2.zero;

            Image fillImage = CreateFill("HealthFill", maskRect, Vector2.zero, fillColor, new Vector2(0f, 0.5f));
            fillImage.rectTransform.anchorMin = Vector2.zero;
            fillImage.rectTransform.anchorMax = Vector2.one;
            fillImage.rectTransform.offsetMin = Vector2.zero;
            fillImage.rectTransform.offsetMax = Vector2.zero;
            ApplyRoundedCorners(fillImage, cornerRadius);

            var bar = new MaskedFillBar(
                maskRect,
                fillImage.rectTransform,
                fillImage,
                false,
                Mathf.Max(0.0001f, anchorMax.x - anchorMin.x),
                1f,
                anchorMin,
                anchorMax);
            bar.SetNormalized(1f);
            return bar;
        }

        /// <summary>
        /// Rebuilds the controller for a horizontal bar that already exists (for example inside the UI prefab).
        /// The mask's current anchors are taken as the full-length range.
        /// </summary>
        public static MaskedFillBar AttachHorizontal(RectTransform maskRect, Image fillImage)
        {
            if (maskRect == null || fillImage == null)
            {
                return null;
            }

            Vector2 anchorMin = maskRect.anchorMin;
            Vector2 anchorMax = maskRect.anchorMax;
            var bar = new MaskedFillBar(
                maskRect,
                fillImage.rectTransform,
                fillImage,
                false,
                Mathf.Max(0.0001f, anchorMax.x - anchorMin.x),
                1f,
                anchorMin,
                anchorMax);
            bar.SetNormalized(1f);
            return bar;
        }

        public void SetNormalized(float value)
        {
            Normalized = Mathf.Clamp01(value);
            if (vertical)
            {
                mask.sizeDelta = new Vector2(fullWidth, fullHeight * Normalized);
                fill.sizeDelta = new Vector2(fullWidth, fullHeight);
                fill.anchoredPosition = Vector2.zero;
                return;
            }

            if (horizontalGauge)
            {
                mask.sizeDelta = new Vector2(fullWidth * Normalized, fullHeight);
                fill.sizeDelta = new Vector2(fullWidth, fullHeight);
                fill.anchoredPosition = Vector2.zero;
                return;
            }

            float maxX = Mathf.Lerp(horizontalAnchorMin.x, horizontalAnchorMax.x, Normalized);
            mask.anchorMin = horizontalAnchorMin;
            mask.anchorMax = new Vector2(Mathf.Max(horizontalAnchorMin.x, maxX), horizontalAnchorMax.y);
            mask.offsetMin = Vector2.zero;
            mask.offsetMax = Vector2.zero;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        public Color Color
        {
            get => fillImage != null ? fillImage.color : Color.white;
            set
            {
                if (fillImage != null)
                {
                    fillImage.color = value;
                }
            }
        }

        private static RectTransform CreateMask(string name, Transform parent, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateFill(string name, Transform parent, Vector2 size, Color color, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.pivot = pivot;
            rect.anchorMin = rect.anchorMax = pivot;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.sprite = null;
            image.type = Image.Type.Simple;
            return image;
        }

        private static void ApplyRoundedCorners(Image image, float cornerRadius)
        {
            if (image == null || cornerRadius <= 0f)
            {
                return;
            }

            ImageWithRoundedCorners roundedCorners = image.gameObject.AddComponent<ImageWithRoundedCorners>();
            roundedCorners.radius = cornerRadius;
            roundedCorners.Validate();
            roundedCorners.Refresh();
        }
    }
}
