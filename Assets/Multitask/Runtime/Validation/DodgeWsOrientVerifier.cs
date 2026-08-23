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
    /// <summary>Play-mode helper for WS dodge bullet orientation screenshot verification.</summary>
    public static class DodgeWsOrientVerifier
    {
        public const string RootName = "DodgeWsOrientVerifyRoot";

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
            labelRect.anchorMin = new Vector2(0.2f, 0.9f);
            labelRect.anchorMax = new Vector2(0.8f, 0.98f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 28;
            label.color = Color.white;
            label.text = "DODGE WS orient check (expect Z=+90)";

            var playerGo = new GameObject("Player", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(area, false);
            var player = playerGo.GetComponent<RectTransform>();
            player.sizeDelta = new Vector2(46f, 46f);
            var playerImage = playerGo.GetComponent<Image>();
            playerImage.color = Color.cyan;

            var templateGo = new GameObject("HazardTemplate", typeof(RectTransform), typeof(Image));
            templateGo.transform.SetParent(area, false);
            templateGo.SetActive(false);
            templateGo.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 42f);
            templateGo.GetComponent<Image>().color = new Color(1f, 0.3f, 0.55f);

            var poolHost = new GameObject("Pool", typeof(PoolService));
            poolHost.transform.SetParent(root.transform, false);
            var pool = poolHost.GetComponent<PoolService>();

            var moduleHost = new GameObject("DodgeModule", typeof(DodgeMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<DodgeMinigameModule>();
            module.ConfigureView(area, player, playerImage, templateGo, true, null, null, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();
            module.SpawnHazardForTest(new Vector2(area.rect.xMin - 20f, 50f), new Vector2(90f, 0f), false);
            module.SpawnHazardForTest(new Vector2(area.rect.xMin - 20f, -50f), new Vector2(90f, 0f), true);
            for (int frame = 0; frame < 55; frame++)
            {
                module.TickGame(1f / 60f, Vector2.zero);
            }

            float playerZ = player.localEulerAngles.z;
            float hazardZ = float.NaN;
            int visibleHazards = 0;
            for (int i = 0; i < area.childCount; i++)
            {
                var child = area.GetChild(i) as RectTransform;
                if (child == null || child == player || !child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                visibleHazards++;
                if (float.IsNaN(hazardZ))
                {
                    hazardZ = child.localEulerAngles.z;
                }
            }

            bool ok = Mathf.Abs(Mathf.DeltaAngle(playerZ, 90f)) < 0.5f &&
                      Mathf.Abs(Mathf.DeltaAngle(hazardZ, 90f)) < 0.5f;
            label.text = ok
                ? $"OK WS Z=+90  player={playerZ:0.#} hazard={hazardZ:0.#}"
                : $"FAIL expect +90  player={playerZ:0.#} hazard={hazardZ:0.#}";

            return new
            {
                ok,
                playerZ,
                hazardZ,
                expectedZ = 90f,
                playerPosX = module.PlayerPosition.x,
                playerPosY = module.PlayerPosition.y,
                activeHazards = module.ActiveHazardCount,
                visibleHazards
            };
        }
    }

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

    /// <summary>Play-mode helper for shoot WS layout, beam cadence, and orientation verification.</summary>
    public static class ShootMinigameVerifier
    {
        public const string RootName = "ShootMinigameVerifyRoot";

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

            var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            areaGo.transform.SetParent(root.transform, false);
            var area = areaGo.GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.12f, 0.12f);
            area.anchorMax = new Vector2(0.88f, 0.88f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaGo.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.2f, 0.95f);

            var playerGo = new GameObject("Player", typeof(RectTransform), typeof(Image));
            playerGo.transform.SetParent(area, false);
            var player = playerGo.GetComponent<RectTransform>();
            player.sizeDelta = new Vector2(58f, 58f);
            Image playerGraphic = playerGo.GetComponent<Image>();
            playerGraphic.sprite = library?.ShootPlayer;
            playerGraphic.color = playerGraphic.sprite != null ? Color.white : new Color(0.35f, 0.9f, 1f);

            var shotGo = new GameObject("ShotTemplate", typeof(RectTransform), typeof(Image));
            shotGo.transform.SetParent(area, false);
            shotGo.SetActive(false);
            shotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(12f, 42f);
            Image shotGraphic = shotGo.GetComponent<Image>();
            shotGraphic.sprite = library?.ShootProjectile;
            shotGraphic.color = shotGraphic.sprite != null ? Color.white : Color.cyan;

            var targetGo = new GameObject("TargetTemplate", typeof(RectTransform), typeof(Image));
            targetGo.transform.SetParent(area, false);
            targetGo.SetActive(false);
            targetGo.GetComponent<RectTransform>().sizeDelta = new Vector2(58f, 58f);
            Image targetGraphic = targetGo.GetComponent<Image>();
            targetGraphic.sprite = library?.ShootTarget;
            targetGraphic.color = targetGraphic.sprite != null ? Color.white : new Color(1f, 0.28f, 0.6f);

            var poolHost = new GameObject("Pool", typeof(PoolService));
            poolHost.transform.SetParent(root.transform, false);
            var pool = poolHost.GetComponent<PoolService>();

            var moduleHost = new GameObject("ShootModule", typeof(ShootMinigameModule));
            moduleHost.transform.SetParent(root.transform, false);
            var module = moduleHost.GetComponent<ShootMinigameModule>();
            module.ConfigureView(area, player, shotGo, targetGo, null,
                vertical ? UnityEngine.InputSystem.Key.S : UnityEngine.InputSystem.Key.LeftArrow,
                vertical ? UnityEngine.InputSystem.Key.W : UnityEngine.InputSystem.Key.RightArrow,
                vertical, null, playerGraphic, library?.ShootPlayerHit, library?.ShootWarning);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();
            module.TickGame(0.45f, 0f);

            RectTransform firstBeam = null;
            for (int i = 0; i < area.childCount; i++)
            {
                var child = area.GetChild(i) as RectTransform;
                if (child == null || child == player || !child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                firstBeam = child;
                break;
            }

            bool hasMask = area.GetComponent<RectMask2D>() != null;
            bool playerOnRight = !vertical || player.anchoredPosition.x > 20f;
            bool playerFacesLeft = !vertical || Mathf.Abs(Mathf.DeltaAngle(player.localEulerAngles.z, 90f)) < 1f;
            bool beamPresent = firstBeam != null;
            bool beamFacesTravel = true;
            if (firstBeam != null)
            {
                beamFacesTravel = vertical
                    ? Mathf.Abs(Mathf.DeltaAngle(firstBeam.localEulerAngles.z, 90f)) < 1f
                    : Mathf.Abs(Mathf.DeltaAngle(firstBeam.localEulerAngles.z, 0f)) < 1f;
            }

            bool ok = hasMask && playerOnRight && playerFacesLeft && beamPresent && beamFacesTravel;
            label.text = ok
                ? $"OK shoot {(vertical ? "WS right player left beam" : "AD bottom player up beam")}"
                : $"FAIL mask={hasMask} right={playerOnRight} face={playerFacesLeft} beam={beamPresent} rot={beamFacesTravel}";

            return new
            {
                ok,
                vertical,
                hasMask,
                playerOnRight,
                playerFacesLeft,
                beamPresent,
                beamFacesTravel,
                playerX = player.anchoredPosition.x,
                activeShots = module.ActiveShotCount
            };
        }
    }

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
