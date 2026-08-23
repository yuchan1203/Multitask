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
}
