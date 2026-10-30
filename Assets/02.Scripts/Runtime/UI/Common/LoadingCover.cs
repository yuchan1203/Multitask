using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Opaque black overlay above every canvas. Boot shows it while the content scene loads and the intro video warms up,
    /// so the title scene's own screens never flash through before the first video frame.
    /// </summary>
    public static class LoadingCover
    {
        public static GameObject Create(Transform parent)
        {
            var root = new GameObject("LoadingCover", typeof(RectTransform), typeof(Canvas), typeof(Image));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;
            Image image = root.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return root;
        }
    }
}
