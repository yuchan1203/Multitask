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
    /// <summary>Play-mode helper for XY grid-dodge arrow travel vs sprite rotation.</summary>
    public static class GridDodgeMinigameVerifier
    {
        public const string RootName = "GridDodgeMinigameVerifyRoot";

        public static object Run(Phase2SpriteLibrary spriteLibrary = null)
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
            {
                Object.Destroy(existing);
            }

            Phase2SpriteLibrary library = spriteLibrary ?? Object.FindFirstObjectByType<M3GameController>()?.Phase2Sprites;
            var controller = Object.FindFirstObjectByType<M3GameController>();
            Sprite hazardSprite = null;
            Sprite playerSprite = null;
            if (controller != null)
            {
                var hazardField = typeof(M3GameController).GetField("gridHazardSprite",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var playerField = typeof(M3GameController).GetField("gridPlayerSprite",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                hazardSprite = hazardField?.GetValue(controller) as Sprite;
                playerSprite = playerField?.GetValue(controller) as Sprite;
            }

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
            label.fontSize = 22;
            label.color = Color.white;

            var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            areaGo.transform.SetParent(root.transform, false);
            var area = areaGo.GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.18f, 0.08f);
            area.anchorMax = new Vector2(0.82f, 0.88f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaGo.GetComponent<Image>().color = new Color(0.35f, 0.12f, 0.22f, 0.95f);

            if (library?.GridBackground != null)
            {
                var bgGo = new GameObject("GridBackground", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(area, false);
                var bg = bgGo.GetComponent<RectTransform>();
                bg.sizeDelta = new Vector2(280f, 280f);
                var bgImage = bgGo.GetComponent<Image>();
                bgImage.sprite = library.GridBackground;
                bgImage.preserveAspect = true;
                bgImage.color = Color.white;
            }

            var playerGo = new GameObject("Player", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(area, false);
            var player = playerGo.GetComponent<RectTransform>();
            player.sizeDelta = new Vector2(32f, 32f);
            Image playerGraphic = playerGo.GetComponent<Image>();
            playerGraphic.sprite = playerSprite;
            playerGraphic.color = playerSprite != null ? Color.white : new Color(0.65f, 1f, 0.35f);
            playerGraphic.preserveAspect = playerSprite != null;

            var hazardGo = new GameObject("HazardTemplate", typeof(RectTransform), typeof(Image));
            hazardGo.transform.SetParent(area, false);
            hazardGo.SetActive(false);
            hazardGo.GetComponent<RectTransform>().sizeDelta = new Vector2(34f, 46f);
            Image hazardGraphic = hazardGo.GetComponent<Image>();
            hazardGraphic.sprite = hazardSprite;
            hazardGraphic.color = hazardSprite != null ? Color.white : new Color(1f, 0.28f, 0.6f);
            hazardGraphic.preserveAspect = hazardSprite != null;

            var poolHost = new GameObject("Pool", typeof(PoolService));
            poolHost.transform.SetParent(root.transform, false);
            var pool = poolHost.GetComponent<PoolService>();

            var moduleHost = new GameObject("GridDodgeModule", typeof(GridDodgeMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<GridDodgeMinigameModule>();
            module.ConfigureView(area, player, playerGraphic, hazardGo,
                UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.RightArrow,
                UnityEngine.InputSystem.Key.DownArrow, UnityEngine.InputSystem.Key.UpArrow,
                null, areaGo.transform.Find("GridBackground")?.GetComponent<Image>());
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();
            for (int i = 0; i < 8; i++)
            {
                module.TickGame(2.2f, Vector2Int.zero);
            }

            int arrowCount = 0;
            float[] rotations = new float[8];
            Vector2[] velocities = new Vector2[8];
            for (int i = 0; i < area.childCount && arrowCount < rotations.Length; i++)
            {
                Transform child = area.GetChild(i);
                if (child == player || child.name == "GridBackground" || child.name == "HazardTemplate" || !child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                rotations[arrowCount] = child.localEulerAngles.z;
                arrowCount++;
            }

            bool ok = arrowCount > 0;
            label.text = ok
                ? $"OK grid-dodge arrows x{arrowCount} (should point along travel)"
                : "FAIL no grid-dodge arrows spawned";

            return new
            {
                ok,
                arrowCount,
                rotations,
                cell = module.CurrentCell
            };
        }
    }
}
