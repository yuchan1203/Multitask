using System;
using System.Linq;
using Multitask.Audio;
using Multitask.Data;
using Multitask.Minigames;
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
                bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                Sprite initialBoard = phase2SpriteLibrary?.LaneBoards?.FirstOrDefault() ?? laneBoardSprite;
                Image board = M3UiFactory.CreateRuntimeImage("LaneBoard", area, new Vector2(500f, 125f), initialBoard != null ? Color.white : new Color(1f, 1f, 1f, 0.28f));
                board.sprite = initialBoard;
                board.preserveAspect = initialBoard != null;
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(42f, 42f), M3UiFactory.Cyan);
                Image hazard = CreateTemplateImage("LaneHazardTemplate", area, new Vector2(34f, 46f), laneHazardSprite, M3UiFactory.Magenta);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, vertical, audioService,
                    board, phase2SpriteLibrary?.LaneBoards, phase2SpriteLibrary?.LaneHitBoards);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                if (phase2SpriteLibrary?.GridBackground != null)
                {
                    Image background = M3UiFactory.CreateRuntimeImage("GridBackground", area, new Vector2(300f, 300f), Color.white);
                    background.sprite = phase2SpriteLibrary.GridBackground;
                    background.preserveAspect = true;
                }
                else
                {
                    CreateGridGuide(area);
                }
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(40f, 40f), M3UiFactory.Lime);
                player.sprite = gridPlayerSprite;
                player.preserveAspect = gridPlayerSprite != null;
                if (gridPlayerSprite != null) player.color = Color.white;
                Image hazard = CreateTemplateImage("GridHazardTemplate", area, new Vector2(32f, 44f), gridHazardSprite, M3UiFactory.Magenta);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, down, up, audioService);
                return module;
            }
            case MinigameModuleKind.Flight:
            {
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(58f, 48f), Color.white);
                player.sprite = flightPlayerSprite;
                player.preserveAspect = flightPlayerSprite != null;
                if (flightPlayerSprite != null) player.color = Color.white;
                Image obstacle = CreateTemplateImage("FlightObstacleTemplate", area, new Vector2(48f, 170f), flightObstacleSprite, M3UiFactory.Magenta);
                FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService,
                    phase2SpriteLibrary?.FlightPlayerHit, phase2SpriteLibrary?.FlightWarning);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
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
                bool vertical = definition.ControlScheme is MinigameControlScheme.WasdVertical or MinigameControlScheme.ArrowVertical;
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
                button.rectTransform.anchoredPosition = new Vector2(42f, 20f);
                Image gaugeBackground = M3UiFactory.CreateRuntimeImage("GaugeBackground", area, new Vector2(62f, 218f), M3UiFactory.PanelLight);
                gaugeBackground.rectTransform.anchoredPosition = new Vector2(-122f, 5f);
                Image gaugeFill = M3UiFactory.CreateRuntimeImage("GaugeFill", gaugeBackground.rectTransform, new Vector2(46f, 202f), M3UiFactory.Lime);
                ConfigureProceduralGauge(gaugeFill);
                TMP_Text status = M3UiFactory.CreateRuntimeText("GaugeStatus", area, "100%", 22,
                    new Vector2(0.35f, 0.03f), new Vector2(0.65f, 0.15f), Color.white);
                Image confetti = CreateTemplateImage("ConfettiTemplate", area, new Vector2(13f, 22f), null, M3UiFactory.Cyan);
                ClickGaugeMinigameModule module = area.gameObject.AddComponent<ClickGaugeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, button.rectTransform, gaugeFill, status, confetti.gameObject,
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

        public static void ConfigureProceduralGauge(Image gaugeFill)
        {
            if (gaugeFill == null)
            {
                return;
            }
            gaugeFill.sprite = null;
            gaugeFill.type = Image.Type.Filled;
            gaugeFill.fillMethod = Image.FillMethod.Vertical;
            gaugeFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        }

        private IMinigameModule CreateShootModule(RectTransform area, MinigameDefinition definition)
        {
            bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Player", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootPlayer, M3UiFactory.Cyan);
            Image shot = CreateTemplateImage("ShotTemplate", area, new Vector2(12f, 42f), phase2SpriteLibrary?.ShootProjectile, M3UiFactory.Cyan);
            Image target = CreateTemplateImage("TargetTemplate", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootTarget, M3UiFactory.Magenta);
            TMP_Text status = StatusText(area, "격추 0");
            ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, shot.gameObject, target.gameObject, status, left, right, vertical, audioService,
                player, phase2SpriteLibrary?.ShootPlayerHit, phase2SpriteLibrary?.ShootWarning);
            return module;
        }

        private IMinigameModule CreateCatchModule(RectTransform area, MinigameDefinition definition)
        {
            bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Catcher", area, new Vector2(76f, 48f), phase2SpriteLibrary?.CatchPlayer, M3UiFactory.Cyan);
            Sprite firstItem = phase2SpriteLibrary?.CatchItems?.FirstOrDefault() ?? phase2SpriteLibrary?.CatchItem;
            Image item = CreateTemplateImage("ItemTemplate", area, new Vector2(44f, 44f), firstItem, firstItem != null ? Color.white : M3UiFactory.Lime);
            TMP_Text status = StatusText(area, "받기 0");
            CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, item.gameObject, status, left, right, vertical, audioService,
                phase2SpriteLibrary?.CatchItems, phase2SpriteLibrary?.CatchMiss);
            return module;
        }

        private IMinigameModule CreateArcheryModule(RectTransform area, MinigameDefinition definition)
        {
            Image bow = RuntimeSprite("Bow", area, new Vector2(72f, 90f), phase2SpriteLibrary?.ArcheryBow, M3UiFactory.Orange);
            bow.rectTransform.anchoredPosition = new Vector2(area.rect.xMin + 90f, 0f);
            Image target = RuntimeSprite("Target", area, new Vector2(96f, 96f), phase2SpriteLibrary?.ArcheryTarget, Color.white);
            target.rectTransform.anchoredPosition = new Vector2(area.rect.xMax - 100f, 25f);
            Image arrow = RuntimeSprite("Arrow", area, new Vector2(56f, 18f), phase2SpriteLibrary?.ArcheryArrow, M3UiFactory.Cyan);
            arrow.gameObject.SetActive(false);
            TMP_Text status = StatusText(area, "활을 충전하세요");
            ArcheryMinigameModule module = area.gameObject.AddComponent<ArcheryMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(bow, area, target.rectTransform, arrow.rectTransform, target, status, ActionKey(definition.ControlScheme), audioService,
                phase2SpriteLibrary?.ArcheryBows);
            return module;
        }

        private IMinigameModule CreateBalanceModule(RectTransform area, MinigameDefinition definition)
        {
            HorizontalKeys(definition.ControlScheme, out Key left, out Key right);
            Image bar = RuntimeSprite("BalanceBar", area, new Vector2(330f, 34f), phase2SpriteLibrary?.BalanceBar, M3UiFactory.Cyan);
            Image ball = RuntimeSprite("BalanceBall", bar.rectTransform, new Vector2(48f, 48f), phase2SpriteLibrary?.BalanceBall, M3UiFactory.Orange);
            ball.rectTransform.anchoredPosition = new Vector2(0f, 32f);
            TMP_Text status = StatusText(area, "균형 100%");
            BalanceMinigameModule module = area.gameObject.AddComponent<BalanceMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, bar.rectTransform, ball.rectTransform, status, left, right, audioService);
            return module;
        }

        private IMinigameModule CreateEnterModule(RectTransform area, MinigameDefinition definition)
        {
            TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
            Image player = RuntimeSprite("Player", area, new Vector2(42f, 42f), phase2SpriteLibrary?.EnterPlayer, M3UiFactory.Cyan);
            Image target = RuntimeSprite("Target", area, new Vector2(74f, 74f), phase2SpriteLibrary?.EnterTarget, M3UiFactory.Lime);
            TMP_Text status = StatusText(area, "빛나는 목표 안으로");
            EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, target.rectTransform, target, status, left, right, down, up, audioService,
                player, phase2SpriteLibrary?.EnterPlayers, phase2SpriteLibrary?.EnterTargets);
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
                MinigameControlScheme.RightShiftAction => Key.RightShift,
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
