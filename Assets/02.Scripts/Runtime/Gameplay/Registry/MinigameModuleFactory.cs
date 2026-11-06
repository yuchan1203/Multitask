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
    /// Creates a slot's minigame: the view comes from the family's prefab in <see cref="MinigameViewSet"/>
    /// (or <see cref="BuildDefaultView"/> when there is none), then the module is wired with the variant's keys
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

            MinigameViewLayout view = AcquireView(definition.ModuleKind, area);
            switch (definition.ModuleKind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                if (vertical)
                {
                    view.Background.rectTransform.sizeDelta = view.VerticalBackgroundSize;
                    view.Background.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                    view.Player.rectTransform.sizeDelta = view.VerticalPlayerSize;
                }
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.Player, view.SpawnTemplate.gameObject, left, right, vertical, audioService,
                    view.Background, view.Player.sprite, spriteLibrary?.LanePlayerHit, view.SpawnTemplate.sprite, spriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                EnsureRectMask(area);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.Player, view.SpawnTemplate.gameObject, left, right, down, up, audioService, view.Background);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
                EnsureRectMask(area);
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.Player, view.SpawnTemplate.gameObject, ActionKey(definition.ControlScheme), audioService,
                    spriteLibrary?.JumpPlayerHit);
                return module;
            }
            case MinigameModuleKind.Dodge:
            {
                EnsureRectMask(area);
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key negative, out Key positive);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.Player, view.SpawnTemplate.gameObject, vertical, audioService,
                    view.SpawnTemplate.sprite, dodgeHeavySprite, negative, positive, spriteLibrary?.DodgeWarning);
                return module;
            }
            case MinigameModuleKind.ClickGauge:
            {
                if (view.Button.sprite == null && index == 1)
                {
                    view.Button.color = UiFactory.Magenta;
                }
                MaskedFillBar gaugeBar = MaskedFillBar.AttachHorizontal(view.GaugeMask, view.GaugeFill);
                ClickGaugeMinigameModule module = area.gameObject.AddComponent<ClickGaugeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Button.rectTransform, gaugeBar, view.Label, view.SpawnTemplate.gameObject,
                    ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.Shoot:
            {
                EnsureRectMask(area);
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.ShotTemplate.gameObject, view.SpawnTemplate.gameObject, null, left, right, vertical,
                    audioService, view.Player, spriteLibrary?.ShootPlayerHit, spriteLibrary?.ShootWarning);
                return module;
            }
            case MinigameModuleKind.Catch:
            {
                EnsureRectMask(area);
                bool vertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.SpawnTemplate.gameObject, null, left, right, vertical, audioService,
                    spriteLibrary?.CatchItems, spriteLibrary?.CatchMiss);
                return module;
            }
            case MinigameModuleKind.Archery:
            {
                EnsureRectMask(area);
                ArcheryMinigameModule module = area.gameObject.AddComponent<ArcheryMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(view.Bow, area, view.Target.rectTransform, view.Arrow.rectTransform, view.Target, null,
                    ActionKey(definition.ControlScheme), audioService, spriteLibrary?.ArcheryBows);
                return module;
            }
            case MinigameModuleKind.Balance:
            {
                HorizontalKeys(definition.ControlScheme, out Key left, out Key right);
                BalanceMinigameModule module = area.gameObject.AddComponent<BalanceMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Bar.rectTransform, view.Ball.rectTransform, null, left, right, audioService);
                return module;
            }
            case MinigameModuleKind.EnterTarget:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, view.Player.rectTransform, view.Target.rectTransform, view.Target, null, left, right, down, up, audioService,
                    view.Player, spriteLibrary?.EnterPlayers, spriteLibrary?.EnterTargets, view.Label);
                return module;
            }
            default:
                throw new InvalidOperationException($"No runtime module is registered for minigame '{definition.Id}'.");
            }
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

        /// <summary>Instantiates the family's view prefab under <paramref name="area"/>, or builds the code default.</summary>
        public MinigameViewLayout AcquireView(MinigameModuleKind kind, RectTransform area)
        {
            MinigameViewLayout prefab = viewSet != null ? viewSet.PrefabFor(kind) : null;
            if (prefab == null)
            {
                return BuildDefaultView(kind, area);
            }

            MinigameViewLayout view = Object.Instantiate(prefab, area, false);
            view.name = prefab.name;
            // The view root must cover the play area exactly: modules place children and spawned objects in area space.
            var rect = (RectTransform)view.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return view;
        }

        /// <summary>The code-defined look of each family (horizontal variant). Also the source for the view prefabs.</summary>
        public MinigameViewLayout BuildDefaultView(MinigameModuleKind kind, RectTransform parent)
        {
            RectTransform root = UiFactory.CreateStretchRect($"{kind}View", parent);
            MinigameViewLayout view = root.gameObject.AddComponent<MinigameViewLayout>();
            view.Kind = kind;
            switch (kind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                Sprite backgroundSprite = spriteLibrary?.LaneBackground ?? laneBoardSprite;
                view.Background = UiFactory.CreateRuntimeImage("LaneBackground", root, new Vector2(500f, 125f),
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.28f));
                view.Background.sprite = backgroundSprite;
                view.Background.preserveAspect = backgroundSprite != null;
                view.Background.rectTransform.SetAsFirstSibling();
                view.Player = RuntimeSprite("Player", root, new Vector2(88f, 36f), spriteLibrary?.LanePlayer, UiFactory.Cyan);
                view.SpawnTemplate = CreateTemplateImage("LaneHazardTemplate", root, new Vector2(34f, 46f), laneHazardSprite, UiFactory.Magenta);
                break;
            }
            case MinigameModuleKind.GridDodge:
            {
                view.Border = UiFactory.CreateRuntimeImage("GridBorder", root, new Vector2(292f, 292f), new Color(0.34f, 0.88f, 1f, 0.35f));
                view.Border.rectTransform.SetAsFirstSibling();
                Sprite backgroundSprite = spriteLibrary?.GridBackground;
                view.Background = UiFactory.CreateRuntimeImage("GridBackground", root, new Vector2(280f, 280f),
                    backgroundSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                view.Background.sprite = backgroundSprite;
                view.Background.preserveAspect = backgroundSprite != null;
                view.Background.rectTransform.SetAsFirstSibling();
                view.Player = RuntimeSprite("Player", root, new Vector2(32f, 32f), gridPlayerSprite, UiFactory.Lime);
                view.SpawnTemplate = CreateTemplateImage("GridHazardTemplate", root, new Vector2(34f, 46f), gridHazardSprite, UiFactory.Magenta);
                break;
            }
            case MinigameModuleKind.Jump:
            {
                view.Ground = UiFactory.CreateRuntimeImage("Ground", root, new Vector2(700f, 5f), UiFactory.PanelLight);
                RectTransform ground = view.Ground.rectTransform;
                ground.anchorMin = ground.anchorMax = new Vector2(0.5f, 0f);
                ground.anchoredPosition = new Vector2(0f, 10f);
                view.Player = RuntimeSprite("Player", root, new Vector2(48f, 48f), jumpPlayerSprite, Color.white);
                view.SpawnTemplate = CreateTemplateImage("JumpObstacleTemplate", root, new Vector2(48f, 44f), jumpObstacleSprite, UiFactory.Orange);
                break;
            }
            case MinigameModuleKind.Dodge:
                view.Player = RuntimeSprite("Player", root, new Vector2(46f, 46f), dodgePlayerSprite, UiFactory.Cyan);
                view.SpawnTemplate = CreateTemplateImage("HazardTemplate", root, new Vector2(30f, 42f), dodgeProjectileSprite, UiFactory.Magenta);
                break;
            case MinigameModuleKind.ClickGauge:
            {
                view.Button = RuntimeSprite("ClickButton", root, new Vector2(118f, 118f), clickButtonSprite, UiFactory.Orange);
                view.Button.rectTransform.anchoredPosition = new Vector2(0f, 48f);
                Image gaugeBackground = UiFactory.CreateRuntimeImage("GaugeBackground", root, Vector2.zero, UiFactory.PanelLight);
                RectTransform gaugeRect = gaugeBackground.rectTransform;
                gaugeRect.anchorMin = new Vector2(0.05f, 0.07f);
                gaugeRect.anchorMax = new Vector2(0.95f, 0.22f);
                gaugeRect.pivot = new Vector2(0.5f, 0.5f);
                gaugeRect.offsetMin = Vector2.zero;
                gaugeRect.offsetMax = Vector2.zero;
                MaskedFillBar gaugeBar = MaskedFillBar.CreateHorizontal(
                    gaugeRect, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f), UiFactory.Lime);
                view.GaugeMask = gaugeBar.Mask;
                view.GaugeFill = gaugeBar.Fill;
                view.Label = UiFactory.CreateRuntimeText("GaugeStatus", root, "100%", 22,
                    new Vector2(0.2f, 0.23f), new Vector2(0.8f, 0.34f), Color.white);
                view.SpawnTemplate = CreateTemplateImage("ConfettiTemplate", root, new Vector2(13f, 22f), null, UiFactory.Cyan);
                break;
            }
            case MinigameModuleKind.Shoot:
                view.Player = RuntimeSprite("Player", root, new Vector2(58f, 58f), spriteLibrary?.ShootPlayer, UiFactory.Cyan);
                view.ShotTemplate = CreateTemplateImage("ShotTemplate", root, new Vector2(12f, 42f), spriteLibrary?.ShootProjectile, UiFactory.Cyan);
                view.SpawnTemplate = CreateTemplateImage("TargetTemplate", root, new Vector2(58f, 58f), spriteLibrary?.ShootTarget, UiFactory.Magenta);
                break;
            case MinigameModuleKind.Catch:
            {
                view.Player = RuntimeSprite("Catcher", root, new Vector2(76f, 48f), spriteLibrary?.CatchPlayer, UiFactory.Cyan);
                Sprite firstItem = spriteLibrary?.CatchItems?.FirstOrDefault() ?? spriteLibrary?.CatchItem;
                view.SpawnTemplate = CreateTemplateImage("ItemTemplate", root, new Vector2(44f, 44f), firstItem, firstItem != null ? Color.white : UiFactory.Lime);
                break;
            }
            case MinigameModuleKind.Archery:
                view.Target = RuntimeSprite("Target", root, new Vector2(36f, 148f), null, new Color(0.28f, 0.92f, 0.42f, 1f));
                view.Target.type = Image.Type.Simple;
                view.Target.preserveAspect = false;
                view.Bow = RuntimeSprite("Bow", root, new Vector2(110f, 136f), spriteLibrary?.ArcheryBow, UiFactory.Orange);
                view.Bow.preserveAspect = true;
                view.Arrow = RuntimeSprite("Arrow", root, new Vector2(48f, 168f), spriteLibrary?.ArcheryArrow, UiFactory.Cyan);
                view.Arrow.preserveAspect = true;
                break;
            case MinigameModuleKind.Balance:
                view.Bar = RuntimeSprite("BalanceBar", root, new Vector2(330f, 34f), spriteLibrary?.BalanceBar, UiFactory.Cyan);
                view.Bar.rectTransform.anchoredPosition = Vector2.zero;
                // Ball must live in play-area space; parenting under the bar double-applies rotation.
                view.Ball = RuntimeSprite("BalanceBall", root, new Vector2(48f, 48f), spriteLibrary?.BalanceBall, UiFactory.Orange);
                view.Ball.rectTransform.anchoredPosition = new Vector2(0f, 30f);
                break;
            case MinigameModuleKind.EnterTarget:
                view.Player = RuntimeSprite("Player", root, new Vector2(42f, 42f), spriteLibrary?.EnterPlayer, UiFactory.Cyan);
                view.Target = RuntimeSprite("Target", root, new Vector2(74f, 74f), spriteLibrary?.EnterTarget, UiFactory.Lime);
                view.Label = UiFactory.CreateRuntimeText("TargetTimer", view.Target.transform, "5.0", 30,
                    new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.68f), Color.white);
                view.Label.transform.SetAsLastSibling();
                break;
            default:
                throw new InvalidOperationException($"No view is defined for minigame family '{kind}'.");
            }

            return view;
        }

        public static MaskedFillBar ConfigureProceduralGauge(Transform parent, Vector2 trackSize, Color fillColor, bool horizontal = true)
        {
            return horizontal
                ? MaskedFillBar.CreateHorizontalGauge(parent, trackSize, fillColor)
                : MaskedFillBar.CreateVertical(parent, trackSize, fillColor);
        }

        private static void EnsureRectMask(RectTransform area)
        {
            if (area != null && area.GetComponent<RectMask2D>() == null)
            {
                area.gameObject.AddComponent<RectMask2D>();
            }
        }

        private static Image RuntimeSprite(string name, Transform parent, Vector2 size, Sprite sprite, Color color)
        {
            Image image = UiFactory.CreateRuntimeImage(name, parent, size, sprite != null ? Color.white : color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            return image;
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

        private static Image CreateTemplateImage(string name, Transform parent, Vector2 size, Sprite sprite, Color color)
        {
            Image image = RuntimeSprite(name, parent, size, sprite, color);
            image.gameObject.SetActive(false);
            return image;
        }
    }
}
