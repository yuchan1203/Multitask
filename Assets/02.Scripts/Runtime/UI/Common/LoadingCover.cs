using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Opaque black overlay above every canvas. Boot shows it while the content scene loads and the intro video warms up,
    /// so the title scene's own screens never flash through before the first video frame. Its line reads
    /// <see cref="LoadingText"/> until the intro can start, then a blinking <see cref="PressAnyKeyText"/>.
    /// </summary>
    public sealed class LoadingCover : MonoBehaviour
    {
        public const string LoadingText = "LOADING...";
        public const string PressAnyKeyText = "PRESS ANY KEY TO START";
        private const float BlinkSeconds = 1.2f;

        private TMP_Text message;
        private bool blinking;

        public string Message => message != null ? message.text : string.Empty;

        public static LoadingCover Create(Transform parent)
        {
            var root = new GameObject("LoadingCover", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Image image = root.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var line = new GameObject("Message", typeof(RectTransform));
            var rect = (RectTransform)line.transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = new Vector2(0.2f, 0.1f);
            rect.anchorMax = new Vector2(0.8f, 0.18f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = line.AddComponent<TextMeshProUGUI>();
            text.font = RuntimeFontProvider.Font;
            text.fontSize = 36;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;

            LoadingCover cover = root.AddComponent<LoadingCover>();
            cover.message = text;
            cover.Show(LoadingText, blink: false);
            return cover;
        }

        public void Show(string text, bool blink)
        {
            if (message == null)
            {
                return;
            }

            if (message.text != text) message.text = text;
            blinking = blink;
            if (!blink) message.alpha = 1f;
        }

        private void Update()
        {
            if (blinking && message != null)
            {
                message.alpha = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / BlinkSeconds));
            }
        }
    }
}
