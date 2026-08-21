using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Compatibility;
using Multitask.Core;
using Multitask.Data;
using Multitask.Events;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Pooling;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Multitask.Tests.EditMode
{
    public sealed class CoreEditModeTests
    {
        private const string MainScenePath = "Assets/Multitask/Scenes/Main.unity";
        private const string DifficultyFolder = "Assets/Multitask/Data/Difficulties";
        private const string MinigameFolder = "Assets/Multitask/Data/Minigames";
        private const string VariantFolder = "Assets/Multitask/Data/Variants";
        private const string SpriteFolder = "Assets/Multitask/Sprites";
        private const string AudioFolder = "Assets/Multitask/Audio";
        private const string SpriteLibraryPath = "Assets/Multitask/Data/SpriteLibrary.asset";
        private const string RuntimeFontPath = "Assets/Multitask/Resources/Fonts/BMJUA_ttf SDF 2.asset";

        private readonly List<UnityEngine.Object> cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object item in cleanup)
            {
                if (item != null) UnityEngine.Object.DestroyImmediate(item);
            }
            cleanup.Clear();
        }

        [Test]
        public void AppFlow_RejectsInvalidTransitionAndAcceptsStageFlow()
        {
            var root = Track(new GameObject("AppFlowTest"));
            AppFlowController flow = root.AddComponent<AppFlowController>();

            Assert.That(flow.TryTransition(AppFlowState.StageRunning), Is.False);
            Assert.That(flow.TryTransition(AppFlowState.Intro), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.MainMenu), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.DifficultySelect), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.SessionSetup), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.StageIntroduction), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.StageRunning), Is.True);
        }

        [Test]
        public void RunSession_ActivatesOneTwoThreeFourGamesWithoutHealing()
        {
            var events = new GameEventBus();
            var session = new RunSession(events);
            DifficultyDefinition difficulty = CreateDifficulty(10f, 2f);
            List<MinigameDefinition> definitions = CreateDefinitions();
            session.Configure(difficulty, definitions);

            float[] expectedDurations = { 10f, 15f, 20f, 2f };
            for (int stage = 0; stage < RunSession.RequiredSlotCount; stage++)
            {
                session.BeginStageIntroduction();
                Assert.That(session.NextGameIndex, Is.EqualTo(stage));
                session.StartNextStage();
                Assert.That(session.ActiveGameCount, Is.EqualTo(stage + 1));
                Assert.That(session.RemainingTime, Is.EqualTo(expectedDurations[stage]));
                if (stage == 0)
                {
                    session.ApplyDamage(3f);
                    Assert.That(session.Health, Is.EqualTo(7f));
                }
                session.Tick(expectedDurations[stage] + 0.01f);
                if (stage < RunSession.RequiredSlotCount - 1)
                {
                    Assert.That(session.Phase, Is.EqualTo(RunPhase.Ready));
                    Assert.That(session.Health, Is.EqualTo(7f));
                }
            }

            Assert.That(session.Phase, Is.EqualTo(RunPhase.Succeeded));
        }

        [Test]
        public void StageDurations_AreTenFifteenTwentyAndDifficultySeconds()
        {
            var session = new RunSession(new GameEventBus());
            DifficultyDefinition difficulty = CreateDifficulty(10f, 37f);
            session.Configure(difficulty, CreateDefinitions());

            Assert.That(session.DurationForActiveGameCount(1), Is.EqualTo(10f));
            Assert.That(session.DurationForActiveGameCount(2), Is.EqualTo(15f));
            Assert.That(session.DurationForActiveGameCount(3), Is.EqualTo(20f));
            Assert.That(session.DurationForActiveGameCount(4), Is.EqualTo(37f));
        }

        [Test]
        public void ScratchCoordinates_ConvertPositionAndTopOriginPivot()
        {
            var adapter = new ScratchCoordinateAdapter(0.01f);
            AssertVector2(adapter.ToWorld(new Vector2(240f, 180f)), new Vector2(2.4f, 1.8f));
            AssertVector2(adapter.ToViewport(new Vector2(-240f, -180f)), Vector2.zero);
            AssertVector2(adapter.ToViewport(new Vector2(240f, 180f)), Vector2.one);
            AssertVector2(adapter.CostumePivot(100f, 50f, 25f, 10f), new Vector2(0.25f, 0.8f));
        }

        [Test]
        public void PoolService_ReusesReturnedInstance()
        {
            var root = Track(new GameObject("PoolServiceTest"));
            PoolService pool = root.AddComponent<PoolService>();
            var prefab = Track(new GameObject("PoolPrefab"));
            GameObject first = pool.Rent(prefab);
            Assert.That(pool.Return(first), Is.True);
            Assert.That(pool.Rent(prefab), Is.SameAs(first));
        }

        [Test]
        public void SourceMotionModels_AreFrameRateIndependent()
        {
            float at30 = SimulateDodgeMovement(30);
            float at60 = SimulateDodgeMovement(60);
            Assert.That(Mathf.Abs(at30 - at60), Is.LessThan(8f));

            var gauge = new ClickGaugeModel();
            Assert.That(gauge.Step(1f, false), Is.False);
            Assert.That(gauge.Step(0f, true), Is.False);
            Assert.That(gauge.Step(4f, false), Is.True);

            var movement = new TwoAxisMovementModel();
            Vector2 position = movement.Step(Vector2.zero, Vector2.one, 1f, new Rect(-100f, -50f, 200f, 100f), new Vector2(10f, 10f));
            Assert.That(position.x, Is.InRange(-90f, 90f));
            Assert.That(position.y, Is.InRange(-40f, 40f));

            var jump = new JumpMotionModel();
            float maximumHeight = 0f;
            jump.Step(0f, true);
            for (int frame = 0; frame < 24; frame++) maximumHeight = Mathf.Max(maximumHeight, jump.Step(1f / 30f, false));
            Assert.That(maximumHeight, Is.EqualTo(78f));
            Assert.That(jump.Height, Is.Zero);
        }

        [Test]
        public void Balance_HasNoAutomaticDisturbanceAndFailsOnlyWhenBallLeavesBounds()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 120; frame++) Assert.That(balance.Step(1f / 60f, 0f, bounds), Is.False);
            Assert.That(balance.Angle, Is.Zero.Within(0.0001f));
            Assert.That(balance.BallPosition.x, Is.Zero.Within(0.0001f));
        }

        [Test]
        public void Catch_AllItemsAreCollectibleAndOnlyMissesCauseDamage()
        {
            var root = Track(new GameObject("CatchRulesTest"));
            PoolService pool = root.AddComponent<PoolService>();
            RectTransform area = CreateRect("CatchArea", new Vector2(400f, 300f));
            RectTransform catcher = CreateRect("Catcher", new Vector2(1200f, 1200f));
            GameObject template = Track(new GameObject("CatchItem", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            template.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
            int damage = 0;
            CatchMinigameModule module = Track(new GameObject("CatchModule")).AddComponent<CatchMinigameModule>();
            module.ConfigureView(area, catcher, template, null, UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.RightArrow, false, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, amount => damage += Mathf.RoundToInt(amount)));
            module.StartGame();
            module.TickGame(0.5f, 0f);
            Assert.That(module.CaughtCount, Is.EqualTo(1));
            Assert.That(damage, Is.Zero);

            catcher.sizeDelta = new Vector2(20f, 20f);
            module.ResetGame();
            module.StartGame();
            module.TickGame(5f, 0f);
            Assert.That(damage, Is.InRange(4, 6));
        }

        [Test]
        public void Flight_SpawnsOneTallVerticalRectanglePerInterval()
        {
            var pool = Track(new GameObject("FlightPool")).AddComponent<PoolService>();
            RectTransform area = CreateRect("FlightArea", new Vector2(400f, 300f));
            var playerObject = Track(new GameObject("FlightPlayer", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            RectTransform player = playerObject.GetComponent<RectTransform>();
            player.sizeDelta = new Vector2(42f, 42f);
            var template = Track(new GameObject("FlightObstacle", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            template.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 170f);
            FlightMinigameModule module = Track(new GameObject("FlightModule")).AddComponent<FlightMinigameModule>();
            module.ConfigureView(area, player, playerObject.GetComponent<UnityEngine.UI.Image>(), template,
                UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), pool, _ => { }));

            module.StartGame();
            module.TickGame(2.01f, false);

            Assert.That(module.ActiveObstacleCount, Is.EqualTo(1));
            Assert.That(area.childCount, Is.EqualTo(1));
            RectTransform obstacle = area.GetChild(0).GetComponent<RectTransform>();
            Assert.That(obstacle.rect.height, Is.GreaterThan(obstacle.rect.width * 2f));
        }

        [Test]
        public void Archery_ChargesReleasesAndResolvesArrowTargetCollision()
        {
            RectTransform area = CreateRect("ArcheryArea", new Vector2(400f, 300f));
            var bowObject = Track(new GameObject("Bow", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            var targetObject = Track(new GameObject("Target", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            var arrowObject = Track(new GameObject("Arrow", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            RectTransform bow = bowObject.GetComponent<RectTransform>();
            RectTransform target = targetObject.GetComponent<RectTransform>();
            RectTransform arrow = arrowObject.GetComponent<RectTransform>();
            bow.sizeDelta = new Vector2(72f, 90f);
            bow.anchoredPosition = new Vector2(-100f, 0f);
            target.sizeDelta = new Vector2(96f, 96f);
            arrow.sizeDelta = new Vector2(56f, 18f);
            ArcheryMinigameModule module = Track(new GameObject("ArcheryModule")).AddComponent<ArcheryMinigameModule>();
            module.ConfigureView(bowObject.GetComponent<UnityEngine.UI.Image>(), area, target, arrow, targetObject.GetComponent<UnityEngine.UI.Image>(), null,
                UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, _ => { }));
            module.StartGame();
            module.TickGame(0.2f, true, false);
            Assert.That(module.ChargeLevel, Is.EqualTo(1));
            target.anchoredPosition = new Vector2(100f, 0f);
            module.TickGame(0f, false, true);
            Assert.That(module.ArrowFlying, Is.True);
            module.TickGame(0.5f, false, false);
            Assert.That(module.HitCount, Is.EqualTo(1));
            Assert.That(module.ArrowFlying, Is.False);
        }

        [Test]
        public void VariantCatalog_HasExactlyTwentySixUniqueLegacyIds()
        {
            MinigameDefinition[] variants = LoadVariants();
            int[] expected = { 1, 2, 3, 4, 8, 9, 10, 11, 12, 16, 17, 18, 19, 20, 25, 26, 27, 28, 33, 34, 35, 36, 49, 50, 57, 58 };
            Assert.That(variants, Has.Length.EqualTo(26));
            Assert.That(variants.Select(value => value.LegacyId).OrderBy(value => value), Is.EqualTo(expected));
            Assert.That(variants.Count(value => value.ControlScheme == MinigameControlScheme.RightShiftAction), Is.EqualTo(4));
            UnityEngine.InputSystem.Key[] allowedKeys =
            {
                UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.W,
                UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.UpArrow,
                UnityEngine.InputSystem.Key.RightShift
            };
            Assert.That(variants.All(value => allowedKeys.Contains(MinigameControlUtility.StartKey(value.ControlScheme))), Is.True);
        }

        [Test]
        public void KeyboardBindings_ExcludeSpaceAndLegacyZero()
        {
            string inputActions = File.ReadAllText("Assets/InputSystem_Actions.inputactions");
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/space"));
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/digit0"));
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/leftShift"));
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/numpad0"));
        }

        [Test]
        public void ClickGauge_UsesProceduralVerticalShapeWithoutFrameSprites()
        {
            var gaugeObject = Track(new GameObject("Gauge", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            UnityEngine.UI.Image gauge = gaugeObject.GetComponent<UnityEngine.UI.Image>();
            MinigameModuleFactory.ConfigureProceduralGauge(gauge);

            Assert.That(gauge.sprite, Is.Null);
            Assert.That(gauge.type, Is.EqualTo(UnityEngine.UI.Image.Type.Filled));
            Assert.That(gauge.fillMethod, Is.EqualTo(UnityEngine.UI.Image.FillMethod.Vertical));
            Assert.That(gauge.fillOrigin, Is.EqualTo((int)UnityEngine.UI.Image.OriginVertical.Bottom));
            Assert.That(Directory.GetFiles("Assets/Multitask/Sprites/PreservedStates", "*.svg"), Has.Length.EqualTo(34));
            Assert.That(Directory.GetFiles("Assets/Multitask/Sprites/PreservedStates", "*.png"), Is.Empty);
        }

        [Test]
        public void CombinationGenerator_RejectsFamilyAndInputBandConflicts()
        {
            MinigameDefinition[] variants = LoadVariants();
            var generator = new CombinationGenerator();
            for (int seed = 0; seed < 1000; seed++)
            {
                MinigameDefinition[] first = generator.Generate(variants, seed);
                MinigameDefinition[] second = generator.Generate(variants, seed);
                Assert.That(CombinationGenerator.IsValid(first), Is.True, $"Invalid seed {seed}");
                Assert.That(second.Select(value => value.LegacyId), Is.EqualTo(first.Select(value => value.LegacyId)));
            }
        }

        [Test]
        public void CombinationGenerator_CoversAllTwentySixCandidatesAcrossSeeds()
        {
            MinigameDefinition[] variants = LoadVariants();
            var generator = new CombinationGenerator();
            var observed = new HashSet<int>();
            for (int seed = 0; seed < 5000; seed++)
            {
                foreach (MinigameDefinition definition in generator.Generate(variants, seed)) observed.Add(definition.LegacyId);
            }
            Assert.That(observed.OrderBy(value => value), Is.EqualTo(variants.Select(value => value.LegacyId).OrderBy(value => value)));
        }

        [Test]
        public void CurrentGameAssets_HaveSingleMainSceneAndTwentySixVariants()
        {
            Assert.That(AssetDatabase.FindAssets("t:DifficultyDefinition", new[] { DifficultyFolder }), Has.Length.EqualTo(6));
            Assert.That(AssetDatabase.FindAssets("t:MinigameDefinition", new[] { MinigameFolder }), Has.Length.EqualTo(11));
            Assert.That(LoadVariants(), Has.Length.EqualTo(26));
            Assert.That(AssetDatabase.FindAssets("t:Sprite", new[] { SpriteFolder }), Has.Length.EqualTo(58));
            Assert.That(AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }), Has.Length.EqualTo(23));
            Assert.That(AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Multitask/Scenes" }), Has.Length.EqualTo(1));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path), Is.EqualTo(new[] { MainScenePath }));
            Phase2SpriteLibrary spriteLibrary = AssetDatabase.LoadAssetAtPath<Phase2SpriteLibrary>(SpriteLibraryPath);
            Assert.That(spriteLibrary.AssignedSpriteCount, Is.EqualTo(12));
            Assert.That(spriteLibrary.AssignedStateSpriteCount, Is.EqualTo(39));
            Assert.That(spriteLibrary.CatchItems, Has.Length.EqualTo(7));
            Assert.That(spriteLibrary.ArcheryBows, Has.Length.EqualTo(4));
            Assert.That(spriteLibrary.EnterPlayers, Has.Length.EqualTo(5));
            Assert.That(spriteLibrary.EnterTargets, Has.Length.EqualTo(5));
            Assert.That(spriteLibrary.LaneBoards, Has.Length.EqualTo(5));
            Assert.That(spriteLibrary.LaneHitBoards, Has.Length.EqualTo(5));

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            try
            {
                M3GameController controller = scene.GetRootGameObjects().Single(value => value.name == "MultitaskCore").GetComponent<M3GameController>();
                Assert.That(controller.AvailableDefinitions.Count, Is.EqualTo(26));
                Assert.That(controller.Difficulties.Count, Is.EqualTo(6));
                Assert.That(controller.RandomizedSession, Is.True);
                Assert.That(controller.GetComponent<GameSettingsService>(), Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy()
        {
            string[] svgPaths = Directory.GetFiles(SpriteFolder, "*.svg", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.That(svgPaths, Has.Length.EqualTo(58));

            foreach (string svgPath in svgPaths)
            {
                AssetImporter importer = AssetImporter.GetAtPath(svgPath);
                Assert.That(importer, Is.Not.Null, svgPath);
                var serialized = new SerializedObject(importer);
                SerializedProperty svgType = serialized.FindProperty("m_SvgType");
                Assert.That(svgType, Is.Not.Null, svgPath);
                Assert.That(svgType.intValue, Is.EqualTo(1), svgPath);

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(svgPath) ??
                    AssetDatabase.LoadAllAssetsAtPath(svgPath).OfType<Sprite>().FirstOrDefault();
                Assert.That(sprite, Is.Not.Null, svgPath);
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId), Is.True, svgPath);
                Assert.That(guid, Is.Not.Empty, svgPath);
                Assert.That(localId, Is.Not.Zero, svgPath);
            }
        }

        [Test]
        public void RuntimeFont_IsBundledStaticTmpAssetWithKoreanAndSpaceGlyphs()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RuntimeFontPath);
            Assert.That(font, Is.Not.Null);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(font.atlasTextures, Is.Not.Empty);
            Assert.That(font.material, Is.Not.Null);
            Assert.That(font.material.shader, Is.Not.Null);
            Assert.That(font.material.shader.name, Is.EqualTo("TextMeshPro/Distance Field"));
            Assert.That(font.material.shader.isSupported, Is.True);
            Assert.That(font.HasCharacter(' '), Is.True, "The repaired U+0020 space glyph must remain in the font asset.");

            const string requiredText = "게임 시작 도감 설정 난이도 선택 준비 성공 받기 쏘기 균형 점프 양궁 날기 들어가기 피하기 오른쪽 시프트";
            foreach (char character in requiredText.Where(character => !char.IsWhiteSpace(character)).Distinct())
            {
                Assert.That(font.HasCharacter(character), Is.True, $"Missing U+{(int)character:X4} '{character}'");
            }
        }

        private MinigameDefinition[] LoadVariants() => AssetDatabase.FindAssets("t:MinigameDefinition", new[] { VariantFolder })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<MinigameDefinition>)
            .Where(value => value != null).OrderBy(value => value.LegacyId).ToArray();

        private DifficultyDefinition CreateDifficulty(float health, float seconds)
        {
            DifficultyDefinition difficulty = Track(ScriptableObject.CreateInstance<DifficultyDefinition>());
            difficulty.Configure(3, "Test", health, seconds);
            return difficulty;
        }

        private List<MinigameDefinition> CreateDefinitions()
        {
            MinigameControlScheme[] schemes = { MinigameControlScheme.ArrowHorizontal, MinigameControlScheme.WasdHorizontal, MinigameControlScheme.RightShiftAction, MinigameControlScheme.WasdVertical };
            int[] ids = { 1, 9, 33, 25 };
            return Enumerable.Range(0, RunSession.RequiredSlotCount).Select(index =>
            {
                MinigameDefinition definition = Track(ScriptableObject.CreateInstance<MinigameDefinition>());
                definition.ConfigureLegacyVariant($"test-{index}", $"Test {index}", $"family-{index}", MinigameModuleKind.Dodge, schemes[index], ids[index], string.Empty);
                return definition;
            }).ToList();
        }

        private T Track<T>(T item) where T : UnityEngine.Object { cleanup.Add(item); return item; }
        private RectTransform CreateRect(string name, Vector2 size)
        {
            GameObject item = Track(new GameObject(name, typeof(RectTransform)));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            return rect;
        }
        private static void AssertVector2(Vector2 actual, Vector2 expected) => Assert.That(Vector2.Distance(actual, expected), Is.LessThan(0.0001f));

        private static float SimulateDodgeMovement(int framesPerSecond)
        {
            var model = new DodgeMovementModel();
            float position = 0f;
            float deltaTime = 1f / framesPerSecond;
            for (int frame = 0; frame < framesPerSecond; frame++) position = model.Step(position, 1f, deltaTime, -1000f, 1000f);
            return position;
        }
    }
}
