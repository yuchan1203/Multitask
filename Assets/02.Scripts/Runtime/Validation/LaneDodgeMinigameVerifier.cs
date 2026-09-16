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
    /// <summary>Play-mode helper for lane dodge background/player split and dual-edge arrow verification.</summary>
    public static class LaneDodgeMinigameVerifier
    {
        public const string RootName = "LaneDodgeMinigameVerifyRoot";

        public static object Run(bool vertical = true, Phase2SpriteLibrary spriteLibrary = null)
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

            var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image));
            areaGo.transform.SetParent(root.transform, false);
            var area = areaGo.GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.12f, 0.12f);
            area.anchorMax = new Vector2(0.88f, 0.88f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaGo.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.2f, 0.95f);

            var backgroundGo = new GameObject("LaneBackground", typeof(RectTransform), typeof(Image));
            backgroundGo.transform.SetParent(area, false);
            var background = backgroundGo.GetComponent<RectTransform>();
            background.sizeDelta = new Vector2(500f, 125f);
            Image backgroundImage = backgroundGo.GetComponent<Image>();
            Sprite laneBackground = library?.LaneBackground;
            Sprite lanePlayer = library?.LanePlayer;
            Sprite lanePlayerHit = library?.LanePlayerHit;
            Sprite laneWarning = library?.DodgeWarning;
            Sprite laneHazard = null;
            backgroundImage.sprite = laneBackground;
            backgroundImage.preserveAspect = laneBackground != null;
            backgroundImage.color = Color.white;
            if (vertical)
            {
                background.localEulerAngles = new Vector3(0f, 0f, 90f);
            }

            Vector2 playerSize = vertical ? new Vector2(36f, 88f) : new Vector2(88f, 36f);
            var playerGo = new GameObject("Player", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(area, false);
            var player = playerGo.GetComponent<RectTransform>();
            player.sizeDelta = playerSize;
            Image playerGraphic = playerGo.GetComponent<Image>();
            playerGraphic.sprite = lanePlayer;
            playerGraphic.preserveAspect = lanePlayer != null;
            playerGraphic.color = lanePlayer != null ? Color.white : vertical ? new Color(0.95f, 0.35f, 1f) : new Color(0.35f, 0.9f, 1f);

            var templateGo = new GameObject("LaneHazardTemplate", typeof(RectTransform), typeof(Image));
            templateGo.transform.SetParent(area, false);
            templateGo.SetActive(false);
            templateGo.GetComponent<RectTransform>().sizeDelta = new Vector2(34f, 46f);
            Image hazardGraphic = templateGo.GetComponent<Image>();
            hazardGraphic.sprite = laneHazard;
            hazardGraphic.preserveAspect = laneHazard != null;
            hazardGraphic.color = laneHazard != null ? Color.white : new Color(1f, 0.28f, 0.6f);

            var poolHost = new GameObject("Pool", typeof(PoolService));
            poolHost.transform.SetParent(root.transform, false);
            var pool = poolHost.GetComponent<PoolService>();

            var moduleHost = new GameObject("LaneModule", typeof(LaneDodgeMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<LaneDodgeMinigameModule>();
            module.ConfigureView(area, player, playerGraphic, templateGo,
                UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.S, vertical, null,
                backgroundImage, lanePlayer, lanePlayerHit, laneHazard, laneWarning);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();

            float playerCrossAxis = vertical ? player.anchoredPosition.x : player.anchoredPosition.y;
            module.SpawnHazardForTest(2, fromNegativeEdge: true);
            module.SpawnHazardForTest(2, fromNegativeEdge: false);
            module.TickGame(0.35f, 0);

            RectTransform firstArrow = null;
            RectTransform secondArrow = null;
            for (int i = 0; i < area.childCount; i++)
            {
                var child = area.GetChild(i) as RectTransform;
                if (child == null || child == player || child == background || !child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (firstArrow == null)
                {
                    firstArrow = child;
                }
                else
                {
                    secondArrow = child;
                    break;
                }
            }

            bool playerCentered = Mathf.Abs(playerCrossAxis) < 1f;
            bool playerElongated = vertical ? player.sizeDelta.y > player.sizeDelta.x : player.sizeDelta.x > player.sizeDelta.y;
            bool dualSpawn = firstArrow != null && secondArrow != null;
            bool negativeEdgePresent = false;
            bool positiveEdgePresent = false;
            bool facingOk = true;
            foreach (RectTransform arrow in new[] { firstArrow, secondArrow })
            {
                if (arrow == null)
                {
                    continue;
                }

                float axis = vertical ? arrow.anchoredPosition.x : arrow.anchoredPosition.y;
                float playerAxis = vertical ? player.anchoredPosition.x : player.anchoredPosition.y;
                if (vertical)
                {
                    if (axis < playerAxis - 20f)
                    {
                        negativeEdgePresent = true;
                        facingOk &= Mathf.Abs(Mathf.DeltaAngle(arrow.localEulerAngles.z, 0f)) < 1f;
                    }
                    else if (axis > playerAxis + 20f)
                    {
                        positiveEdgePresent = true;
                        facingOk &= Mathf.Abs(Mathf.DeltaAngle(arrow.localEulerAngles.z, 180f)) < 1f;
                    }
                }
                else
                {
                    if (axis > playerAxis + 20f)
                    {
                        negativeEdgePresent = true;
                        facingOk &= Mathf.Abs(Mathf.DeltaAngle(arrow.localEulerAngles.z, 270f)) < 1f;
                    }
                    else if (axis < playerAxis - 20f)
                    {
                        positiveEdgePresent = true;
                        facingOk &= Mathf.Abs(Mathf.DeltaAngle(arrow.localEulerAngles.z, 90f)) < 1f;
                    }
                }
            }

            bool oppositeTravel = negativeEdgePresent && positiveEdgePresent;
            bool ok = playerCentered && playerElongated && dualSpawn && oppositeTravel && facingOk;
            label.text = ok
                ? $"OK lane {(vertical ? "WS center" : "AD center")} dual arrows facing"
                : $"FAIL center={playerCentered} shape={playerElongated} dual={dualSpawn} travel={oppositeTravel} face={facingOk}";

            return new
            {
                ok,
                vertical,
                playerCentered,
                playerElongated,
                dualSpawn,
                oppositeTravel,
                facingOk,
                playerCrossAxis,
                activeHazards = module.ActiveHazardCount,
                hasLaneBackground = laneBackground != null,
                hasLanePlayer = lanePlayer != null
            };
        }
    }
}
