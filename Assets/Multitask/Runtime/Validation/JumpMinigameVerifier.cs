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
    /// <summary>Play-mode helper for jump rock direction, mask, player home, and timing verification.</summary>
    public static class JumpMinigameVerifier
    {
        public const string RootName = "JumpMinigameVerifyRoot";

        public static object Run()
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
            {
                Object.Destroy(existing);
            }

            var root = new GameObject(RootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            areaGo.transform.SetParent(root.transform, false);
            var area = areaGo.GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.12f, 0.12f);
            area.anchorMax = new Vector2(0.88f, 0.88f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaGo.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.2f, 0.95f);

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

            var playerGo = new GameObject("Player", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(area, false);
            var player = playerGo.GetComponent<RectTransform>();
            player.sizeDelta = new Vector2(48f, 48f);
            playerGo.GetComponent<Image>().color = Color.cyan;

            var templateGo = new GameObject("RockTemplate", typeof(RectTransform), typeof(Image));
            templateGo.transform.SetParent(area, false);
            templateGo.SetActive(false);
            templateGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 44f);
            templateGo.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f);

            var poolHost = new GameObject("Pool", typeof(PoolService));
            poolHost.transform.SetParent(root.transform, false);
            var pool = poolHost.GetComponent<PoolService>();

            var moduleHost = new GameObject("JumpModule", typeof(JumpMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<JumpMinigameModule>();
            module.ConfigureView(area, player, playerGo.GetComponent<Image>(), templateGo, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();

            float playerStartX = player.anchoredPosition.x;
            float playerScaleX = player.localScale.x;
            module.TickGame(4.1f, false);
            module.TickGame(0.35f, false);

            RectTransform rock = null;
            for (int i = 0; i < area.childCount; i++)
            {
                var child = area.GetChild(i) as RectTransform;
                if (child != null && child != player && child.gameObject.activeInHierarchy)
                {
                    rock = child;
                    break;
                }
            }

            float rockStartX = rock != null ? rock.anchoredPosition.x : float.NaN;
            float rockStartAngle = rock != null ? rock.localEulerAngles.z : float.NaN;
            if (rock != null)
            {
                module.TickGame(0.4f, false);
            }

            float rockEndX = rock != null ? rock.anchoredPosition.x : float.NaN;
            float rockEndAngle = rock != null ? rock.localEulerAngles.z : float.NaN;
            var motion = new JumpMotionModel();
            motion.Step(0f, true);
            for (int frame = 0; frame < 28; frame++)
            {
                motion.Step(motion.AirtimeSeconds / 28f, false);
            }

            bool hasMask = area.GetComponent<RectMask2D>() != null;
            bool playerCentered = Mathf.Abs(playerStartX) < 1f;
            bool playerFacesLeft = playerScaleX < 0f;
            bool rockSpawnedLeft = !float.IsNaN(rockStartX) && rockStartX < playerStartX - 20f;
            bool rockMovedRight = !float.IsNaN(rockEndX) && rockEndX > rockStartX + 8f;
            bool rockRotated = !float.IsNaN(rockStartAngle) &&
                               Mathf.Abs(Mathf.DeltaAngle(rockEndAngle, rockStartAngle)) > 15f;
            bool airtimeOk = Mathf.Abs(motion.AirtimeSeconds - 1.2f) < 0.001f;
            bool peakOk = Mathf.Abs(motion.PeakHeight - 156f) < 0.001f;
            bool ok = hasMask && playerCentered && playerFacesLeft && rockSpawnedLeft && rockMovedRight &&
                      rockRotated && airtimeOk && peakOk && module.ActiveObstacleCount == 1;

            label.text = ok
                ? $"OK jump mask player-center rock roll air={motion.AirtimeSeconds:0.0}s peak={motion.PeakHeight:0}"
                : $"FAIL mask={hasMask} center={playerCentered} faceL={playerFacesLeft} rockL={rockSpawnedLeft} roll={rockMovedRight}/{rockRotated}";

            return new
            {
                ok,
                hasMask,
                playerCentered,
                playerFacesLeft,
                playerScaleX,
                playerStartX,
                rockStartX,
                rockEndX,
                rockStartAngle,
                rockEndAngle,
                rockMovedRight,
                rockRotated,
                obstacleSpeed = JumpMinigameModule.DefaultObstacleSpeed,
                airtimeSeconds = motion.AirtimeSeconds,
                peakHeight = motion.PeakHeight,
                activeObstacles = module.ActiveObstacleCount
            };
        }
    }
}
