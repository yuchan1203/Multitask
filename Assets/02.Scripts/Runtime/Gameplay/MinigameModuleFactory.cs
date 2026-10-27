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
        private readonly GameSpriteLibrary spriteLibrary;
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
            GameSpriteLibrary spriteLibrary,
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
            this.spriteLibrary = spriteLibrary;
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
                Sprite backgroundSprite = spriteLibrary?.LaneBackground ?? laneBoardSprite;
                Vector2 backgroundSize = vertical ? new Vector2(380f, 95f) : new Vector2(500f, 125f);
                Image background = UiFactory.CreateRuntimeImage("LaneBackground", area, backgroundSize,
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.28f));
                background.sprite = backgroundSprite;
                background.preserveAspect = backgroundSprite != null;
                background.rectTransform.SetAsFirstSibling();
                if (vertical)
                {
                    background.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                }
                Vector2 playerSize = vertical ? new Vector2(28f, 68f) : new Vector2(88f, 36f);
                Image player = UiFactory.CreateRuntimeImage("Player", area, playerSize, UiFactory.Cyan);
                Sprite playerSprite = spriteLibrary?.LanePlayer;
                player.sprite = playerSprite;
                player.preserveAspect = playerSprite != null;
                if (playerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("LaneHazardTemplate", area, new Vector2(34f, 46f), laneHazardSprite, UiFactory.Magenta);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, vertical, audioService,
                    background, playerSprite, spriteLibrary?.LanePlayerHit, laneHazardSprite, spriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                EnsureRectMask(area);
                Image border = UiFactory.CreateRuntimeImage("GridBorder", area, new Vector2(292f, 292f),
                    new Color(0.34f, 0.88f, 1f, 0.35f));
                border.rectTransform.SetAsFirstSibling();
                Sprite backgroundSprite = spriteLibrary?.GridBackground;
                Image background = UiFactory.CreateRuntimeImage("GridBackground", area, new Vector2(280f, 280f),
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                background.sprite = backgroundSprite;
                background.preserveAspect = backgroundSprite != null;
                background.rectTransform.SetAsFirstSibling();
                Image player = UiFactory.CreateRuntimeImage("Player", area, new Vector2(32f, 32f), UiFactory.Lime);
                player.sprite = gridPlayerSprite;
                player.preserveAspect = gridPlayerSprite != null;
                if (gridPlayerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("GridHazardTemplate", area, new Vector2(34f, 46f), gridHazardSprite, UiFactory.Magenta);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, down, up, audioService, background);
                return module;
            }
            case MinigameModuleKind.Flight:
            {
                Image player = UiFactory.CreateRuntimeImage("Player", area, new Vector2(58f, 48f), Color.white);
                player.sprite = flightPlayerSprite;
                player.preserveAspect = flightPlayerSprite != null;
                if (flightPlayerSprite != null) player.color = Color.white;
                Image obstacle = CreateTemplateImage("FlightObstacleTemplate", area, new Vector2(40f, 140f), flightObstacleSprite, UiFactory.Magenta);
                FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService,
                    spriteLibrary?.FlightPlayerHit, spriteLibrary?.FlightWarning);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
                EnsureRectMask(area);
                Image ground = UiFactory.CreateRuntimeImage("Ground", area, new Vector2(700f, 5f), UiFactory.PanelLight);
                ground.rectTransform.anchoredPosition = new Vector2(0f, area.rect.yMin + 10f);
                Image player = UiFactory.CreateRuntimeImage("Player", area, new Vector2(48f, 48f), Color.white);
                player.sprite = jumpPlayerSprite;
                player.preserveAspect = jumpPlayerSprite != null;
                if (jumpPlayerSprite != null) player.color = Color.white;
                Image obstacle = CreateTemplateImage("JumpObstacleTemplate", area, new Vector2(48f, 44f), jumpObstacleSprite, UiFactory.Orange);
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService,
                    spriteLibrary?.JumpPlayerHit);
                return module;
            }
            case MinigameModuleKind.Dodge:
            {
                EnsureRectMask(area);
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key negative, out Key positive);
                Image player = UiFactory.CreateRuntimeImage("Player", area, new Vector2(46f, 46f), UiFactory.Cyan);
                player.sprite = dodgePlayerSprite;
                player.preserveAspect = dodgePlayerSprite != null;
                if (dodgePlayerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("HazardTemplate", area, new Vector2(30f, 42f), dodgeProjectileSprite, UiFactory.Magenta);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, vertical, audioService,
                    dodgeProjectileSprite, dodgeHeavySprite, negative, positive, spriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.ClickGauge:
            {
                Image button = UiFactory.CreateRuntimeImage("ClickButton", area, new Vector2(118f, 118f), index == 1 ? UiFactory.Magenta : UiFactory.Orange);
                button.sprite = clickButtonSprite;
                button.preserveAspect = clickButtonSprite != null;
                if (clickButtonSprite != null) button.color = Color.white;
                button.rectTransform.anchoredPosition = new Vector2(0f, 48f);
                Image gaugeBackground = UiFactory.CreateRuntimeImage("GaugeBackground", area, Vector2.zero, UiFactory.PanelLight);
                RectTransform gaugeRect = gaugeBackground.rectTransform;
                gaugeRect.anchorMin = new Vector2(0.05f, 0.07f);
                gaugeRect.anchorMax = new Vector2(0.95f, 0.22f);
                gaugeRect.pivot = new Vector2(0.5f, 0.5f);
                gaugeRect.offsetMin = Vector2.zero;
                gaugeRect.offsetMax = Vector2.zero;
                gaugeRect.sizeDelta = Vector2.zero;
                MaskedFillBar gaugeBar = MaskedFillBar.CreateHorizontal(
                    gaugeRect, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f), UiFactory.Lime);
                TMP_Text status = UiFactory.CreateRuntimeText("GaugeStatus", area, "100%", 22,
                    new Vector2(0.2f, 0.23f), new Vector2(0.8f, 0.34f), Color.white);
                Image confetti = CreateTemplateImage("ConfettiTemplate", area, new Vector2(13f, 22f), null, UiFactory.Cyan);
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
            Image player = RuntimeSprite("Player", area, new Vector2(58f, 58f), spriteLibrary?.ShootPlayer, UiFactory.Cyan);
            Image shot = CreateTemplateImage("ShotTemplate", area, new Vector2(12f, 42f), spriteLibrary?.ShootProjectile, UiFactory.Cyan);
            Image target = CreateTemplateImage("TargetTemplate", area, new Vector2(58f, 58f), spriteLibrary?.ShootTarget, UiFactory.Magenta);
            ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, shot.gameObject, target.gameObject, null, left, right, vertical, audioService,
                player, spriteLibrary?.ShootPlayerHit, spriteLibrary?.ShootWarning);
            return module;
        }

        private IMinigameModule CreateCatchModule(RectTransform area, MinigameDefinition definition)
        {
            EnsureRectMask(area);
            bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Catcher", area, new Vector2(76f, 48f), spriteLibrary?.CatchPlayer, UiFactory.Cyan);
            Sprite firstItem = spriteLibrary?.CatchItems?.FirstOrDefault() ?? spriteLibrary?.CatchItem;
            Image item = CreateTemplateImage("ItemTemplate", area, new Vector2(44f, 44f), firstItem, firstItem != null ? Color.white : UiFactory.Lime);
            CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, item.gameObject, null, left, right, vertical, audioService,
                spriteLibrary?.CatchItems, spriteLibrary?.CatchMiss);
            return module;
        }

        private IMinigameModule CreateArcheryModule(RectTransform area, MinigameDefinition definition)
        {
            EnsureRectMask(area);
            Image target = RuntimeSprite("Target", area, new Vector2(36f, 148f), null, new Color(0.28f, 0.92f, 0.42f, 1f));
            target.sprite = null;
            target.type = Image.Type.Simple;
            target.preserveAspect = false;
            Image bow = RuntimeSprite("Bow", area, new Vector2(110f, 136f), spriteLibrary?.ArcheryBow, UiFactory.Orange);
            Image arrow = RuntimeSprite("Arrow", area, new Vector2(48f, 168f), spriteLibrary?.ArcheryArrow, UiFactory.Cyan);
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
                spriteLibrary?.ArcheryBows);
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
            Image bar = RuntimeSprite("BalanceBar", area, new Vector2(330f, 34f), spriteLibrary?.BalanceBar, UiFactory.Cyan);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            // Ball must live in play-area space; parenting under the bar double-applies rotation.
            Image ball = RuntimeSprite("BalanceBall", area, new Vector2(48f, 48f), spriteLibrary?.BalanceBall, UiFactory.Orange);
            ball.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            BalanceMinigameModule module = area.gameObject.AddComponent<BalanceMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, bar.rectTransform, ball.rectTransform, null, left, right, audioService);
            return module;
        }

        private IMinigameModule CreateEnterModule(RectTransform area, MinigameDefinition definition)
        {
            TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
            Image player = RuntimeSprite("Player", area, new Vector2(42f, 42f), spriteLibrary?.EnterPlayer, UiFactory.Cyan);
            Image target = RuntimeSprite("Target", area, new Vector2(74f, 74f), spriteLibrary?.EnterTarget, UiFactory.Lime);
            TMP_Text targetTimer = UiFactory.CreateRuntimeText("TargetTimer", target.transform, "5.0", 30,
                new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.68f), Color.white);
            targetTimer.transform.SetAsLastSibling();
            EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, target.rectTransform, target, null, left, right, down, up, audioService,
                player, spriteLibrary?.EnterPlayers, spriteLibrary?.EnterTargets, targetTimer);
            return module;
        }

        private static Image RuntimeSprite(string name, RectTransform area, Vector2 size, Sprite sprite, Color color)
        {
            Image image = UiFactory.CreateRuntimeImage(name, area, size, sprite != null ? Color.white : color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            return image;
        }

        private static TMP_Text StatusText(RectTransform area, string value)
        {
            return UiFactory.CreateRuntimeText("Status", area, value, 21, new Vector2(0.32f, 0.02f), new Vector2(0.68f, 0.14f), Color.white);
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
            Image image = UiFactory.CreateRuntimeImage(name, area, size, sprite != null ? Color.white : color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.gameObject.SetActive(false);
            return image;
        }

        private static void CreateGridGuide(RectTransform area)
        {
            for (int index = -2; index <= 2; index++)
            {
                Image horizontal = UiFactory.CreateRuntimeImage($"GridH{index}", area, new Vector2(620f, 2f), UiFactory.PanelLight);
                horizontal.rectTransform.anchoredPosition = new Vector2(0f, index * 58f);
                Image vertical = UiFactory.CreateRuntimeImage($"GridV{index}", area, new Vector2(2f, 300f), UiFactory.PanelLight);
                vertical.rectTransform.anchoredPosition = new Vector2(index * 120f, 0f);
            }
        }
    }
}
