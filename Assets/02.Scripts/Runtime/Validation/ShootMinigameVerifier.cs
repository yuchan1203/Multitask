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
}
