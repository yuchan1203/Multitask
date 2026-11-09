using System;
using System.Linq;
using Multitask.Audio;
using Multitask.Data;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Creates a slot's minigame: the world stage comes from the family's prefab in <see cref="MinigameViewSet"/>
    /// (or <see cref="BuildDefaultStage"/> when there is none), then the module is wired with the variant's keys
    /// and orientation.
    /// </summary>
    public sealed class MinigameModuleFactory
    {
        private readonly GameSpriteLibrary spriteLibrary;
        private readonly GameAudioService audioService;
        private readonly MinigameViewSet viewSet;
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
            Sprite jumpObstacleSprite,
            MinigameViewSet viewSet = null)
        {
            this.spriteLibrary = spriteLibrary;
            this.audioService = audioService;
            this.viewSet = viewSet;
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
            if (definition.ModuleKind == MinigameModuleKind.Flight)
            {
                // Flight lives on a world-space stage rendered into the slot, not on UI images.
                return CreateFlight(area, definition);
            }

            if (definition.ModuleKind == MinigameModuleKind.Catch)
            {
                return CreateCatch(area, definition);
            }

            if (definition.ModuleKind == MinigameModuleKind.Archery)
            {
                return CreateArchery(area, definition);
            }

            if (definition.ModuleKind == MinigameModuleKind.Balance)
            {
                return CreateBalance(area, definition);
            }

            if (definition.ModuleKind == MinigameModuleKind.Shoot)
            {
                return CreateShoot(area, definition);
            }

            return CreateArcade(area, definition);
        }

        /// <summary>Dodge, lane dodge, grid dodge, jump, enter target and click gauge: one shared-layout world stage each.</summary>
        private IMinigameModule CreateArcade(RectTransform area, MinigameDefinition definition)
        {
            MinigameModuleKind kind = definition.ModuleKind;
            if (kind is not (MinigameModuleKind.LaneDodge or MinigameModuleKind.GridDodge or MinigameModuleKind.Jump or
                MinigameModuleKind.Dodge or MinigameModuleKind.ClickGauge or MinigameModuleKind.EnterTarget))
            {
                throw new InvalidOperationException($"No runtime module is registered for minigame '{definition.Id}'.");
            }

            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(kind));
            MinigameStageLayout prefab = viewSet != null ? viewSet.StageFor(kind) : null;
            if (prefab != null && !StageTypeFor(kind).IsInstanceOfType(prefab))
            {
                // A prefab that still carries another family's layout script is not usable; fall back to the code default.
                prefab = null;
            }

            MinigameStageLayout stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : BuildDefaultStage(kind, host.Root);
            stage.transform.localPosition = Vector3.zero;
            switch (kind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (LaneDodgeStageLayout)stage, left, right, MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (GridDodgeStageLayout)stage, left, right, down, up, audioService);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (JumpStageLayout)stage, ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.Dodge:
            {
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key negative, out Key positive);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (DodgeStageLayout)stage, vertical, audioService, negative, positive);
                return module;
            }
            case MinigameModuleKind.ClickGauge:
            {
                ClickGaugeMinigameModule module = area.gameObject.AddComponent<ClickGaugeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (ClickGaugeStageLayout)stage, ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            default:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureStage(host, (EnterTargetStageLayout)stage, left, right, down, up, audioService);
                return module;
            }
            }
        }

        private IMinigameModule CreateShoot(RectTransform area, MinigameDefinition definition)
        {
            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(MinigameModuleKind.Shoot));
            ShootStageView prefab = viewSet != null ? viewSet.ShootStage : null;
            ShootStageView stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : BuildDefaultShootStage(host.Root);
            stage.transform.localPosition = Vector3.zero;
            bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureStage(host, stage, left, right, vertical, audioService);
            return module;
        }

        /// <summary>The code-defined shoot stage (horizontal variant). Also the source for ShootStage.prefab.</summary>
        public ShootStageView BuildDefaultShootStage(Transform parent)
        {
            return ShootStageView.BuildDefault(parent, spriteLibrary?.ShootPlayer, spriteLibrary?.ShootPlayerHit,
                spriteLibrary?.ShootProjectile, spriteLibrary?.ShootTarget, spriteLibrary?.ShootWarning);
        }

        private IMinigameModule CreateBalance(RectTransform area, MinigameDefinition definition)
        {
            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(MinigameModuleKind.Balance));
            BalanceStageView prefab = viewSet != null ? viewSet.BalanceStage : null;
            BalanceStageView stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : BalanceStageView.BuildDefault(host.Root, spriteLibrary?.BalanceBar, spriteLibrary?.BalanceBall);
            stage.transform.localPosition = Vector3.zero;
            HorizontalKeys(definition.ControlScheme, out Key left, out Key right);
            BalanceMinigameModule module = area.gameObject.AddComponent<BalanceMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureStage(host, stage, left, right, audioService);
            return module;
        }

        private IMinigameModule CreateArchery(RectTransform area, MinigameDefinition definition)
        {
            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(MinigameModuleKind.Archery));
            ArcheryStageView prefab = viewSet != null ? viewSet.ArcheryStage : null;
            ArcheryStageView stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : ArcheryStageView.BuildDefault(host.Root, spriteLibrary?.ArcheryBow, spriteLibrary?.ArcheryArrow, spriteLibrary?.ArcheryTarget);
            stage.transform.localPosition = Vector3.zero;
            ArcheryMinigameModule module = area.gameObject.AddComponent<ArcheryMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureStage(host, stage, ActionKey(definition.ControlScheme), audioService);
            return module;
        }

        private IMinigameModule CreateCatch(RectTransform area, MinigameDefinition definition)
        {
            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(MinigameModuleKind.Catch));
            CatchStageView prefab = viewSet != null ? viewSet.CatchStage : null;
            CatchStageView stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : CatchStageView.BuildDefault(host.Root, spriteLibrary?.CatchPlayer);
            stage.transform.localPosition = Vector3.zero;
            bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureStage(host, stage, left, right, vertical, audioService);
            return module;
        }

        private IMinigameModule CreateFlight(RectTransform area, MinigameDefinition definition)
        {
            WorldStageHost host = WorldStageHost.Create(area, MinigameThemeColors.SlotBackground(MinigameModuleKind.Flight));
            FlightStageView prefab = viewSet != null ? viewSet.FlightStage : null;
            FlightStageView stage = prefab != null
                ? Object.Instantiate(prefab, host.Root, false)
                : FlightStageView.BuildDefault(host.Root, flightPlayerSprite, flightObstacleSprite, spriteLibrary?.FlightWarning);
            stage.transform.localPosition = Vector3.zero;
            FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureStage(host, stage, ActionKey(definition.ControlScheme), audioService, spriteLibrary?.FlightWarning);
            return module;
        }

        /// <summary>The code-defined look of each family (horizontal variant). Also the source for the stage prefabs.</summary>
        public MinigameStageLayout BuildDefaultStage(MinigameModuleKind kind, Transform parent)
        {
            Color backdrop = MinigameThemeColors.SlotBackground(kind);
            switch (kind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                var stage = MinigameStageLayout.CreateRoot<LaneDodgeStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                Sprite board = spriteLibrary?.LaneBackground ?? laneBoardSprite;
                stage.Board = StageSprite.Create("LaneBoard", root, board, new Vector2(500f, 125f), -10, new Color(1f, 1f, 1f, 0.28f));
                stage.Player = StageSprite.Create("Player", root, spriteLibrary?.LanePlayer, new Vector2(88f, 36f), 3, UiFactory.Cyan);
                stage.PlayerHitSprite = spriteLibrary?.LanePlayerHit;
                stage.SpawnTemplate = CreateTemplate("LaneHazardTemplate", root, laneHazardSprite, new Vector2(34f, 46f), UiFactory.Magenta);
                stage.WarningSprite = spriteLibrary?.DodgeWarning;
                return stage;
            }
            case MinigameModuleKind.GridDodge:
            {
                var stage = MinigameStageLayout.CreateRoot<GridDodgeStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                stage.Border = StageSprite.Create("GridBorder", root, null, new Vector2(292f, 292f), -11, new Color(0.34f, 0.88f, 1f, 0.35f));
                stage.Board = StageSprite.Create("GridBoard", root, spriteLibrary?.GridBackground, new Vector2(280f, 280f), -10, new Color(1f, 1f, 1f, 0.22f));
                stage.Player = StageSprite.Create("Player", root, gridPlayerSprite, new Vector2(32f, 32f), 3, UiFactory.Lime);
                stage.SpawnTemplate = CreateTemplate("GridHazardTemplate", root, gridHazardSprite, new Vector2(34f, 46f), UiFactory.Magenta);
                return stage;
            }
            case MinigameModuleKind.Jump:
            {
                var stage = MinigameStageLayout.CreateRoot<JumpStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                stage.Ground = StageSprite.Create("Ground", root, null, new Vector2(700f, 5f), -10, UiFactory.PanelLight);
                stage.Player = StageSprite.Create("Player", root, jumpPlayerSprite, new Vector2(48f, 48f), 3, Color.white);
                stage.PlayerHitSprite = spriteLibrary?.JumpPlayerHit;
                stage.SpawnTemplate = CreateTemplate("JumpObstacleTemplate", root, jumpObstacleSprite, new Vector2(48f, 44f), UiFactory.Orange);
                return stage;
            }
            case MinigameModuleKind.Dodge:
            {
                var stage = MinigameStageLayout.CreateRoot<DodgeStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                stage.Player = StageSprite.Create("Player", root, dodgePlayerSprite, new Vector2(46f, 46f), 3, UiFactory.Cyan);
                stage.SpawnTemplate = CreateTemplate("HazardTemplate", root, dodgeProjectileSprite, new Vector2(30f, 42f), UiFactory.Magenta);
                stage.HeavySprite = dodgeHeavySprite;
                stage.WarningSprite = spriteLibrary?.DodgeWarning;
                return stage;
            }
            case MinigameModuleKind.ClickGauge:
            {
                var stage = MinigameStageLayout.CreateRoot<ClickGaugeStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                stage.Button = StageSprite.Create("ClickButton", root, clickButtonSprite, new Vector2(118f, 118f), 3, UiFactory.Orange);
                stage.Button.Position = new Vector2(0f, 48f);
                stage.GaugeBack = StageSprite.Create("GaugeBack", root, null, new Vector2(300f, 20f), 1, UiFactory.PanelLight);
                stage.GaugeFill = StageSprite.Create("GaugeFill", root, null, new Vector2(280f, 12f), 2, UiFactory.Lime);
                stage.SpawnTemplate = CreateTemplate("ConfettiTemplate", root, null, new Vector2(13f, 22f), UiFactory.Cyan);
                return stage;
            }
            case MinigameModuleKind.EnterTarget:
            {
                var stage = MinigameStageLayout.CreateRoot<EnterTargetStageLayout>(parent, kind, backdrop);
                Transform root = stage.transform;
                stage.Target = StageSprite.Create("Target", root, spriteLibrary?.EnterTarget, new Vector2(74f, 74f), 2, UiFactory.Lime);
                stage.Player = StageSprite.Create("Player", root, spriteLibrary?.EnterPlayer, new Vector2(42f, 42f), 3, UiFactory.Cyan);
                stage.PlayerSprites = spriteLibrary?.EnterPlayers ?? Array.Empty<Sprite>();
                stage.TargetSprites = spriteLibrary?.EnterTargets ?? Array.Empty<Sprite>();
                return stage;
            }
            default:
                throw new InvalidOperationException($"No stage is defined for minigame family '{kind}'.");
            }
        }

        /// <summary>The layout class each simple family keeps on its stage prefab root.</summary>
        public static System.Type StageTypeFor(MinigameModuleKind kind)
        {
            return kind switch
            {
                MinigameModuleKind.LaneDodge => typeof(LaneDodgeStageLayout),
                MinigameModuleKind.GridDodge => typeof(GridDodgeStageLayout),
                MinigameModuleKind.Jump => typeof(JumpStageLayout),
                MinigameModuleKind.Dodge => typeof(DodgeStageLayout),
                MinigameModuleKind.ClickGauge => typeof(ClickGaugeStageLayout),
                MinigameModuleKind.EnterTarget => typeof(EnterTargetStageLayout),
                _ => typeof(MinigameStageLayout)
            };
        }

        public static MaskedFillBar ConfigureProceduralGauge(Transform parent, Vector2 trackSize, Color fillColor, bool horizontal = true)
        {
            return horizontal
                ? MaskedFillBar.CreateHorizontalGauge(parent, trackSize, fillColor)
                : MaskedFillBar.CreateVertical(parent, trackSize, fillColor);
        }

        private static StageSprite CreateTemplate(string name, Transform parent, Sprite sprite, Vector2 sizePx, Color fallback)
        {
            StageSprite template = StageSprite.Create(name, parent, sprite, sizePx, 2, fallback);
            template.gameObject.SetActive(false);
            return template;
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
    }
}
