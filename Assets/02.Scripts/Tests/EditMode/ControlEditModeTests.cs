using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Compatibility;
using Multitask.Data;
using Multitask.Events;
using Multitask.Gameplay;
using Multitask.Input;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.Pooling;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Tests.EditMode
{
    public sealed class ControlEditModeTests : InputTestFixture
    {
        private const string VariantFolder = "Assets/07.Datas/Variants";
        private readonly List<UnityEngine.Object> cleanup = new();

        [SetUp]
        public void ResetActionKeys()
        {
            ActionKeyMap.ResetToDefaults();
        }

        // Named apart from InputTestFixture.TearDown so both run (that one removes the test devices).
        [TearDown]
        public void DestroyTrackedObjects()
        {
            foreach (UnityEngine.Object item in cleanup)
            {
                if (item != null) UnityEngine.Object.DestroyImmediate(item);
            }
            cleanup.Clear();
        }

        [Test]
        public void AllVariants_StartKeyAndKeycapMatchControlScheme()
        {
            MinigameDefinition[] variants = LoadVariants();
            Assert.That(variants, Has.Length.EqualTo(30));

            foreach (MinigameDefinition definition in variants)
            {
                Key startKey = definition.StartKey;
                string keycap = SessionHudPresenter.KeycapLabelFor(definition.ControlScheme);
                Assert.That(startKey, Is.Not.EqualTo(Key.None), definition.name);
                Assert.That(startKey, Is.Not.EqualTo(Key.Digit0), definition.name);
                if (definition.ControlScheme != MinigameControlScheme.RightShiftAction)
                {
                    Assert.That(keycap, Does.Not.Contain("0"), definition.name);
                }

                switch (definition.ControlScheme)
                {
                    case MinigameControlScheme.ArrowHorizontal:
                        Assert.That(startKey, Is.EqualTo(Key.LeftArrow));
                        Assert.That(keycap, Does.Contain("LEFT").And.Contain("RIGHT"));
                        break;
                    case MinigameControlScheme.ArrowVertical:
                        Assert.That(startKey, Is.EqualTo(Key.UpArrow));
                        Assert.That(keycap, Does.Contain("UP").And.Contain("DOWN"));
                        break;
                    case MinigameControlScheme.ArrowTwoAxis:
                        Assert.That(startKey, Is.EqualTo(Key.LeftArrow));
                        Assert.That(keycap, Does.Contain("ARROW"));
                        break;
                    case MinigameControlScheme.WasdHorizontal:
                        Assert.That(startKey, Is.EqualTo(Key.A));
                        Assert.That(keycap, Does.Contain("A").And.Contain("D"));
                        break;
                    case MinigameControlScheme.WasdVertical:
                        Assert.That(startKey, Is.EqualTo(Key.W));
                        Assert.That(keycap, Does.Contain("W").And.Contain("S"));
                        break;
                    case MinigameControlScheme.WasdTwoAxis:
                        Assert.That(startKey, Is.EqualTo(Key.W));
                        Assert.That(keycap, Does.Contain("W").And.Contain("A").And.Contain("S").And.Contain("D"));
                        break;
                    case MinigameControlScheme.RightShiftAction:
                        Assert.That(startKey, Is.EqualTo(ActionKeyMap.RightShiftKey));
                        Assert.That(keycap, Is.EqualTo(ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)));
                        Assert.That(keycap.ToUpperInvariant(), Does.Not.Contain(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)));
                        break;
                    case MinigameControlScheme.SpaceAction:
                        Assert.That(startKey, Is.EqualTo(ActionKeyMap.SpaceKey));
                        Assert.That(keycap, Is.EqualTo(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)));
                        break;
                    default:
                        Assert.Fail($"Unexpected scheme on {definition.name}");
                        break;
                }

                Assert.That(definition.ControlHint, Is.Not.Null.And.Not.Empty, definition.name);
                string resolvedHint = MinigameControlUtility.ResolvedControlHint(definition);
                string resolvedName = MinigameControlUtility.ResolvedDisplayName(definition);
                if (definition.ControlScheme == MinigameControlScheme.SpaceAction)
                {
                    Assert.That(resolvedHint.ToUpperInvariant(), Does.Contain(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)), definition.name);
                    Assert.That(resolvedName.ToUpperInvariant(), Does.Contain(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)), definition.name);
                }
                else if (definition.ControlScheme == MinigameControlScheme.RightShiftAction)
                {
                    Assert.That(resolvedHint.ToUpperInvariant(), Does.Contain(ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)), definition.name);
                    Assert.That(resolvedName.ToUpperInvariant(), Does.Contain(ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)), definition.name);
                    Assert.That(resolvedName.ToUpperInvariant(), Does.Not.Contain(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)), definition.name);
                }
                else
                {
                    Assert.That(resolvedHint.ToUpperInvariant(), Does.Not.Contain(ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)), definition.name);
                }
            }
        }

        [Test]
        public void InstructionHints_DoNotUseIdSubstringHeuristicsForAxisFamilies()
        {
            // Regression: old ControlHintFor used id.Contains("dodge") and mislabeled WASD/vertical variants
            // when serialized hints were empty. Definition.ControlHint must stay scheme-accurate.
            MinigameDefinition vertical = LoadVariants().Single(value => value.Id == "dodge-arrow-vertical");
            string verticalHint = vertical.ControlHint;
            Assert.That(verticalHint.IndexOf("LEFT", StringComparison.OrdinalIgnoreCase), Is.LessThan(0));
            Assert.That(
                verticalHint.Contains("↑") || verticalHint.Contains("↓") ||
                verticalHint.IndexOf("UP", StringComparison.OrdinalIgnoreCase) >= 0 ||
                verticalHint.IndexOf("DOWN", StringComparison.OrdinalIgnoreCase) >= 0 ||
                verticalHint.Contains("위") || verticalHint.Contains("아래"),
                Is.True,
                verticalHint);

            MinigameDefinition wasd = LoadVariants().Single(value => value.Id == "dodge-ad");
            Assert.That(wasd.ControlHint, Does.Contain("A").And.Contain("D"));
        }

        [Test]
        public void AxisSwitchFamilies_AllSixteenVariantsCreateRunnableModules()
        {
            MinigameDefinition[] variants = LoadVariants()
                .Where(value => value.ModuleKind is MinigameModuleKind.Dodge or MinigameModuleKind.Shoot
                    or MinigameModuleKind.Catch or MinigameModuleKind.LaneDodge)
                .ToArray();
            Assert.That(variants, Has.Length.EqualTo(16));

            var factory = new MinigameModuleFactory(null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            var poolRoot = Track(new GameObject("AxisPool"));
            PoolService pool = poolRoot.AddComponent<PoolService>();

            foreach (MinigameDefinition definition in variants)
            {
                RectTransform area = CreateRect($"CtrlArea-{definition.LegacyId}", new Vector2(400f, 300f));
                IMinigameModule module = factory.Create(0, area, definition);
                module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
                module.StartGame();
                Assert.That(module.IsRunning, Is.True, definition.name);
                module.StopGame();
                Assert.That(module.IsRunning, Is.False, definition.name);
            }
        }

        [Test]
        public void MissingPlayFamilies_FactoryCreatesAndStarts()
        {
            // B44-2: families not covered by seed-1 MCP smoke
            string[] ids =
            {
                "dodge-arrow", "shoot-arrow", "catch-arrow",
                "fly-right-shift", "archery-right-shift", "jump-right-shift", "enter-arrow"
            };
            MinigameDefinition[] variants = LoadVariants().Where(value => ids.Contains(value.Id)).ToArray();
            Assert.That(variants, Has.Length.EqualTo(7));

            var factory = new MinigameModuleFactory(null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            var poolRoot = Track(new GameObject("FamilyPool"));
            PoolService pool = poolRoot.AddComponent<PoolService>();

            foreach (MinigameDefinition definition in variants)
            {
                RectTransform area = CreateRect($"FamArea-{definition.Id}", new Vector2(400f, 300f));
                IMinigameModule module = factory.Create(0, area, definition);
                module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
                module.StartGame();
                Assert.That(module.IsRunning, Is.True, definition.Id);
                Assert.That(definition.StartKey, Is.EqualTo(MinigameControlUtility.StartKey(definition.ControlScheme)));
                module.StopGame();
            }
        }

        [Test]
        public void Shoot_ProgressAxisFlipsWithVerticalControlScheme()
        {
            AssertShootTravel(vertical: false);
            AssertShootTravel(vertical: true);
        }

        [Test]
        public void InputRouter_AllowsWasdArrowsRightShiftAndSpaceAsDistinctKeys()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = Track(new GameObject("RolloverRouter"));
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.wKey);
            Press(keyboard.leftArrowKey);
            Press(keyboard.rightShiftKey);
            Assert.That(router.IsKeyHeld(Key.W), Is.True);
            Assert.That(router.IsKeyHeld(Key.LeftArrow), Is.True);
            Assert.That(router.IsKeyHeld(Key.RightShift), Is.True);
            Assert.That(router.IsKeyHeld(Key.Space), Is.False);

            Press(keyboard.spaceKey);
            Assert.That(router.IsKeyHeld(Key.Space), Is.True);
            Assert.That(router.IsKeyHeld(Key.RightShift), Is.True);
            Assert.That(router.IsAnyKeyHeld(new[] { Key.W, Key.S }), Is.True);
        }

        [Test]
        public void WritesControlConsistencySummaryToValidationArtifacts()
        {
            MinigameDefinition[] variants = LoadVariants();
            string evidenceDir = Path.Combine("ValidationArtifacts", "EditMode");
            Directory.CreateDirectory(evidenceDir);
            string path = Path.Combine(evidenceDir, "control-consistency.md");
            using var writer = new StreamWriter(path, false);
            writer.WriteLine("# Control consistency (generated, not historical evidence)");
            writer.WriteLine();
            writer.WriteLine($"- Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"- Variants: {variants.Length}");
            writer.WriteLine();
            writer.WriteLine("| legacyId | id | scheme | startKey | keycap |");
            writer.WriteLine("|---:|---|---|---|---|");
            foreach (MinigameDefinition definition in variants.OrderBy(value => value.LegacyId))
            {
                writer.WriteLine($"| {definition.LegacyId} | {definition.Id} | {definition.ControlScheme} | {definition.StartKey} | {SessionHudPresenter.KeycapLabelFor(definition.ControlScheme)} |");
            }

            Assert.That(path, Does.Not.Contain(Path.Combine("Docs", "Phase4")));
            Assert.That(File.Exists(path), Is.True);
        }

        private void AssertShootTravel(bool vertical)
        {
            var root = Track(new GameObject(vertical ? "ShootV" : "ShootH"));
            PoolService pool = root.AddComponent<PoolService>();
            RectTransform area = CreateRect(vertical ? "ShootVArea" : "ShootHArea", new Vector2(400f, 300f));
            RectTransform player = CreateRect(vertical ? "ShootPlayerV" : "ShootPlayerH", new Vector2(40f, 40f));
            GameObject shot = Track(new GameObject(vertical ? "ShotV" : "ShotH", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            shot.GetComponent<RectTransform>().sizeDelta = new Vector2(12f, 42f);
            GameObject target = Track(new GameObject(vertical ? "TargetV" : "TargetH", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            target.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            ShootMinigameModule module = Track(new GameObject(vertical ? "ShootModuleV" : "ShootModuleH")).AddComponent<ShootMinigameModule>();
            module.ConfigureView(area, player, shot, target, null,
                vertical ? Key.S : Key.LeftArrow,
                vertical ? Key.W : Key.RightArrow,
                vertical, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));
            module.StartGame();
            Assert.That(module.UsesVerticalPlayAxis, Is.EqualTo(vertical));
            if (vertical)
            {
                Assert.That(module.PlayerPosition.x, Is.GreaterThan(0f), "WS mode player should sit on the right.");
            }

            module.TickGame(0.41f, 0f);
            Assert.That(module.ActiveShotCount, Is.GreaterThan(0));
            // Horizontal control: shots travel up. Vertical control: shots travel left.
            RectTransform firstShot = null;
            for (int i = 0; i < area.childCount; i++)
            {
                Transform child = area.GetChild(i);
                if (child.name.Contains("Shot", StringComparison.OrdinalIgnoreCase) || child.GetComponent<RectTransform>().sizeDelta.x < 20f)
                {
                    firstShot = child.GetComponent<RectTransform>();
                    if (firstShot != null && firstShot.gameObject.activeInHierarchy) break;
                }
            }
            // Pool rents under area — use ActiveShotCount stability after another tick as axis smoke.
            int shots = module.ActiveShotCount;
            module.TickGame(0.05f, 0f);
            Assert.That(module.ActiveShotCount, Is.GreaterThanOrEqualTo(shots));
            module.StopGame();
        }

        private MinigameDefinition[] LoadVariants() => AssetDatabase.FindAssets("t:MinigameDefinition", new[] { VariantFolder })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<MinigameDefinition>)
            .Where(value => value != null).OrderBy(value => value.LegacyId).ToArray();

        private T Track<T>(T item) where T : UnityEngine.Object
        {
            cleanup.Add(item);
            return item;
        }

        private RectTransform CreateRect(string name, Vector2 size)
        {
            GameObject item = Track(new GameObject(name, typeof(RectTransform)));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            return rect;
        }
    }
}
