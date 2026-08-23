using Multitask.Compatibility;
using Multitask.Data;
using Multitask.Events;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Pooling;
using Multitask.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Validation
{

    /// <summary>Play-mode helper for archery arrow speed and dual-edge target spawn verification.</summary>
    public static class ArcheryMinigameVerifier
    {
        public const string RootName = "ArcheryMinigameVerifyRoot";

        public static object Run(Phase2SpriteLibrary spriteLibrary = null)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
            {
                Object.Destroy(existing);
            }

            Phase2SpriteLibrary library = spriteLibrary ?? Object.FindFirstObjectByType<M3GameController>()?.Phase2Sprites;

            var root = new GameObject(RootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(root.transform, false);
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.08f, 0.9f);
            labelRect.anchorMax = new Vector2(0.92f, 0.98f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 24;
            label.color = Color.white;

            var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            areaGo.transform.SetParent(root.transform, false);
            var area = areaGo.GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.12f, 0.12f);
            area.anchorMax = new Vector2(0.88f, 0.88f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaGo.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.2f, 0.95f);

            var targetGo = new GameObject("Target", typeof(RectTransform), typeof(Image));
            targetGo.transform.SetParent(area, false);
            var target = targetGo.GetComponent<RectTransform>();
            target.sizeDelta = new Vector2(36f, 148f);
            var targetImage = targetGo.GetComponent<Image>();
            targetImage.color = new Color(0.28f, 0.92f, 0.42f, 1f);

            var bowGo = new GameObject("Bow", typeof(RectTransform), typeof(Image));
            bowGo.transform.SetParent(area, false);
            var bow = bowGo.GetComponent<RectTransform>();
            bow.sizeDelta = new Vector2(110f, 136f);
            var bowImage = bowGo.GetComponent<Image>();
            bowImage.color = new Color(1f, 0.6f, 0.2f, 1f);
            if (library?.ArcheryBow != null)
            {
                bowImage.sprite = library.ArcheryBow;
                bowImage.preserveAspect = true;
            }

            var arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(area, false);
            var arrow = arrowGo.GetComponent<RectTransform>();
            arrow.sizeDelta = new Vector2(48f, 168f);
            var arrowImage = arrowGo.GetComponent<Image>();
            arrowImage.color = Color.cyan;
            if (library?.ArcheryArrow != null)
            {
                arrowImage.sprite = library.ArcheryArrow;
                arrowImage.preserveAspect = true;
            }

            var moduleHost = new GameObject("ArcheryModule", typeof(ArcheryMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<ArcheryMinigameModule>();
            module.ConfigureView(bowImage, area, target, arrow, targetImage, null,
                UnityEngine.InputSystem.Key.RightShift, null, library?.ArcheryBows);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, _ => { }));
            module.StartGame();

            float targetY = module.TargetPosition.y;
            bool targetFromTop = targetY > 0f;
            bool targetFromBottom = targetY < 0f;
            bool targetSpawnOk = targetFromTop || targetFromBottom;

            module.TickGame(0.2f, true, false);
            module.TickGame(0.01f, true, true);
            float arrowStartX = arrow.anchoredPosition.x;
            for (int i = 0; i < 8; i++)
            {
                module.TickGame(1f / 60f, false, false);
            }
            float arrowDelta = arrowStartX - arrow.anchoredPosition.x;
            bool arrowSpeedOk = module.ArrowFlying && arrowDelta > 5f;

            bool ok = targetSpawnOk && arrowSpeedOk;
            label.text = ok
                ? $"OK archery targetY={targetY:F0} arrowDelta={arrowDelta:F1}"
                : $"FAIL spawn={targetSpawnOk} speed={arrowSpeedOk} targetY={targetY:F0} delta={arrowDelta:F1}";

            return new
            {
                ok,
                targetSpawnOk,
                arrowSpeedOk,
                targetY,
                targetFromTop,
                targetFromBottom,
                arrowDelta,
                arrowFlying = module.ArrowFlying
            };
        }
    }
}
