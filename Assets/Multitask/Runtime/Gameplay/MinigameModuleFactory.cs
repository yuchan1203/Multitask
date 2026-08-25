using System;
using System.Linq;
using Multitask.Audio;
using Multitask.Data;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class MinigameModuleFactory
    {
        private readonly Phase2SpriteLibrary phase2SpriteLibrary;
        private readonly GameAudioService audioService;
        private readonly Sprite dodgePlayerSprite;
        private readonly Sprite dodgeProjectileSprite;
        private readonly Sprite dodgeHeavySprite;
        private readonly Sprite clickButtonSprite;
        private readonly Sprite laneBoardSprite;
        private readonly Sprite laneHazardSprite;
        private readonly Sprite gridPlayerSprite;
        private readonly Sprite gridHazardSprite;
        private readonly Sprite flightPlayerSprite;
        private readonly Sprite flightObstacleSprite;
        private readonly Sprite jumpPlayerSprite;
        private readonly Sprite jumpObstacleSprite;

        public MinigameModuleFactory(
            Phase2SpriteLibrary phase2SpriteLibrary,
            GameAudioService audioService,
            Sprite dodgePlayerSprite,
            Sprite dodgeProjectileSprite,
            Sprite dodgeHeavySprite,
            Sprite clickButtonSprite,
            Sprite laneBoardSprite,
            Sprite laneHazardSprite,
            Sprite gridPlayerSprite,
            Sprite gridHazardSprite,
            Sprite flightPlayerSprite,
            Sprite flightObstacleSprite,
            Sprite jumpPlayerSprite,
            Sprite jumpObstacleSprite)
        {
            this.phase2SpriteLibrary = phase2SpriteLibrary;
            this.audioService = audioService;
            this.dodgePlayerSprite = dodgePlayerSprite;
            this.dodgeProjectileSprite = dodgeProjectileSprite;
            this.dodgeHeavySprite = dodgeHeavySprite;
            this.clickButtonSprite = clickButtonSprite;
            this.laneBoardSprite = laneBoardSprite;
            this.laneHazardSprite = laneHazardSprite;
            this.gridPlayerSprite = gridPlayerSprite;
            this.gridHazardSprite = gridHazardSprite;
            this.flightPlayerSprite = flightPlayerSprite;
            this.flightObstacleSprite = flightObstacleSprite;
            this.jumpPlayerSprite = jumpPlayerSprite;
            this.jumpObstacleSprite = jumpObstacleSprite;
        }

        public IMinigameModule Create(int index, RectTransform area, MinigameDefinition definition)
        {
            switch (definition.ModuleKind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                Sprite backgroundSprite = phase2SpriteLibrary?.LaneBackground ?? laneBoardSprite;
                Vector2 backgroundSize = vertical ? new Vector2(380f, 95f) : new Vector2(500f, 125f);
                Image background = M3UiFactory.CreateRuntimeImage("LaneBackground", area, backgroundSize,
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.28f));
                background.sprite = backgroundSprite;
                background.preserveAspect = backgroundSprite != null;
                background.rectTransform.SetAsFirstSibling();
                if (vertical)
                {
                    background.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                }
                Vector2 playerSize = vertical ? new Vector2(28f, 68f) : new Vector2(88f, 36f);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, playerSize, M3UiFactory.Cyan);
                Sprite playerSprite = phase2SpriteLibrary?.LanePlayer;
                player.sprite = playerSprite;
                player.preserveAspect = playerSprite != null;
                if (playerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("LaneHazardTemplate", area, new Vector2(34f, 46f), laneHazardSprite, M3UiFactory.Magenta);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, vertical, audioService,
                    background, playerSprite, phase2SpriteLibrary?.LanePlayerHit, laneHazardSprite, phase2SpriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                EnsureRectMask(area);
                Image border = M3UiFactory.CreateRuntimeImage("GridBorder", area, new Vector2(292f, 292f),
                    new Color(0.34f, 0.88f, 1f, 0.35f));
                border.rectTransform.SetAsFirstSibling();
                Sprite backgroundSprite = phase2SpriteLibrary?.GridBackground;
                Image background = M3UiFactory.CreateRuntimeImage("GridBackground", area, new Vector2(280f, 280f),
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                background.sprite = backgroundSprite;
                background.preserveAspect = backgroundSprite != null;
                background.rectTransform.SetAsFirstSibling();
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(32f, 32f), M3UiFactory.Lime);
                player.sprite = gridPlayerSprite;
                player.preserveAspect = gridPlayerSprite != null;
                if (gridPlayerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("GridHazardTemplate", area, new Vector2(34f, 46f), gridHazardSprite, M3UiFactory.Magenta);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, down, up, audioService, background);
                return module;
            }
            case MinigameModuleKind.Flight:
            {
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(58f, 48f), Color.white);
                player.sprite = flightPlayerSprite;
                player.preserveAspect = flightPlayerSprite != null;
                if (flightPlayerSprite != null) player.color = Color.white;
                Image obstacle = CreateTemplateImage("FlightObstacleTemplate", area, new Vector2(40f, 140f), flightObstacleSprite, M3UiFactory.Magenta);
                FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService,
                    phase2SpriteLibrary?.FlightPlayerHit, phase2SpriteLibrary?.FlightWarning);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
                EnsureRectMask(area);
                Image ground = M3UiFactory.CreateRuntimeImage("Ground", area, new Vector2(700f, 5f), M3UiFactory.PanelLight);
                ground.rectTransform.anchoredPosition = new Vector2(0f, area.rect.yMin + 10f);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(48f, 48f), Color.white);
                player.sprite = jumpPlayerSprite;
                player.preserveAspect = jumpPlayerSprite != null;
                if (jumpPlayerSprite != null) player.color = Color.white;
                Image obstacle = CreateTemplateImage("JumpObstacleTemplate", area, new Vector2(48f, 44f), jumpObstacleSprite, M3UiFactory.Orange);
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService,
                    phase2SpriteLibrary?.JumpPlayerHit);
                return module;
            }
            case MinigameModuleKind.Dodge:
            {
                EnsureRectMask(area);
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key negative, out Key positive);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(46f, 46f), M3UiFactory.Cyan);
                player.sprite = dodgePlayerSprite;
                player.preserveAspect = dodgePlayerSprite != null;
                if (dodgePlayerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("HazardTemplate", area, new Vector2(30f, 42f), dodgeProjectileSprite, M3UiFactory.Magenta);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, vertical, audioService,
                    dodgeProjectileSprite, dodgeHeavySprite, negative, positive, phase2SpriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.ClickGauge:
            {
                Image button = M3UiFactory.CreateRuntimeImage("ClickButton", area, new Vector2(118f, 118f), index == 1 ? M3UiFactory.Magenta : M3UiFactory.Orange);
                button.sprite = clickButtonSprite;
                button.preserveAspect = clickButtonSprite != null;
                if (clickButtonSprite != null) button.color = Color.white;
                button.rectTransform.anchoredPosition = new Vector2(0f, 48f);
                Image gaugeBackground = M3UiFactory.CreateRuntimeImage("GaugeBackground", area, Vector2.zero, M3UiFactory.PanelLight);
                RectTransform gaugeRect = gaugeBackground.rectTransform;
                gaugeRect.anchorMin = new Vector2(0.05f, 0.07f);
                gaugeRect.anchorMax = new Vector2(0.95f, 0.22f);
                gaugeRect.pivot = new Vector2(0.5f, 0.5f);
                gaugeRect.offsetMin = Vector2.zero;
                gaugeRect.offsetMax = Vector2.zero;
                gaugeRect.sizeDelta = Vector2.zero;
                MaskedFillBar gaugeBar = MaskedFillBar.CreateHorizontal(
                    gaugeRect, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f), M3UiFactory.Lime);
                TMP_Text status = M3UiFactory.CreateRuntimeText("GaugeStatus", area, "100%", 22,
                    new Vector2(0.2f, 0.23f), new Vector2(0.8f, 0.34f), Color.white);
                Image confetti = CreateTemplateImage("ConfettiTemplate", area, new Vector2(13f, 22f), null, M3UiFactory.Cyan);
                ClickGaugeMinigameModule module = area.gameObject.AddComponent<ClickGaugeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, button.rectTransform, gaugeBar, status, confetti.gameObject,
                    ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.Shoot:
                return CreateShootModule(area, definition);
            case MinigameModuleKind.Catch:
                return CreateCatchModule(area, definition);
            case MinigameModuleKind.Archery:
                return CreateArcheryModule(area, definition);
            case MinigameModuleKind.Balance:
                return CreateBalanceModule(area, definition);
            case MinigameModuleKind.EnterTarget:
                return CreateEnterModule(area, definition);
            default:
                throw new InvalidOperationException($"No runtime module is registered for minigame '{definition.Id}'.");
            }
        }

        public static MaskedFillBar ConfigureProceduralGauge(Transform parent, Vector2 trackSize, Color fillColor, bool horizontal = true)
        {
            return horizontal
                ? MaskedFillBar.CreateHorizontalGauge(parent, trackSize, fillColor)
                : MaskedFillBar.CreateVertical(parent, trackSize, fillColor);
        }

        private IMinigameModule CreateShootModule(RectTransform area, MinigameDefinition definition)
        {
            EnsureRectMask(area);
            bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Player", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootPlayer, M3UiFactory.Cyan);
            Image shot = CreateTemplateImage("ShotTemplate", area, new Vector2(12f, 42f), phase2SpriteLibrary?.ShootProjectile, M3UiFactory.Cyan);
            Image target = CreateTemplateImage("TargetTemplate", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootTarget, M3UiFactory.Magenta);
            ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, shot.gameObject, target.gameObject, null, left, right, vertical, audioService,
                player, phase2SpriteLibrary?.ShootPlayerHit, phase2SpriteLibrary?.ShootWarning);
            return module;
        }

        private IMinigameModule CreateCatchModule(RectTransform area, MinigameDefinition definition)
        {
            EnsureRectMask(area);
            bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Catcher", area, new Vector2(76f, 48f), phase2SpriteLibrary?.CatchPlayer, M3UiFactory.Cyan);
            Sprite firstItem = phase2SpriteLibrary?.CatchItems?.FirstOrDefault() ?? phase2SpriteLibrary?.CatchItem;
            Image item = CreateTemplateImage("ItemTemplate", area, new Vector2(44f, 44f), firstItem, firstItem != null ? Color.white : M3UiFactory.Lime);
            CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, item.gameObject, null, left, right, vertical, audioService,
                phase2SpriteLibrary?.CatchItems, phase2SpriteLibrary?.CatchMiss);
            return module;
        }

        private IMinigameModule CreateArcheryModule(RectTransform area, MinigameDefinition definition)
        {
            EnsureRectMask(area);
            Image target = RuntimeSprite("Target", area, new Vector2(36f, 148f), null, new Color(0.28f, 0.92f, 0.42f, 1f));
            target.sprite = null;
            target.type = Image.Type.Simple;
            target.preserveAspect = false;
            Image bow = RuntimeSprite("Bow", area, new Vector2(110f, 136f), phase2SpriteLibrary?.ArcheryBow, M3UiFactory.Orange);
            Image arrow = RuntimeSprite("Arrow", area, new Vector2(48f, 168f), phase2SpriteLibrary?.ArcheryArrow, M3UiFactory.Cyan);
            if (arrow != null)
            {
                arrow.preserveAspect = true;
            }
            if (bow != null)
            {
                bow.preserveAspect = true;
            }
            ArcheryMinigameModule module = area.gameObject.AddComponent<ArcheryMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(bow, area, target.rectTransform, arrow.rectTransform, target, null, ActionKey(definition.ControlScheme), audioService,
                phase2SpriteLibrary?.ArcheryBows);
            return module;
        }

        private static void EnsureRectMask(RectTransform area)
        {
            if (area != null && area.GetComponent<RectMask2D>() == null)
            {
                area.gameObject.AddComponent<RectMask2D>();
            }
        }

        private IMinigameModule CreateBalanceModule(RectTransform area, MinigameDefinition definition)
        {
            HorizontalKeys(definition.ControlScheme, out Key left, out Key right);
            Image bar = RuntimeSprite("BalanceBar", area, new Vector2(330f, 34f), phase2SpriteLibrary?.BalanceBar, M3UiFactory.Cyan);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            // Ball must live in play-area space; parenting under the bar double-applies rotation.
            Image ball = RuntimeSprite("BalanceBall", area, new Vector2(48f, 48f), phase2SpriteLibrary?.BalanceBall, M3UiFactory.Orange);
            ball.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            BalanceMinigameModule module = area.gameObject.AddComponent<BalanceMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, bar.rectTransform, ball.rectTransform, null, left, right, audioService);
            return module;
        }

        private IMinigameModule CreateEnterModule(RectTransform area, MinigameDefinition definition)
        {
            TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
            Image player = RuntimeSprite("Player", area, new Vector2(42f, 42f), phase2SpriteLibrary?.EnterPlayer, M3UiFactory.Cyan);
            Image target = RuntimeSprite("Target", area, new Vector2(74f, 74f), phase2SpriteLibrary?.EnterTarget, M3UiFactory.Lime);
            TMP_Text targetTimer = M3UiFactory.CreateRuntimeText("TargetTimer", target.transform, "5.0", 30,
                new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.68f), Color.white);
            targetTimer.transform.SetAsLastSibling();
            EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, target.rectTransform, target, null, left, right, down, up, audioService,
                player, phase2SpriteLibrary?.EnterPlayers, phase2SpriteLibrary?.EnterTargets, targetTimer);
            return module;
        }

        private static Image RuntimeSprite(string name, RectTransform area, Vector2 size, Sprite sprite, Color color)
        {
            Image image = M3UiFactory.CreateRuntimeImage(name, area, size, sprite != null ? Color.white : color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            return image;
        }

        private static TMP_Text StatusText(RectTransform area, string value)
        {
            return M3UiFactory.CreateRuntimeText("Status", area, value, 21, new Vector2(0.32f, 0.02f), new Vector2(0.68f, 0.14f), Color.white);
        }

        private static void AxisKeys(MinigameControlScheme scheme, out Key negative, out Key positive)
        {
            if (scheme == MinigameControlScheme.WasdVertical)
            {
                negative = Key.S; positive = Key.W;
            }
            else if (scheme == MinigameControlScheme.ArrowVertical)
            {
                negative = Key.DownArrow; positive = Key.UpArrow;
            }
            else
            {
                HorizontalKeys(scheme, out negative, out positive);
            }
        }

        private static void HorizontalKeys(MinigameControlScheme scheme, out Key left, out Key right)
        {
            bool wasd = scheme is MinigameControlScheme.WasdHorizontal or MinigameControlScheme.WasdTwoAxis;
            left = wasd ? Key.A : Key.LeftArrow;
            right = wasd ? Key.D : Key.RightArrow;
        }

        private static void TwoAxisKeys(MinigameControlScheme scheme, out Key left, out Key right, out Key down, out Key up)
        {
            bool wasd = scheme == MinigameControlScheme.WasdTwoAxis;
            left = wasd ? Key.A : Key.LeftArrow;
            right = wasd ? Key.D : Key.RightArrow;
            down = wasd ? Key.S : Key.DownArrow;
            up = wasd ? Key.W : Key.UpArrow;
        }

        private static Key ActionKey(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.RightShiftAction => ActionKeyMap.RightShiftKey,
                MinigameControlScheme.SpaceAction => ActionKeyMap.SpaceKey,
                _ => Key.None
            };
        }

        private static Image CreateTemplateImage(string name, RectTransform area, Vector2 size, Sprite sprite, Color color)
        {
            Image image = M3UiFactory.CreateRuntimeImage(name, area, size, sprite != null ? Color.white : color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.gameObject.SetActive(false);
            return image;
        }

        private static void CreateGridGuide(RectTransform area)
        {
            for (int index = -2; index <= 2; index++)
            {
                Image horizontal = M3UiFactory.CreateRuntimeImage($"GridH{index}", area, new Vector2(620f, 2f), M3UiFactory.PanelLight);
                horizontal.rectTransform.anchoredPosition = new Vector2(0f, index * 58f);
                Image vertical = M3UiFactory.CreateRuntimeImage($"GridV{index}", area, new Vector2(2f, 300f), M3UiFactory.PanelLight);
                vertical.rectTransform.anchoredPosition = new Vector2(index * 120f, 0f);
            }
        }
    }
}
