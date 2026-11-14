using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Multitask.Audio;
using Multitask.Compatibility;
using Multitask.Core;
using Multitask.Data;
using Multitask.Events;
using Multitask.Feedback;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Pooling;
using Multitask.Progress;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Multitask.Tests.EditMode
{
    public sealed class CoreEditModeTests
    {
        private const string BootScenePath = GameController.BootScenePath;
        private const string DifficultyFolder = "Assets/07.Datas/Difficulties";
        private const string MinigameFolder = "Assets/07.Datas/Minigames";
        private const string VariantFolder = "Assets/07.Datas/Variants";
        private const string SpriteFolder = "Assets/04.Sprites";
        private const string AudioFolder = "Assets/06.Sounds";
        private const string SpriteLibraryPath = "Assets/07.Datas/Visuals/SpriteLibrary.asset";
        private const string RuntimeFontPath = "Assets/Resources/Fonts/BMJUA_ttf SDF 2.asset";

        private readonly List<UnityEngine.Object> cleanup = new();

        // ActionKeyMap은 정적이라 실행 기계의 저장된 리맵이나 앞선 테스트의 배정이 그대로 남는다.
        // 이 클래스의 단언은 기본 배정을 전제하므로 매번 되돌린다.
        [SetUp]
        public void ResetActionKeys()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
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
        public void TimerWarningCue_PlaysOnceWhenThreeSecondsRemain()
        {
            Assert.That(TimerWarningCue.ShouldPlay(3.01f), Is.False);
            Assert.That(TimerWarningCue.ShouldPlay(3f), Is.True);
            Assert.That(TimerWarningCue.ShouldPlay(0f), Is.True);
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
            float frameDelta = jump.AirtimeSeconds / 28f;
            jump.Step(0f, true);
            for (int frame = 0; frame < 28; frame++)
            {
                maximumHeight = Mathf.Max(maximumHeight, jump.Step(frameDelta, false));
            }

            Assert.That(maximumHeight, Is.EqualTo(156f).Within(0.001f));
            Assert.That(jump.AirtimeSeconds, Is.EqualTo(1.2f).Within(0.001f));
            Assert.That(jump.Height, Is.Zero);
        }

        /// <summary>One arcade family on a code-built world stage (no sprites: every picture is a plain box).</summary>
        private T CreateArcadeStage<T>(MinigameModuleKind kind, out WorldStageHost host, Vector2? size = null) where T : MinigameStageLayout
        {
            RectTransform area = CreateRect($"{kind}Area", size ?? new Vector2(400f, 300f));
            host = WorldStageHost.Create(area, Color.black);
            var factory = new MinigameModuleFactory(null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            MinigameStageLayout stage = factory.BuildDefaultStage(kind, host.Root);
            Track(host.gameObject);
            return (T)stage;
        }

        /// <summary>The shoot family on its own code-built world stage (no pictures: every picture is a plain box).</summary>
        private ShootStageView CreateShootStage(out WorldStageHost host, Vector2? size = null)
        {
            RectTransform area = CreateRect("ShootArea", size ?? new Vector2(400f, 300f));
            host = WorldStageHost.Create(area, Color.black);
            var factory = new MinigameModuleFactory(null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            ShootStageView stage = factory.BuildDefaultShootStage(host.Root);
            Track(host.gameObject);
            return stage;
        }

        private static MinigameContext ArcadeContext(Action<float> onDamage = null) =>
            new(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { }));

        private JumpMinigameModule CreateJumpModule(out WorldStageHost host, out JumpStageLayout stage)
        {
            stage = CreateArcadeStage<JumpStageLayout>(MinigameModuleKind.Jump, out host);
            JumpMinigameModule module = Track(new GameObject("JumpModule")).AddComponent<JumpMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(ArcadeContext());
            return module;
        }

        private LaneDodgeMinigameModule CreateLaneModule(bool vertical, out LaneDodgeStageLayout stage, bool stopOnDamage = false)
        {
            stage = CreateArcadeStage<LaneDodgeStageLayout>(MinigameModuleKind.LaneDodge, out WorldStageHost host);
            LaneDodgeMinigameModule module = Track(new GameObject(vertical ? "LaneVerticalModule" : "LaneHorizontalModule")).AddComponent<LaneDodgeMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.D, vertical, null);
            module.Initialize(ArcadeContext(stopOnDamage ? _ => module.StopGame() : null));
            return module;
        }

        /// <summary>The active spawned sprite (a clone of the template) that is furthest along one axis.</summary>
        private static StageSprite FindActiveClone(Component stage, string templateName, Func<StageSprite, float> axis, bool findMax)
        {
            StageSprite best = null;
            float bestValue = findMax ? float.MinValue : float.MaxValue;
            foreach (StageSprite sprite in stage.GetComponentsInChildren<StageSprite>(false))
            {
                if (sprite.name != templateName) continue;
                float value = axis(sprite);
                if (findMax ? value > bestValue : value < bestValue)
                {
                    bestValue = value;
                    best = sprite;
                }
            }

            if (best == null)
            {
                Assert.Fail($"Expected an active {templateName}.");
            }

            return best;
        }

        private static StageSprite FindLaneHazardByAxis(MinigameStageLayout stage, bool vertical, bool findMax)
        {
            return FindActiveClone(stage, "LaneHazardTemplate", sprite => vertical ? sprite.Position.x : sprite.Position.y, findMax);
        }

        [Test]
        public void Jump_ObstaclesUse144SpeedAndPlayerFacesLeftOnRight()
        {
            JumpMinigameModule module = CreateJumpModule(out _, out JumpStageLayout stage);
            module.StartGame();
            Assert.That(stage.Player.transform.localScale.x, Is.LessThan(0f));
            Assert.That(Mathf.Abs(stage.Player.Position.x), Is.LessThan(1f));
            Assert.That(JumpMinigameModule.DefaultObstacleSpeed, Is.EqualTo(144f).Within(0.001f));
        }

        [Test]
        public void Lane_VerticalModeCentersPlayerAndSpawnsOppositeHorizontalArrows()
        {
            LaneDodgeMinigameModule module = CreateLaneModule(vertical: true, out LaneDodgeStageLayout stage);
            module.StartGame();
            StageSprite player = stage.Player;
            Assert.That(Mathf.Abs(player.Position.x), Is.LessThan(1f), "WS mode player should stay centered horizontally.");
            Assert.That(player.SizePx.y, Is.GreaterThan(player.SizePx.x), "WS mode player should be vertically elongated.");

            module.SpawnHazardForTest(2, fromNegativeEdge: true);
            StageSprite leftArrow = FindLaneHazardByAxis(stage, vertical: true, findMax: false);
            float leftStartX = leftArrow.Position.x;
            float leftStartAngle = leftArrow.RotationZ;
            module.TickGame(0.35f, 0);
            Assert.That(leftArrow.Position.x, Is.GreaterThan(leftStartX + 8f), "Left-side arrow should travel right.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(leftStartAngle, 0f)), Is.LessThan(0.5f), "Left-side arrow should face right.");

            module.SpawnHazardForTest(2, fromNegativeEdge: false);
            StageSprite rightArrow = FindLaneHazardByAxis(stage, vertical: true, findMax: true);
            float rightStartX = rightArrow.Position.x;
            float rightStartAngle = rightArrow.RotationZ;
            module.TickGame(0.35f, 0);
            Assert.That(rightArrow.Position.x, Is.LessThan(rightStartX - 8f), "Right-side arrow should travel left.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rightStartAngle, 180f)), Is.LessThan(0.5f), "Right-side arrow should face left.");
        }

        [Test]
        public void Lane_HorizontalModeCentersPlayerAndSpawnsOppositeVerticalArrows()
        {
            LaneDodgeMinigameModule module = CreateLaneModule(vertical: false, out LaneDodgeStageLayout stage);
            module.StartGame();
            StageSprite player = stage.Player;
            Assert.That(Mathf.Abs(player.Position.y), Is.LessThan(1f), "AD mode player should stay centered vertically.");
            Assert.That(player.SizePx.x, Is.GreaterThan(player.SizePx.y), "AD mode player should be horizontally elongated.");

            module.SpawnHazardForTest(2, fromNegativeEdge: true);
            StageSprite topArrow = FindLaneHazardByAxis(stage, vertical: false, findMax: true);
            float topStartY = topArrow.Position.y;
            float topStartAngle = topArrow.RotationZ;
            module.TickGame(0.35f, 0);
            Assert.That(topArrow.Position.y, Is.LessThan(topStartY - 8f), "Top arrow should travel down.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(topStartAngle, 270f)), Is.LessThan(0.5f), "Top arrow should face down.");

            module.SpawnHazardForTest(2, fromNegativeEdge: false);
            StageSprite bottomArrow = FindLaneHazardByAxis(stage, vertical: false, findMax: false);
            float bottomStartY = bottomArrow.Position.y;
            float bottomStartAngle = bottomArrow.RotationZ;
            module.TickGame(0.35f, 0);
            Assert.That(bottomArrow.Position.y, Is.GreaterThan(bottomStartY + 8f), "Bottom arrow should travel up.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(bottomStartAngle, 90f)), Is.LessThan(0.5f), "Bottom arrow should face up.");
        }

        [Test]
        public void Lane_FatalHitDuringTickDoesNotThrowWhenStopClearsHazards()
        {
            LaneDodgeMinigameModule module = CreateLaneModule(vertical: false, out LaneDodgeStageLayout stage, stopOnDamage: true);
            module.StartGame();
            module.SpawnHazardForTest(module.CurrentLane, fromNegativeEdge: true);
            StageSprite hazard = FindLaneHazardByAxis(stage, vertical: false, findMax: true);
            Assert.That(hazard, Is.Not.Null);
            hazard.Position = stage.Player.Position;
            module.SpawnHazardForTest(module.CurrentLane, fromNegativeEdge: false);
            Assert.DoesNotThrow(() => module.TickGame(0.02f, 0));
            Assert.That(module.IsRunning, Is.False);
            Assert.That(module.ActiveHazardCount, Is.EqualTo(0));
        }

        [Test]
        public void Lane_CastlePrefabCarriesThePicturesAndAnArrowSticksInTheFarWall()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<LaneDodgeStageLayout>("Assets/03.Prefabs/Minigames/Stage/LaneDodgeStage.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.WarningSprite, Is.Not.Null);
            Assert.That(prefab.FloorSprite, Is.Not.Null);
            Assert.That(prefab.WallSprite, Is.Not.Null);
            Assert.That(prefab.DustSprite, Is.Not.Null);
            Assert.That(prefab.SparkSprite, Is.Not.Null);
            Assert.That(prefab.GustSprite, Is.Not.Null);

            RectTransform area = CreateRect("LaneCastleArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.black);
            Track(host.gameObject);
            LaneDodgeStageLayout stage = UnityEngine.Object.Instantiate(prefab, host.Root, false);
            LaneDodgeMinigameModule module = Track(new GameObject("LaneCastleModule")).AddComponent<LaneDodgeMinigameModule>();
            module.ConfigureStage(host, stage, Key.A, Key.D, false, null);
            module.Initialize(ArcadeContext());
            module.StartGame();

            int Count(string spriteName) => stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == spriteName);
            Assert.That(Count("LaneFloor"), Is.EqualTo(1));
            Assert.That(Count("LaneWall"), Is.EqualTo(2), "A wall at each end of the lanes.");
            module.TickGame(0.3f, 1);
            Assert.That(module.CurrentLane, Is.EqualTo(3), "The pictures never change the rules.");
            Assert.That(Count("LaneFx"), Is.EqualTo(1), "A step kicks up one puff of dust.");

            module.SpawnHazardForTest(0, fromNegativeEdge: true);
            for (int step = 0; step < 60; step++)
            {
                module.TickGame(0.1f, 0);
            }

            Assert.That(stage.GetComponentsInChildren<StageSprite>(false).Any(sprite =>
                    sprite.name == "LaneFx" && sprite.Renderer.sprite == stage.SpawnTemplate.Art),
                Is.True, "An arrow that reached the far wall is left sticking in it.");
        }

        private JumpMinigameModule CreateJumpMeadow(Action<float> onHeal, out JumpStageLayout stage,
            Action<JumpStageLayout> tweak = null, Action<float> onDamage = null)
        {
            RectTransform area = CreateRect("JumpMeadowArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.black);
            Track(host.gameObject);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<JumpStageLayout>("Assets/03.Prefabs/Minigames/Stage/JumpStage.prefab");
            stage = UnityEngine.Object.Instantiate(prefab, host.Root, false);
            stage.transform.localPosition = Vector3.zero;
            tweak?.Invoke(stage);
            JumpMinigameModule module = Track(new GameObject("JumpMeadowModule")).AddComponent<JumpMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { }), onHeal));
            module.StartGame();
            return module;
        }

        [Test]
        public void Jump_ACoinAboveTheGroundGivesOneHealthOnlyToAJumpThatCatchesIt()
        {
            float healed = 0f;
            // No natural coins: only the ones this test places.
            JumpMinigameModule module = CreateJumpMeadow(amount => healed += amount, out _, layout => layout.JumpCoinChance = 0f);
            module.SpawnCoinForTest(110f);
            for (int index = 0; index < 50; index++) module.TickGame(0.02f, false);
            Assert.That(healed, Is.Zero, "Running underneath a coin does not catch it.");
            for (int index = 0; index < 100; index++) module.TickGame(0.02f, false);
            Assert.That(module.ActiveCoinCount, Is.Zero, "The missed coin slides off the stage.");

            healed = 0f;
            module.SpawnCoinForTest(110f);
            module.TickGame(0.02f, true);
            for (int index = 0; index < 12; index++) module.TickGame(0.02f, false);
            Assert.That(healed, Is.EqualTo(1f), "A jump that reaches the coin heals exactly one point.");
        }

        [Test]
        public void Jump_TheBiggestSpikeCanStillBeClearedWithAComfortableTimingWindow()
        {
            // Largest spike, one spike only: count how many jump moments (every 0.02 s) get over it without a scratch.
            int clearingStarts = 0;
            for (int start = 0; start < 160; start++)
            {
                float damage = 0f;
                JumpMinigameModule module = CreateJumpMeadow(_ => { }, out JumpStageLayout stage, layout =>
                {
                    layout.JumpSpikeSizeRange = new Vector2(layout.JumpSpikeSizeRange.y, layout.JumpSpikeSizeRange.y);
                    layout.JumpSpikeIntervalSeconds = new Vector2(1000f, 1000f);
                    layout.JumpCoinChance = 0f;
                }, amount => damage += amount);
                for (int tick = 0; tick < 400; tick++)
                {
                    module.TickGame(0.02f, tick == start);
                }

                if (damage <= 0f) clearingStarts++;
                UnityEngine.Object.DestroyImmediate(stage.transform.root.gameObject);
            }

            Assert.That(clearingStarts, Is.GreaterThanOrEqualTo(6), "The jump has to leave at least ~0.12 s of timing room over the biggest spike.");
        }

        [Test]
        public void Jump_BalanceDefaultsMatchTheRequestedTuning()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<JumpStageLayout>("Assets/03.Prefabs/Minigames/Stage/JumpStage.prefab");
            Assert.That(prefab.JumpSpikeScale, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(prefab.JumpPower, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(prefab.JumpElementScale, Is.GreaterThan(1f));
            Assert.That(prefab.JumpSpikeIntervalSeconds.y, Is.EqualTo(6f / 1.5f).Within(0.01f), "Spikes come 1.5x as often as the old 4 to 6 seconds.");
            var weak = new JumpMotionModel(0.75f);
            Assert.That(weak.AirtimeSeconds, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(weak.PeakHeight, Is.EqualTo(156f * 0.75f * 0.75f).Within(0.01f));
        }

        [Test]
        public void Jump_CoinsNeverComeTogetherWithASpike()
        {
            UnityEngine.Random.InitState(1234);
            JumpMinigameModule module = CreateJumpMeadow(_ => { }, out _);
            var spikes = new List<StageObjectSnapshot>();
            var coins = new List<StageObjectSnapshot>();
            int coinsSeen = 0;
            float closest = float.MaxValue;
            for (int tick = 0; tick < 6000; tick++)
            {
                module.TickGame(0.02f, false);
                module.CopyObstacles(spikes);
                module.CopyCoins(coins);
                coinsSeen = Mathf.Max(coinsSeen, coins.Count);
                foreach (StageObjectSnapshot coin in coins)
                {
                    foreach (StageObjectSnapshot spike in spikes)
                    {
                        closest = Mathf.Min(closest, Mathf.Abs(coin.Position.x - spike.Position.x));
                    }
                }
            }

            Assert.That(coinsSeen, Is.GreaterThan(0), "Coins do show up over two minutes.");
            Assert.That(closest, Is.GreaterThan(150f), "A coin keeps well away from every spike, so it asks for its own jump.");
        }

        [Test]
        public void RunSession_HealGivesHealthBackButNeverAboveTheStartingHealth()
        {
            var session = new RunSession(new GameEventBus());
            session.Configure(CreateDifficulty(10f, 2f), CreateDefinitions());
            session.BeginStageIntroduction();
            session.StartNextStage();
            session.ApplyHeal(1f, 0);
            Assert.That(session.Health, Is.EqualTo(10f), "Full health stays full.");
            session.ApplyDamage(4f);
            session.ApplyHeal(1f, 0);
            Assert.That(session.Health, Is.EqualTo(7f));
            session.ApplyHeal(100f, 0);
            Assert.That(session.Health, Is.EqualTo(10f));
        }

        [Test]
        public void Jump_MotionFollowsRealGravityAsAParabola()
        {
            var jump = new JumpMotionModel();
            Assert.That(JumpMotionModel.GravityMetersPerSecondSquared, Is.EqualTo(9.81f).Within(0.0001f));
            jump.Step(0f, true);
            float rise = jump.Step(0.3f, false);
            float apex = jump.Step(0.3f, false);
            float fall = jump.Step(0.3f, false);
            Assert.That(apex, Is.EqualTo(jump.PeakHeight).Within(0.01f), "The apex sits at half the hang time.");
            Assert.That(rise, Is.EqualTo(fall).Within(0.01f), "Rise and fall are mirror images under constant gravity.");
            Assert.That(rise, Is.EqualTo(apex * 0.75f).Within(0.01f), "Height follows h = v*t - g*t*t/2.");
            Assert.That(jump.IsGrounded, Is.False);
            jump.Step(0.4f, false);
            Assert.That(jump.IsGrounded, Is.True);
            Assert.That(jump.Height, Is.Zero);
        }

        [Test]
        public void Jump_HurdlesSpawnLeftAndSlideRightStayingUpright()
        {
            JumpMinigameModule module = CreateJumpModule(out _, out JumpStageLayout stage);
            module.StartGame();
            Assert.That(Mathf.Abs(stage.Player.Position.x), Is.LessThan(1f), "Player should stand at the horizontal center.");
            Assert.That(stage.Player.transform.localScale.x, Is.LessThan(0f), "Centered player should still face left toward incoming rocks.");
            Assert.That(module.ActiveObstacleCount, Is.EqualTo(1));

            StageSprite rock = FindActiveClone(stage, "JumpObstacleTemplate", sprite => sprite.Position.x, findMax: true);
            float startX = rock.Position.x;
            Assert.That(startX, Is.LessThan(stage.Player.Position.x - 20f), "Rocks should spawn left of the player.");
            module.TickGame(0.5f, false);
            Assert.That(rock.Position.x, Is.GreaterThan(startX), "Rocks should roll toward the right.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rock.RotationZ, 0f)), Is.LessThan(0.5f), "Hurdles stay upright as they slide in.");
        }

        [Test]
        public void Enter_SuccessfulEntryKeepsFiveSecondCadenceAndMissDeals14To16()
        {
            EnterTargetStageLayout stage = CreateArcadeStage<EnterTargetStageLayout>(MinigameModuleKind.EnterTarget, out WorldStageHost host);
            int damage = 0;
            EnterTargetMinigameModule module = Track(new GameObject("EnterModule")).AddComponent<EnterTargetMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.D,
                UnityEngine.InputSystem.Key.S, UnityEngine.InputSystem.Key.W, null);
            module.Initialize(ArcadeContext(amount => damage += Mathf.RoundToInt(amount)));
            module.StartGame();

            Assert.That(module.IsTargetActive, Is.True);
            Assert.That(module.CycleTimeRemaining, Is.EqualTo(5f).Within(0.001f));

            // Enter early at t≈1.5s — target hides, but next spawn waits remaining ~3.5s.
            stage.Player.Position = stage.Target.Position;
            module.TickGame(1.5f, Vector2.zero);
            Assert.That(module.EnteredCount, Is.EqualTo(1));
            Assert.That(module.IsTargetActive, Is.False);
            Assert.That(module.CycleTimeRemaining, Is.EqualTo(3.5f).Within(0.05f));
            Assert.That(damage, Is.Zero);

            module.TickGame(3.51f, Vector2.zero);
            Assert.That(module.IsTargetActive, Is.True, "Next zone should appear after the unused remainder of the 5s cycle.");
            Assert.That(module.CycleTimeRemaining, Is.EqualTo(5f).Within(0.05f));

            // Miss the full window.
            stage.Player.Position = new Vector2(-1000f, -1000f);
            module.TickGame(5.05f, Vector2.zero);
            Assert.That(damage, Is.InRange(14, 16));
            Assert.That(module.IsTargetActive, Is.True);
        }

        [Test]
        public void Enter_SpotlightPrefabCarriesTheStagePicturesAndAnEntryThrowsConfetti()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<EnterTargetStageLayout>("Assets/03.Prefabs/Minigames/Stage/EnterTargetStage.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.FloorSprite, Is.Not.Null);
            Assert.That(prefab.CurtainSprite, Is.Not.Null);
            Assert.That(prefab.FootlightSprite, Is.Not.Null);
            Assert.That(prefab.ConfettiSprite, Is.Not.Null);
            Assert.That(prefab.SparkleSprite, Is.Not.Null);
            Assert.That(prefab.TargetSprites, Has.Length.EqualTo(5), "One spotlight picture per second of the cycle.");

            RectTransform area = CreateRect("EnterStageArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.black);
            Track(host.gameObject);
            EnterTargetStageLayout stage = UnityEngine.Object.Instantiate(prefab, host.Root, false);
            EnterTargetMinigameModule module = Track(new GameObject("EnterStageModule")).AddComponent<EnterTargetMinigameModule>();
            module.ConfigureStage(host, stage, Key.A, Key.D, Key.S, Key.W, null);
            module.Initialize(ArcadeContext());
            module.StartGame();

            int Count(string spriteName) => stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == spriteName);
            Assert.That(Count("EnterFloor"), Is.EqualTo(1));
            Assert.That(Count("EnterCurtain"), Is.EqualTo(2), "A curtain at each side.");
            Assert.That(Count("EnterFootlights"), Is.EqualTo(1));
            Assert.That(Count("EnterFx"), Is.EqualTo(1), "The light switching on twinkles once.");

            stage.Player.Position = stage.Target.Position;
            module.TickGame(0.1f, Vector2.zero);
            Assert.That(module.EnteredCount, Is.EqualTo(1), "The pictures never change the rules.");
            Assert.That(Count("EnterFx"), Is.EqualTo(1 + 1 + 16), "The first twinkle, a new one and sixteen pieces of confetti.");
        }

        [Test]
        public void Shoot_VerticalMeteorsFaceTravelWithPlus90WhileMovingRight()
        {
            ShootStageView stage = CreateShootStage(out WorldStageHost host);
            ShootMinigameModule module = Track(new GameObject("ShootMeteorModule")).AddComponent<ShootMinigameModule>();
            module.ConfigureStage(host, stage, Key.S, Key.W, true, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            // The first meteor appears after 2s and has fallen for the whole step; 2s of travel (180px) from the
            // left edge (-212px) is still left of the centre.
            module.TickGame(2f, 0f);
            StageSprite meteor = FindActiveClone(stage, "TargetTemplate", sprite => sprite.Position.x, findMax: false);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(meteor.RotationZ, 90f)), Is.LessThan(0.5f),
                "WS meteors should face left→right travel with +90° Z.");
            Assert.That(meteor.Position.x, Is.LessThan(0f), "WS meteors should spawn from the left edge.");
        }

        private ShootMinigameModule CreateShootModule(bool vertical, out ShootStageView stage, Action<float> onDamage = null)
        {
            stage = CreateShootStage(out WorldStageHost host);
            ShootMinigameModule module = Track(new GameObject("ShootModule")).AddComponent<ShootMinigameModule>();
            module.ConfigureStage(host, stage, vertical ? Key.S : Key.LeftArrow, vertical ? Key.W : Key.RightArrow, vertical, null);
            module.Initialize(ArcadeContext(onDamage));
            module.StartGame();
            return module;
        }

        [Test]
        public void Shoot_BreakingAMeteorCountsAComboFreezesBrieflyAndShakesTheScreen()
        {
            ShootMinigameModule module = CreateShootModule(false, out ShootStageView stage);
            module.TickGame(2f, 0f);
            StageSprite meteor = FindActiveClone(stage, "TargetTemplate", sprite => sprite.Position.y, findMax: false);
            meteor.Position = new Vector2(module.PlayerPosition.x, module.PlayerPosition.y + 200f);
            for (int step = 0; step < 80 && module.DestroyedTargets == 0; step++)
            {
                module.TickGame(0.02f, 0f);
            }

            Assert.That(module.DestroyedTargets, Is.EqualTo(1), "The turret's own shot should break a meteor straight above it.");
            Assert.That(module.Combo, Is.EqualTo(1));
            Assert.That(module.IsHitStopActive, Is.True);
            Assert.That(module.CameraShakeStrengthPx, Is.GreaterThan(0f));

            // While frozen, the turret does not slide even with a key held.
            Vector2 before = module.PlayerPosition;
            module.TickGame(0.01f, 1f);
            Assert.That(module.PlayerPosition, Is.EqualTo(before));
            for (int step = 0; step < 6; step++)
            {
                module.TickGame(0.02f, 0f);
            }

            Assert.That(module.IsHitStopActive, Is.False, "The freeze is only a few frames long.");
        }

        [Test]
        public void Shoot_AMeteorReachingTheDefenceLineHurtsTheBaseAtItsGroundEdge()
        {
            foreach (bool vertical in new[] { false, true })
            {
                int damage = 0;
                ShootMinigameModule module = CreateShootModule(vertical, out ShootStageView stage, amount => damage += Mathf.RoundToInt(amount));
                module.TickGame(2f, 0f);
                StageSprite meteor = FindActiveClone(stage, "TargetTemplate", sprite => sprite.Position.y, findMax: false);
                Rect bounds = module.BoundsPx;
                // One pixel above the line (the top of the ground band), away from the turret.
                meteor.Position = vertical
                    ? new Vector2(bounds.xMax - stage.GroundThicknessPx - 1f, 110f)
                    : new Vector2(110f, bounds.yMin + stage.GroundThicknessPx + 1f);
                Assert.That(damage, Is.Zero);
                module.TickGame(0.05f, 0f);
                Assert.That(damage, Is.InRange(9, 11), vertical ? "Up/down variant: the right edge is the line." : "Left/right variant: the bottom edge is the line.");
                Assert.That(module.ActiveTargetCount, Is.Zero);
                Assert.That(module.CameraShakeStrengthPx, Is.GreaterThan(0f));
                module.StopGame();
            }
        }

        [Test]
        public void Shoot_ATelegraphedMeteorShowsAFaintLaneUntilItStartsToFall()
        {
            ShootStageView stage = CreateShootStage(out WorldStageHost host);
            stage.WarningSprite = Track(Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f)));
            ShootMinigameModule module = Track(new GameObject("ShootLaneModule")).AddComponent<ShootMinigameModule>();
            module.ConfigureStage(host, stage, Key.LeftArrow, Key.RightArrow, false, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            module.TickGame(1.99f, 0f);
            module.TickGame(0.02f, 0f);
            Assert.That(module.ActiveTargetCount, Is.EqualTo(1));
            Assert.That(stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == "GuideTemplate"), Is.EqualTo(1),
                "The warning lane is on while the meteor blinks at the edge.");

            module.TickGame(0.8f, 0f);
            Assert.That(stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == "GuideTemplate"), Is.Zero,
                "The lane goes away once the meteor falls.");
        }

        [Test]
        public void Shoot_MeteorsPickOneOfTheStagesPictures()
        {
            ShootStageView stage = CreateShootStage(out WorldStageHost host);
            Sprite first = Track(Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f)));
            Sprite second = Track(Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f)));
            stage.MeteorSprites = new[] { first, second };
            ShootMinigameModule module = Track(new GameObject("ShootVariantModule")).AddComponent<ShootMinigameModule>();
            module.ConfigureStage(host, stage, Key.LeftArrow, Key.RightArrow, false, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            module.TickGame(2f, 0f);
            StageSprite meteor = FindActiveClone(stage, "TargetTemplate", sprite => sprite.Position.y, findMax: false);
            Assert.That(new[] { first, second }, Does.Contain(meteor.Renderer.sprite));
        }

        [Test]
        public void StageCameraShake_FadesOutAndANewWeakerKickDoesNotCutAStrongOne()
        {
            var shake = new StageCameraShake();
            var cameraObject = Track(new GameObject("ShakeCamera", typeof(Camera)));
            Camera camera = cameraObject.GetComponent<Camera>();
            shake.Kick(0.1f, 5f);
            shake.Kick(0.1f, 1f);
            Assert.That(shake.CurrentStrengthPx, Is.EqualTo(5f).Within(0.001f));

            shake.Apply(camera, 0.05f);
            Vector3 offset = camera.transform.localPosition - new Vector3(0f, 0f, -10f);
            Assert.That(Mathf.Abs(offset.x), Is.LessThanOrEqualTo(0.05f));
            Assert.That(Mathf.Abs(offset.y), Is.LessThanOrEqualTo(0.05f));

            shake.Apply(camera, 1f);
            shake.Apply(camera, 0.01f);
            Assert.That(shake.IsShaking, Is.False);
            Assert.That(camera.transform.localPosition, Is.EqualTo(new Vector3(0f, 0f, -10f)));
        }

        [Test]
        public void Dodge_VerticalHazardsFaceTravelDirectionWithPlus90()
        {
            DodgeStageLayout stage = CreateArcadeStage<DodgeStageLayout>(MinigameModuleKind.Dodge, out WorldStageHost host);
            DodgeMinigameModule module = Track(new GameObject("DodgeOrientModule")).AddComponent<DodgeMinigameModule>();
            module.ConfigureStage(host, stage, true, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            module.SpawnHazardForTest(new Vector2(-180f, 0f), new Vector2(90f, 0f), heavy: false);
            Assert.That(module.ActiveHazardCount, Is.EqualTo(1));
            StageSprite hazard = FindActiveClone(stage, "HazardTemplate", sprite => sprite.Position.x, findMax: true);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(hazard.RotationZ, 90f)), Is.LessThan(0.5f),
                "WS/↑↓ bullets must face travel with +90° Z (180° from the prior -90°).");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(stage.Player.RotationZ, 90f)), Is.LessThan(0.5f));
        }

        [Test]
        public void ClickGauge_FireShrinksAndTheSlotDarkensAsTheGaugeDrainsAndAPressPumpsTheBellows()
        {
            ClickGaugeStageLayout stage = CreateArcadeStage<ClickGaugeStageLayout>(MinigameModuleKind.ClickGauge, out WorldStageHost host);
            ClickGaugeMinigameModule module = Track(new GameObject("ClickModule")).AddComponent<ClickGaugeMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            module.TickGame(0.1f, false);
            float fullFlame = stage.FlameOuter.SizePx.y;
            float fullDarkness = module.DarknessAlpha;
            Assert.That(fullFlame, Is.GreaterThan(stage.FireMaxHeightPx * 0.6f), "A full gauge is a big fire.");
            Assert.That(stage.FlameInner.SizePx.y, Is.LessThan(stage.FlameMiddle.SizePx.y));
            Assert.That(stage.FlameMiddle.SizePx.y, Is.LessThan(fullFlame), "The three flame layers nest inside one another.");
            Assert.That(stage.Hearth.Position.y, Is.LessThan(stage.FlameOuter.Position.y), "The fire stands on the hearth.");
            Assert.That(stage.Bellows.Position.x, Is.LessThan(stage.Hearth.Position.x), "The bellows blow from the left.");
            Assert.That(module.IsInDanger, Is.False);

            module.TickGame(3.2f, false);
            Assert.That(module.Gauge, Is.LessThan(25f));
            Assert.That(stage.FlameOuter.SizePx.y, Is.LessThan(fullFlame * 0.6f), "The fire shrinks as the gauge drains.");
            Assert.That(module.DarknessAlpha, Is.GreaterThan(fullDarkness + 0.2f), "The slot darkens as the fire dies.");
            Assert.That(module.IsInDanger, Is.True, "Below a quarter the fire is about to go out.");

            int embers = module.ActiveEmberCount;
            module.TickGame(0.01f, true);
            Assert.That(module.ActiveEmberCount - embers, Is.EqualTo(stage.EmberBurstCount), "A press throws a burst of embers.");
            Assert.That(module.ActiveWindCount, Is.EqualTo(2), "A press blows two streaks of air from the bellows.");
            Assert.That(stage.Bellows.Scale.y, Is.LessThan(0.85f), "The bellows squeeze shut on a press.");
        }

        [Test]
        public void ClickGauge_TheFireGoesOutWithSmokeAndLightsAgainWithoutDelayingTheRules()
        {
            ClickGaugeStageLayout stage = CreateArcadeStage<ClickGaugeStageLayout>(MinigameModuleKind.ClickGauge, out WorldStageHost host);
            ClickGaugeMinigameModule module = Track(new GameObject("ClickModule")).AddComponent<ClickGaugeMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            float damage = 0f;
            module.Initialize(ArcadeContext(amount => damage += amount));
            module.StartGame();

            for (int frame = 0; frame < 400 && damage <= 0f; frame++)
            {
                module.TickGame(1f / 60f, false);
            }

            Assert.That(damage, Is.InRange(9f, 11f), "Letting the fire go out costs health.");
            Assert.That(module.Gauge, Is.EqualTo(100f).Within(0.01f), "The rules refill the gauge at once.");
            Assert.That(module.IsFireOut, Is.True, "Only the picture stays out for a moment.");
            Assert.That(module.FillNormalized, Is.LessThan(0.05f));
            Assert.That(module.ActiveSmokeCount, Is.GreaterThanOrEqualTo(10), "Going out puffs a cloud of smoke.");

            for (int frame = 0; frame < 40; frame++)
            {
                module.TickGame(1f / 60f, false);
            }

            Assert.That(module.IsFireOut, Is.False);
            Assert.That(module.FillNormalized, Is.GreaterThan(0.8f), "The fire lights again within about half a second.");
        }

        [Test]
        public void GridDodge_HazardsSlideAlongTheirRowAndTheBotCellsMatchTheBoard()
        {
            GridDodgeStageLayout stage = CreateArcadeStage<GridDodgeStageLayout>(MinigameModuleKind.GridDodge, out WorldStageHost host);
            GridDodgeMinigameModule module = Track(new GameObject("GridModule")).AddComponent<GridDodgeMinigameModule>();
            module.ConfigureStage(host, stage, Key.LeftArrow, Key.RightArrow, Key.DownArrow, Key.UpArrow, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            Assert.That(module.CurrentCell, Is.EqualTo(Vector2Int.zero));
            Assert.That(stage.Player.Position.magnitude, Is.LessThan(1f), "The player starts in the middle cell.");
            module.TickGame(0.01f, Vector2Int.right);
            Assert.That(module.CurrentCell, Is.EqualTo(Vector2Int.right));
            Assert.That(stage.Player.Position.x, Is.EqualTo(module.CellCenterPx(1)).Within(0.01f));
            Assert.That(module.CellCenterPx(1) - module.CellCenterPx(0), Is.EqualTo(stage.Board.SizePx.x * 0.2f).Within(0.01f), "Five cells fill the board.");
        }

        [Test]
        public void GridDodge_PoolPrefabCarriesTheThemePicturesAndAStepMakesRipples()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GridDodgeStageLayout>("Assets/03.Prefabs/Minigames/Stage/GridDodgeStage.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.PlayerHitSprite, Is.Not.Null);
            Assert.That(prefab.RippleSprite, Is.Not.Null);
            Assert.That(prefab.SplashSprite, Is.Not.Null);
            Assert.That(prefab.BubbleSprite, Is.Not.Null);
            Assert.That(prefab.CausticsSprite, Is.Not.Null);

            RectTransform area = CreateRect("GridPoolArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.black);
            Track(host.gameObject);
            GridDodgeStageLayout stage = UnityEngine.Object.Instantiate(prefab, host.Root, false);
            GridDodgeMinigameModule module = Track(new GameObject("GridPoolModule")).AddComponent<GridDodgeMinigameModule>();
            module.ConfigureStage(host, stage, Key.LeftArrow, Key.RightArrow, Key.DownArrow, Key.UpArrow, null);
            module.Initialize(ArcadeContext());
            module.StartGame();

            int ShimmerCount() => stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == "GridShimmer");
            int RippleCount() => stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == "GridFx");
            Assert.That(ShimmerCount(), Is.EqualTo(2), "Two layers of light drift over the water.");
            Assert.That(RippleCount(), Is.EqualTo(0));
            module.TickGame(0.01f, Vector2Int.right);
            Assert.That(module.CurrentCell, Is.EqualTo(Vector2Int.right), "The pictures never change the rules.");
            Assert.That(RippleCount(), Is.EqualTo(2), "A step leaves one ring where the duck was and one where it landed.");
        }

        [Test]
        public void Balance_MotionScaleScalesHowFastTheBarTiltsAndTheBallRolls()
        {
            Rect bounds = new(-400f, -240f, 800f, 480f);
            var original = new BalanceMotionModel { MotionScale = 1f };
            var half = new BalanceMotionModel { MotionScale = 0.5f };
            for (int frame = 0; frame < 20; frame++)
            {
                original.Step(1f / 60f, 1f, bounds);
                half.Step(1f / 60f, 1f, bounds);
            }

            Assert.That(Mathf.Abs(half.Angle), Is.EqualTo(Mathf.Abs(original.Angle) * 0.5f).Within(0.01f), "The bar tilts half as fast.");
            Assert.That(Mathf.Abs(half.BallPosition.x), Is.LessThan(Mathf.Abs(original.BallPosition.x) * 0.5f), "The ball rolls less than half as far.");
        }

        private BalanceMinigameModule CreateBalanceModule(out BalanceStageView stage, System.Action<float> onDamage = null)
        {
            RectTransform area = CreateRect("BalanceArea", new Vector2(600f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.white);
            stage = BalanceStageView.BuildDefault(host.Root, null, null);
            BalanceMinigameModule module = Track(new GameObject("BalanceModule")).AddComponent<BalanceMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.RightArrow, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { })));
            return module;
        }

        [Test]
        public void Balance_StageMotionScaleIsHalfByDefaultAndEditableOnTheStage()
        {
            BalanceMinigameModule module = CreateBalanceModule(out BalanceStageView stage);
            module.StartGame();
            Assert.That(stage.MotionScale, Is.EqualTo(0.5f));
            Assert.That(module.MotionScale, Is.EqualTo(0.5f));

            stage.MotionScale = 1.5f;
            module.TickGame(0.01f, 0f);
            Assert.That(module.MotionScale, Is.EqualTo(1.5f), "The value is read from the stage so the inspector can tune it.");
        }

        [Test]
        public void Balance_TheFirstBallAppearsOneSecondAfterTheStartAtAFixedHeightAndARandomSpot()
        {
            BalanceMinigameModule module = CreateBalanceModule(out BalanceStageView stage);
            module.StartGame();
            Assert.That(module.BallVisible, Is.False, "There is no ball at the start.");
            Assert.That(stage.RespawnDelaySeconds, Is.EqualTo(1f));

            module.TickGame(0.5f, 0f);
            Assert.That(module.BallVisible, Is.False, "Still waiting after half a second.");
            module.TickGame(0.55f, 0f);
            Assert.That(module.BallVisible, Is.True, "The ball appears after one second.");
            Assert.That(module.BallPositionPx.y, Is.EqualTo(stage.SpawnHeightPx).Within(0.01f), "A fixed height above the bar.");
            Assert.That(Mathf.Abs(module.BallPositionPx.x), Is.LessThanOrEqualTo(stage.SpawnXRangePx), "A slightly random spot.");
            Assert.That(module.BallOnBar, Is.False, "It starts in the air and drops onto the bar.");

            for (int frame = 0; frame < 120 && !module.BallOnBar; frame++) module.TickGame(1f / 30f, 0f);
            Assert.That(module.BallOnBar, Is.True, "The ball lands on the bar.");
        }

        [Test]
        public void Balance_BallThatLeavesTheBarCostsOneHitThenWaitsASecondBeforeAFreshBallDrops()
        {
            int hits = 0;
            BalanceMinigameModule module = CreateBalanceModule(out BalanceStageView stage, _ => hits++);
            stage.MotionScale = 3f;
            module.StartGame();
            module.TickGame(1.05f, 0f);
            for (int frame = 0; frame < 900 && hits == 0; frame++) module.TickGame(1f / 30f, -1f);

            Assert.That(hits, Is.EqualTo(1), "Falling costs health once.");
            Assert.That(module.BallVisible, Is.False, "The ball is gone right after the fall.");
            module.TickGame(0.5f, 0f);
            Assert.That(module.BallVisible, Is.False, "Still waiting after half a second.");
            module.TickGame(0.6f, 0f);
            Assert.That(module.BallVisible, Is.True, "A fresh ball drops in after one second.");
            Assert.That(module.BallPositionPx.y, Is.EqualTo(stage.SpawnHeightPx).Within(0.01f));
            Assert.That(hits, Is.EqualTo(1), "Waiting costs nothing.");
        }

        [Test]
        public void Balance_AssignRandomIdleDriftWhenBallDropsWithNoInput()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            bool driftedAfterDrop = false;
            for (int trial = 0; trial < 8 && !driftedAfterDrop; trial++)
            {
                balance.Reset();
                for (int frame = 0; frame < 120 && balance.IsOnBar; frame++)
                {
                    balance.Step(1f / 60f, -1f, bounds);
                }

                Assert.That(balance.IsOnBar, Is.False, "Precondition: ball should leave the bar.");
                float angleAtRelease = balance.Angle;
                for (int frame = 0; frame < 45; frame++)
                {
                    balance.Step(1f / 60f, 0f, bounds);
                }

                if (Mathf.Abs(balance.Angle - angleAtRelease) > 0.4f)
                {
                    driftedAfterDrop = true;
                }
            }

            Assert.That(driftedAfterDrop, Is.True,
                "Releasing input after the ball drops should apply a random idle drift direction.");
        }

        [Test]
        public void Balance_AssignRandomIdleDriftIfFlatPicksLeftOrRight()
        {
            var balance = new BalanceMotionModel();
            balance.Reset();
            balance.AssignRandomIdleDriftIfFlat();

            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 30; frame++)
            {
                balance.Step(1f / 60f, 0f, bounds);
            }

            Assert.That(Mathf.Abs(balance.Angle), Is.GreaterThan(0.5f),
                "Flat start should drift after random idle direction is assigned.");
        }

        [Test]
        public void Balance_HasNoAutomaticDisturbanceAndFailsOnlyWhenBallLeavesBounds()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 120; frame++) Assert.That(balance.Step(1f / 60f, 0f, bounds), Is.False);
            Assert.That(balance.Angle, Is.Zero.Within(0.0001f));
            Assert.That(balance.BallPosition.x, Is.Zero.Within(0.0001f));
            Assert.That(balance.IsOnBar, Is.True);
        }

        [Test]
        public void Balance_LeftKeyLowersLeftSideAndBallRollsLeft()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 20; frame++)
            {
                balance.Step(1f / 60f, 1f, bounds); // +1 = left key in module
            }

            Assert.That(balance.Angle, Is.GreaterThan(5f), "Left input should rotate CCW (positive Z, left side down).");
            Assert.That(balance.BallPosition.x, Is.LessThan(-5f), "Ball should roll toward the lowered left side.");
        }

        [Test]
        public void Balance_RightKeyLowersRightSideAndBallRollsRight()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 20; frame++)
            {
                balance.Step(1f / 60f, -1f, bounds); // -1 = right key in module
            }

            Assert.That(balance.Angle, Is.LessThan(-5f), "Right input should rotate CW (negative Z, right side down).");
            Assert.That(balance.BallPosition.x, Is.GreaterThan(5f), "Ball should roll toward the lowered right side.");
        }

        [Test]
        public void Balance_ContinuesDriftingInLastInputDirectionWhenReleased()
        {
            var balance = new BalanceMotionModel();
            Rect bounds = new(-400f, -240f, 800f, 480f);
            for (int frame = 0; frame < 10; frame++)
            {
                balance.Step(1f / 60f, 1f, bounds);
            }

            float angleAfterInput = balance.Angle;
            for (int frame = 0; frame < 30; frame++)
            {
                balance.Step(1f / 60f, 0f, bounds);
            }

            Assert.That(balance.Angle, Is.GreaterThan(angleAfterInput + 2f),
                "Bar should keep drifting in the last pressed direction until countered.");
        }

        private CatchMinigameModule CreateCatchModule(bool vertical, out CatchStageView stage, Action<float> onDamage = null,
            DifficultyDefinition difficulty = null)
        {
            RectTransform area = CreateRect(vertical ? "CatchVArea" : "CatchHArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.white);
            stage = CatchStageView.BuildDefault(host.Root, null);
            CatchMinigameModule module = Track(new GameObject("CatchModule")).AddComponent<CatchMinigameModule>();
            module.ConfigureStage(host, stage,
                vertical ? UnityEngine.InputSystem.Key.S : UnityEngine.InputSystem.Key.LeftArrow,
                vertical ? UnityEngine.InputSystem.Key.W : UnityEngine.InputSystem.Key.RightArrow, vertical, null);
            module.Initialize(new MinigameContext(0, difficulty, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { })));
            return module;
        }

        private static Transform FindFruit(CatchStageView stage)
        {
            return stage.transform.Cast<Transform>().First(child => child.name == "Fruit" && child.gameObject.activeSelf);
        }

        [Test]
        public void Catch_AllFruitIsCollectibleAndOnlyMissesCauseDamage()
        {
            int damage = 0;
            CatchMinigameModule module = CreateCatchModule(false, out CatchStageView stage, amount => damage += Mathf.RoundToInt(amount));
            module.StartGame();
            module.TickGame(0.5f, 0f);
            Assert.That(module.ActiveItemCount, Is.EqualTo(1));

            // A fruit dropped into the bowl is caught.
            FindFruit(stage).localPosition = stage.Catcher.transform.localPosition + new Vector3(0f, 0.2f, 0f);
            module.TickGame(0.01f, 0f);
            Assert.That(module.CaughtCount, Is.EqualTo(1));
            Assert.That(damage, Is.Zero);

            // A fruit that reaches the floor away from the bowl is a miss.
            module.ResetGame();
            module.StartGame();
            module.TickGame(0.5f, 0f);
            Vector3 floor = new Vector3(1.5f, -1.45f, 0f);
            FindFruit(stage).localPosition = floor;
            module.TickGame(0.01f, 0f);
            Assert.That(module.CaughtCount, Is.Zero);
            Assert.That(damage, Is.InRange(4, 6));
        }

        [Test]
        public void Catch_FruitAndBowlUseCircleColliders()
        {
            CreateCatchModule(false, out CatchStageView stage);

            Assert.That(stage.CatcherShape, Is.InstanceOf<CircleCollider2D>());
            Assert.That(stage.FruitTemplate.GetComponent<Collider2D>(), Is.InstanceOf<CircleCollider2D>());
        }

        [Test]
        public void SlotPanelFlash_OverlayCoversTheWholeGameAboveItAndRestoresThemeAfterFlash()
        {
            Color themeFill = new Color(0.13f, 0.42f, 0.35f);
            GameObject slot = Track(new GameObject("SlotFlashTest", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            UnityEngine.UI.Image panel = slot.GetComponent<UnityEngine.UI.Image>();
            panel.color = themeFill;
            GameObject playArea = Track(new GameObject("PlayArea", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            playArea.transform.SetParent(slot.transform, false);
            UnityEngine.UI.Image playAreaFill = playArea.GetComponent<UnityEngine.UI.Image>();
            playAreaFill.color = themeFill;
            GameObject ball = Track(new GameObject("BalanceBall", typeof(RectTransform), typeof(UnityEngine.UI.Image)));
            ball.transform.SetParent(playArea.transform, false);
            UnityEngine.UI.Image ballImage = ball.GetComponent<UnityEngine.UI.Image>();
            ballImage.color = Color.white;

            SlotPanelFlash flash = slot.AddComponent<SlotPanelFlash>();
            flash.Configure(0, panel, playAreaFill, null, themeFill);

            Transform overlay = slot.transform.Find("HitFlash");
            Assert.That(overlay, Is.Not.Null, "The flash is a child of the slot, so rebuilding the game never deletes it.");
            Assert.That(overlay.GetComponent<Canvas>(), Is.Null);
            Assert.That(overlay.GetSiblingIndex(), Is.EqualTo(playArea.transform.GetSiblingIndex() + 1), "Right above the play area.");
            Assert.That(playArea.transform.Find("HitFlash"), Is.Null);

            // EditMode may invoke MonoBehaviour.LateUpdate between assertions. Disable the
            // component so this test controls the single tick it is asserting explicitly.
            flash.enabled = false;
            flash.Trigger();
            // CI may report a full frame delta for this direct EditMode invocation. Keep the
            // assertion at the start of the flash curve instead of depending on that delta.
            typeof(SlotPanelFlash).GetField("remaining", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(flash, 10f);
            Assert.That(overlay.GetSiblingIndex(), Is.EqualTo(playArea.transform.GetSiblingIndex() + 1));
            Assert.That(panel.color, Is.EqualTo(themeFill));
            Assert.That(playAreaFill.color, Is.EqualTo(themeFill));
            Assert.That(ballImage.color, Is.EqualTo(Color.white));

            typeof(SlotPanelFlash).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(flash, null);
            UnityEngine.UI.Image overlayImage = overlay.GetComponent<UnityEngine.UI.Image>();
            Assert.That(overlayImage.color.a, Is.GreaterThan(0.5f), "A strong red veil at the start of the flash.");
            Assert.That(overlayImage.color.a, Is.LessThan(0.8f));
            Assert.That(overlayImage.color.r, Is.GreaterThan(0.9f));
            Assert.That(panel.color, Is.EqualTo(themeFill));
            Assert.That(playAreaFill.color, Is.EqualTo(themeFill));

            typeof(SlotPanelFlash).GetMethod("ResetVisuals", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(flash, null);
            Assert.That(overlay.gameObject.activeSelf, Is.False);
            Assert.That(panel.color, Is.EqualTo(themeFill));
            Assert.That(playAreaFill.color, Is.EqualTo(themeFill));
            Assert.That(ballImage.color, Is.EqualTo(Color.white));
        }

        [Test]
        public void MinigameContext_ApplyDamageNotifiesSlotFlashBridge()
        {
            int seenSlot = -1;
            SlotDamageFlashBridge.Register(index => seenSlot = index);
            try
            {
                var context = new MinigameContext(2, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, _ => { });
                context.ApplyDamage(5f);
                Assert.That(seenSlot, Is.EqualTo(2));
            }
            finally
            {
                SlotDamageFlashBridge.Clear();
            }
        }

        [Test]
        public void DamageApplied_EventIncludesSlotIndex()
        {
            var bus = new GameEventBus();
            int seenSlot = -999;
            bus.Subscribe(GameEventType.DamageApplied, message => seenSlot = message.SlotIndex);
            var session = new RunSession(bus);
            DifficultyDefinition difficulty = CreateDifficulty(10f, 37f);
            session.Configure(difficulty, CreateDefinitions());
            session.BeginStageIntroduction();
            session.StartNextStage();
            session.ApplyDamage(4f, 2);
            Assert.That(seenSlot, Is.EqualTo(2));
            Assert.That(session.Health, Is.EqualTo(difficulty.StartingHealth - 4f));
        }

        [Test]
        public void Catch_BasketSitsOnBottomForHorizontalAndRightForVertical()
        {
            AssertCatcherHome(vertical: false, expectRightEdge: false);
            AssertCatcherHome(vertical: true, expectRightEdge: true);
        }

        [Test]
        public void Catch_InputGainMovesBasketFasterThanDefault()
        {
            var defaultModel = new DodgeMovementModel();
            var fastModel = new DodgeMovementModel();
            // 이동 모델은 45프레임이면 ±150 안에서 두 모델 모두 벽에 붙어 같은 값이 된다.
            // 게인 효과를 재려면 경계에 닿기 전에 재야 한다.
            const float minimum = -2000f;
            const float maximum = 2000f;
            float defaultPosition = 0f;
            float fastPosition = 0f;
            for (int frame = 0; frame < 45; frame++)
            {
                defaultPosition = defaultModel.Step(defaultPosition, 1f, 1f / 30f, minimum, maximum);
                fastPosition = fastModel.Step(fastPosition, 1f, 1f / 30f, minimum, maximum, 2f);
            }

            Assert.That(Mathf.Abs(fastPosition), Is.LessThan(maximum),
                "Gain comparison is meaningless once a model is clamped at the boundary.");
            Assert.That(Mathf.Abs(fastPosition), Is.GreaterThan(Mathf.Abs(defaultPosition) + 8f),
                "Catch basket input gain should accelerate movement beyond the default dodge model.");
        }

        [Test]
        public void Dodge_RoadPrefabCarriesThePicturesAndAHitThrowsFeathers()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<DodgeStageLayout>("Assets/03.Prefabs/Minigames/Stage/DodgeStage.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.PlayerHitSprite, Is.Not.Null);
            Assert.That(prefab.RoadSprite, Is.Not.Null);
            Assert.That(prefab.SidewalkSprite, Is.Not.Null);
            Assert.That(prefab.FeatherSprite, Is.Not.Null);
            Assert.That(prefab.SparkSprite, Is.Not.Null);
            Assert.That(prefab.GustSprite, Is.Not.Null);
            Assert.That(prefab.HeavySprite, Is.Not.Null);
            Assert.That(prefab.WarningSprite, Is.Not.Null);

            RectTransform area = CreateRect("DodgeRoadArea", new Vector2(400f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.black);
            Track(host.gameObject);
            DodgeStageLayout stage = UnityEngine.Object.Instantiate(prefab, host.Root, false);
            DodgeMinigameModule module = Track(new GameObject("DodgeRoadModule")).AddComponent<DodgeMinigameModule>();
            module.ConfigureStage(host, stage, false, null);
            module.Initialize(ArcadeContext());
            module.StartGame();

            int Count(string spriteName) => stage.GetComponentsInChildren<StageSprite>(false).Count(sprite => sprite.name == spriteName);
            Assert.That(Count("DodgeRoad"), Is.EqualTo(1));
            Assert.That(Count("DodgeSidewalk"), Is.EqualTo(2), "A pavement at each end of the road.");
            Assert.That(Count("DodgeFx"), Is.EqualTo(0));

            module.SpawnHazardForTest(stage.Player.Position, Vector2.zero, heavy: false);
            module.TickGame(0.05f, Vector2.zero);
            Assert.That(module.ActiveHazardCount, Is.EqualTo(0), "The car that hit the chicken is gone: the pictures never change the rules.");
            Assert.That(Count("DodgeFx"), Is.EqualTo(1 + 9), "A bonk and nine feathers.");
        }

        [Test]
        public void Dodge_PlayerSitsOnBottomForHorizontalAndRightForVertical()
        {
            AssertDodgePlayerHome(vertical: false, expectRightEdge: false);
            AssertDodgePlayerHome(vertical: true, expectRightEdge: true);
        }

        private FlightMinigameModule CreateFlightModule(out WorldStageHost host, out FlightStageView stage, Action<float> onDamage = null)
        {
            RectTransform area = CreateRect("FlightArea", new Vector2(400f, 300f));
            host = WorldStageHost.Create(area, new Color(0.58f, 0.83f, 1f));
            stage = FlightStageView.BuildDefault(host.Root, null, null, null);
            FlightMinigameModule module = Track(new GameObject("FlightModule")).AddComponent<FlightMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { })));
            return module;
        }

        private static Transform FindFlightPlane(FlightStageView stage)
        {
            return stage.transform.Cast<Transform>().First(child => child.name == "Plane" && child.gameObject.activeSelf);
        }

        [Test]
        public void Flight_SpawnsOneWideAirplaneOutsideTheViewAndSlidesIn()
        {
            FlightMinigameModule module = CreateFlightModule(out WorldStageHost host, out FlightStageView stage);

            module.StartGame();
            module.TickGame(2.01f, false);

            Assert.That(module.ActiveObstacleCount, Is.EqualTo(1));
            Transform plane = FindFlightPlane(stage);
            Assert.That(plane.localScale.x, Is.GreaterThan(plane.localScale.y), "An airplane is wider than it is tall.");
            // It spawned fully outside the right edge and has only moved a short way in.
            float leftEdgePx = plane.localPosition.x * 100f - plane.localScale.x * 50f;
            Assert.That(leftEdgePx, Is.GreaterThan(host.BoundsPx.xMax - 260f));
        }

        [Test]
        public void Flight_HitCostsHealthOnceAndThePlaneKeepsFlying()
        {
            int hits = 0;
            FlightMinigameModule module = CreateFlightModule(out _, out FlightStageView stage, _ => hits++);
            module.StartGame();
            module.TickGame(2.01f, false);
            Transform plane = FindFlightPlane(stage);

            plane.localPosition = stage.Bird.transform.localPosition;
            module.TickGame(0.01f, false);
            module.TickGame(0.01f, false);

            Assert.That(hits, Is.EqualTo(1), "A plane that already hit must not damage again.");
            Assert.That(module.ActiveObstacleCount, Is.EqualTo(1), "The plane is not removed on impact.");
        }

        [Test]
        public void Flight_PlaneThatMissesTheBirdCostsNothing()
        {
            int hits = 0;
            FlightMinigameModule module = CreateFlightModule(out _, out FlightStageView stage, _ => hits++);
            module.StartGame();
            module.TickGame(2.01f, false);
            Transform plane = FindFlightPlane(stage);

            plane.localPosition = stage.Bird.transform.localPosition + new Vector3(0f, 2f, 0f);
            module.TickGame(0.01f, false);

            Assert.That(hits, Is.EqualTo(0));
        }

        [Test]
        public void WorldStageHost_GivesEveryLiveStageItsOwnSpotAndFreesItWhenDestroyed()
        {
            RectTransform areaA = CreateRect("StageAreaA", new Vector2(400f, 300f));
            RectTransform areaB = CreateRect("StageAreaB", new Vector2(400f, 300f));
            WorldStageHost first = WorldStageHost.Create(areaA, Color.blue);
            WorldStageHost second = WorldStageHost.Create(areaB, Color.blue);

            Assert.That(first.Root.position, Is.Not.EqualTo(second.Root.position));
            Vector3 freed = first.Root.position;
            // Edit mode does not call OnDestroy, so release explicitly (play mode calls it on destroy).
            first.Release();
            RectTransform areaC = CreateRect("StageAreaC", new Vector2(400f, 300f));
            WorldStageHost third = WorldStageHost.Create(areaC, Color.blue);

            Assert.That(third.Root.position, Is.EqualTo(freed), "A freed spot is reused.");
            Assert.That(first.Root == null, Is.True, "Releasing the host destroys its stage.");
        }

        private ArcheryMinigameModule CreateArcheryModule(out ArcheryStageView stage, Action<float> onDamage = null, DifficultyDefinition difficulty = null)
        {
            RectTransform area = CreateRect("ArcheryArea", new Vector2(600f, 300f));
            WorldStageHost host = WorldStageHost.Create(area, Color.white);
            stage = ArcheryStageView.BuildDefault(host.Root, null, null, null);
            ArcheryMinigameModule module = Track(new GameObject("ArcheryModule")).AddComponent<ArcheryMinigameModule>();
            module.ConfigureStage(host, stage, UnityEngine.InputSystem.Key.RightShift, null);
            module.Initialize(new MinigameContext(0, difficulty, null, new GameEventBus(), new ScratchCoordinateAdapter(), null, onDamage ?? (_ => { })));
            return module;
        }

        private static List<Transform> ArcheryTargets(ArcheryStageView stage)
        {
            return stage.transform.Cast<Transform>().Where(child => child.name == "Target" && child.gameObject.activeSelf).ToList();
        }

        /// <summary>Slow targets and one chosen target in the path of the arrow at a given height; the rest cannot be hit.</summary>
        private ArcheryMinigameModule PrepareArcheryShot(out ArcheryStageView stage, out Transform chosen)
        {
            DifficultyDefinition slow = ScriptableObject.CreateInstance<DifficultyDefinition>();
            cleanup.Add(slow);
            slow.ConfigurePace(0.25f, 1f);
            ArcheryMinigameModule module = CreateArcheryModule(out stage, null, slow);
            module.StartGame();
            List<Transform> targets = ArcheryTargets(stage);
            for (int index = 1; index < targets.Count; index++)
            {
                targets[index].GetComponent<Collider2D>().enabled = false;
            }

            chosen = targets[0];
            return module;
        }

        /// <summary>Puts the chosen target in the path of the arrow at a height above or below the arrow.</summary>
        private static void AimArcheryTarget(ArcheryStageView stage, Transform chosen, float heightOffsetPx)
        {
            Vector3 arrow = stage.Arrow.transform.localPosition;
            chosen.localPosition = new Vector3(arrow.x - 3f, heightOffsetPx * 0.01f, 0f);
        }

        [Test]
        public void Archery_ChargeBuildsArrowSpeedAndFullDrawNeverLoosesByItself()
        {
            ArcheryMinigameModule module = CreateArcheryModule(out _);
            module.StartGame();

            module.TickGame(0.3f, true, false);
            Assert.That(module.ChargeNormalized, Is.InRange(0.2f, 0.3f));
            module.TickGame(5f, true, false);
            Assert.That(module.ChargeNormalized, Is.EqualTo(1f).Within(0.001f), "The draw has a maximum.");
            Assert.That(module.ArrowFlying, Is.False, "Reaching the maximum does not loose the arrow.");

            module.TickGame(0.01f, false, true);
            Assert.That(module.ArrowFlying, Is.True);
            Assert.That(module.CurrentArrowSpeed, Is.EqualTo(ArcheryMinigameModule.MaxArrowSpeed).Within(1f));

            ArcheryMinigameModule weak = CreateArcheryModule(out _);
            weak.StartGame();
            weak.TickGame(0.3f, true, false);
            weak.TickGame(0.01f, false, true);
            Assert.That(weak.CurrentArrowSpeed, Is.InRange(ArcheryMinigameModule.MinArrowSpeed, ArcheryMinigameModule.MaxArrowSpeed - 200f),
                "A short draw is a slower arrow.");
        }

        [Test]
        public void Archery_ArrowScoresByHowCloseToTheCentreItLands()
        {
            ArcheryMinigameModule centre = PrepareArcheryShot(out ArcheryStageView centreStage, out Transform centreTarget);
            centre.TickGame(0.6f, true, false);
            AimArcheryTarget(centreStage, centreTarget, 0f);
            centre.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 30 && centre.HitCount == 0; tick++) centre.TickGame(0.05f, false, false);
            Assert.That(centre.HitCount, Is.EqualTo(1));
            Assert.That(centre.LastHitPoints, Is.GreaterThanOrEqualTo(8), "A shot through the middle scores almost full.");

            ArcheryMinigameModule rim = PrepareArcheryShot(out ArcheryStageView rimStage, out Transform rimTarget);
            rim.TickGame(0.6f, true, false);
            AimArcheryTarget(rimStage, rimTarget, 34f);
            rim.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 30 && rim.HitCount == 0; tick++) rim.TickGame(0.05f, false, false);
            Assert.That(rim.HitCount, Is.EqualTo(1));
            Assert.That(rim.LastHitPoints, Is.InRange(1, 3), "A shot near the rim scores little.");
        }

        [Test]
        public void Archery_HitTargetVanishesAndComesBackAfterAFewSeconds()
        {
            ArcheryMinigameModule module = PrepareArcheryShot(out ArcheryStageView stage, out Transform target);
            int before = module.ActiveTargetCount;
            module.TickGame(0.6f, true, false);
            AimArcheryTarget(stage, target, 0f);
            module.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 30 && module.HitCount == 0; tick++) module.TickGame(0.05f, false, false);
            module.TickGame(0.5f, false, false);
            module.TickGame(0.5f, false, false);
            Assert.That(module.ActiveTargetCount, Is.EqualTo(before - 1), "The hit target is gone.");

            for (int second = 0; second < 6; second++) module.TickGame(1f, false, false);
            Assert.That(module.ActiveTargetCount, Is.EqualTo(before), "It comes back a few seconds later.");
        }

        [Test]
        public void Archery_ScoreDrainsOnePerIntervalAndOnRunningOutCostsOneHitAndResetsToFive()
        {
            int damage = 0;
            int hits = 0;
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage, amount => { damage += Mathf.RoundToInt(amount); hits++; });
            module.StartGame();
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.StartScore));
            Assert.That(stage.ScoreDrainSeconds, Is.EqualTo(0.5f), "One point per half second by default, editable on the stage.");

            float step = stage.ScoreDrainSeconds + 0.01f;
            module.TickGame(step, false, false);
            Assert.That(module.Score, Is.EqualTo(9));
            for (int drain = 0; drain < 8; drain++) module.TickGame(step, false, false);
            Assert.That(module.Score, Is.EqualTo(1));
            Assert.That(hits, Is.Zero);

            module.TickGame(step, false, false);
            Assert.That(hits, Is.EqualTo(1), "Reaching zero costs health exactly once.");
            Assert.That(damage, Is.InRange(4, 6));
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.ScoreAfterReset));
        }

        [Test]
        public void Archery_ShowsAsManyTargetsAsTheStageSays()
        {
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage);
            module.StartGame();
            Assert.That(stage.TargetCount, Is.EqualTo(4), "Four targets by default.");
            Assert.That(module.ActiveTargetCount, Is.EqualTo(4));

            stage.TargetCount = 6;
            module.ResetGame();
            module.StartGame();
            Assert.That(module.ActiveTargetCount, Is.EqualTo(6), "The count comes from the stage, so it can be tuned in the inspector.");
        }

        [Test]
        public void Archery_EveryArrowCostsAPointAndAMissCostsMore()
        {
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage);
            stage.ScoreDrainSeconds = 1000f;
            module.StartGame();
            foreach (Transform target in ArcheryTargets(stage)) target.GetComponent<Collider2D>().enabled = false;
            Assert.That(stage.ShotCost, Is.EqualTo(1));
            Assert.That(stage.MissPenalty, Is.EqualTo(3));

            module.TickGame(0.3f, true, false);
            module.TickGame(0.01f, false, true);
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.StartScore - 1), "Loosing an arrow costs a point.");
            for (int tick = 0; tick < 60 && module.ArrowFlying; tick++) module.TickGame(0.05f, false, false);
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.StartScore - 1 - 3), "An arrow that hits nothing costs three more.");
        }

        [Test]
        public void Archery_ShotCostAndMissPenaltyComeFromTheStage()
        {
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage);
            stage.ScoreDrainSeconds = 1000f;
            stage.ShotCost = 2;
            stage.MissPenalty = 5;
            module.StartGame();
            foreach (Transform target in ArcheryTargets(stage)) target.GetComponent<Collider2D>().enabled = false;

            module.TickGame(0.3f, true, false);
            module.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 60 && module.ArrowFlying; tick++) module.TickGame(0.05f, false, false);

            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.StartScore - 2 - 5));
        }

        [Test]
        public void Archery_APenaltyThatReachesZeroCostsOneHitAndResetsTheScore()
        {
            int hits = 0;
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage, _ => hits++);
            stage.ScoreDrainSeconds = 1000f;
            stage.MissPenalty = 50;
            module.StartGame();
            foreach (Transform target in ArcheryTargets(stage)) target.GetComponent<Collider2D>().enabled = false;

            module.TickGame(0.3f, true, false);
            module.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 60 && module.ArrowFlying; tick++) module.TickGame(0.05f, false, false);

            Assert.That(hits, Is.EqualTo(1));
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.ScoreAfterReset));
        }

        [Test]
        public void Archery_ArrowThatFliesByCostsPointsButNoHealthDirectly()
        {
            int hits = 0;
            ArcheryMinigameModule module = CreateArcheryModule(out ArcheryStageView stage, _ => hits++);
            stage.ScoreDrainSeconds = 1000f;
            module.StartGame();
            foreach (Transform target in ArcheryTargets(stage)) target.GetComponent<Collider2D>().enabled = false;

            module.TickGame(0.5f, true, false);
            module.TickGame(0.01f, false, true);
            for (int tick = 0; tick < 40 && module.ArrowFlying; tick++) module.TickGame(0.05f, false, false);

            Assert.That(module.ArrowFlying, Is.False, "A missed arrow returns to the bow.");
            Assert.That(hits, Is.Zero, "While the score stays above zero a miss costs no health.");
            Assert.That(module.HitCount, Is.Zero);
        }

        [Test]
        public void VariantCatalog_HasExactlyThirtyUniqueLegacyIds()
        {
            MinigameDefinition[] variants = LoadVariants();
            int[] expected = { 1, 2, 3, 4, 8, 9, 10, 11, 12, 16, 17, 18, 19, 20, 25, 26, 27, 28, 33, 34, 35, 36, 41, 42, 43, 44, 49, 50, 57, 58 };
            Assert.That(variants, Has.Length.EqualTo(30));
            Assert.That(variants.Select(value => value.LegacyId).OrderBy(value => value), Is.EqualTo(expected));
            Assert.That(variants.Count(value => value.ControlScheme == MinigameControlScheme.RightShiftAction), Is.EqualTo(4));
            Assert.That(variants.Count(value => value.ControlScheme == MinigameControlScheme.SpaceAction), Is.EqualTo(4));
            UnityEngine.InputSystem.Key[] allowedKeys =
            {
                UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.W,
                UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.UpArrow,
                UnityEngine.InputSystem.Key.Numpad0, UnityEngine.InputSystem.Key.Space
            };
            Assert.That(variants.All(value => allowedKeys.Contains(MinigameControlUtility.StartKey(value.ControlScheme))), Is.True);
        }

        [Test]
        public void KeyboardBindings_ExcludeLegacyZeroAndLeftShift()
        {
            string inputActions = File.ReadAllText("Assets/InputSystem_Actions.inputactions");
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/digit0"));
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/leftShift"));
            Assert.That(inputActions, Does.Not.Contain("<Keyboard>/numpad0"));
        }

        [Test]
        public void ClickGauge_IsDrawnFromVectorCampfireArtWithoutFrameSprites()
        {
            foreach (string file in new[] { "click-bellows", "click-flame", "click-hearth", "click-forest", "click-wind" })
            {
                Assert.That(File.Exists($"Assets/04.Sprites/ClickGauge/{file}.svg"), Is.True, file);
            }

            Assert.That(Directory.GetFiles("Assets/04.Sprites/ClickGauge", "*.png"), Has.Length.LessThanOrEqualTo(2),
                "Only the two generated soft textures (glow, vignette); the 100 original gauge frames stay out.");
        }

        [Test]
        public void HealthBar_UsesMaskedHorizontalGrowShrink()
        {
            var parent = Track(new GameObject("HealthParent", typeof(RectTransform)));
            MaskedFillBar bar = MaskedFillBar.CreateHorizontal(
                parent.transform, new Vector2(0.015f, 0.1f), new Vector2(0.985f, 0.9f), Color.green);
            bar.SetNormalized(0.25f);
            Assert.That(bar.Mask.GetComponent<UnityEngine.UI.RectMask2D>(), Is.Not.Null);
            Assert.That(bar.Mask.anchorMax.x, Is.EqualTo(0.2575f).Within(0.0001f));
            bar.SetNormalized(1f);
            Assert.That(bar.Mask.anchorMax.x, Is.EqualTo(0.985f).Within(0.0001f));
        }

        [Test]
        public void MinigameThemeColors_SpreadHuesAwayFromDamageRed()
        {
            MinigameThemePalette themePalette = AssetDatabase.LoadAssetAtPath<MinigameThemePalette>(
                "Assets/07.Datas/Visuals/MinigameThemePalette.asset");
            Assert.That(themePalette, Is.Not.Null);
            MinigameThemeColors.Bind(themePalette);
            try
            {
                MinigameModuleKind[] kinds = Enum.GetValues(typeof(MinigameModuleKind))
                    .Cast<MinigameModuleKind>()
                    .Where(kind => kind != MinigameModuleKind.Unknown)
                    .ToArray();
                foreach (MinigameModuleKind kind in kinds)
                {
                    Color color = MinigameThemeColors.SlotBackground(kind);
                    MinigameThemeColors.ToHsv(color, out float hueDegrees, out float saturation, out _);
                    Assert.That(hueDegrees <= 12f || hueDegrees >= 350f, Is.False,
                        $"{kind} idle hue {hueDegrees:0} overlaps the damage-flash red band.");
                    Assert.That(saturation, Is.GreaterThan(0.10f),
                        $"{kind} is too gray to read as a pastel theme.");
                }
            }
            finally
            {
                MinigameThemeColors.Bind(null);
            }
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
        public void CombinationGenerator_NeverPairsTwoRightShiftOrTwoSpaceActions()
        {
            MinigameDefinition[] variants = LoadVariants();
            var generator = new CombinationGenerator();
            for (int seed = 0; seed < 2000; seed++)
            {
                MinigameDefinition[] combo = generator.Generate(variants, seed);
                Assert.That(combo.Count(value => value.ControlScheme == MinigameControlScheme.RightShiftAction),
                    Is.LessThanOrEqualTo(1), $"Seed {seed} selected two Right Shift games.");
                Assert.That(combo.Count(value => value.ControlScheme == MinigameControlScheme.SpaceAction),
                    Is.LessThanOrEqualTo(1), $"Seed {seed} selected two Space games.");
            }

            MinigameDefinition[] rightShift = variants.Where(value => value.ControlScheme == MinigameControlScheme.RightShiftAction).Take(2).ToArray();
            MinigameDefinition fillerA = variants.First(value => value.ControlScheme == MinigameControlScheme.ArrowHorizontal);
            MinigameDefinition fillerB = variants.First(value =>
                value.ControlScheme == MinigameControlScheme.WasdHorizontal && value.FamilyId != fillerA.FamilyId);
            MinigameDefinition[] illegal = { rightShift[0], rightShift[1], fillerA, fillerB };
            Assert.That(CombinationGenerator.IsValid(illegal), Is.False);
        }

        [Test]
        public void CombinationGenerator_CoversAllThirtyCandidatesAcrossSeeds()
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
        public void CombinationGenerator_AllowsSpaceAndRightShiftActionTogether()
        {
            MinigameDefinition[] variants = LoadVariants();
            MinigameDefinition rightShift = variants.First(value => value.ControlScheme == MinigameControlScheme.RightShiftAction);
            MinigameDefinition space = variants.First(value =>
                value.ControlScheme == MinigameControlScheme.SpaceAction && value.FamilyId != rightShift.FamilyId);
            MinigameDefinition fillerA = variants.First(value =>
                value.FamilyId != rightShift.FamilyId && value.FamilyId != space.FamilyId &&
                value.ControlScheme == MinigameControlScheme.ArrowHorizontal);
            MinigameDefinition fillerB = variants.First(value =>
                value.FamilyId != rightShift.FamilyId && value.FamilyId != space.FamilyId &&
                value.FamilyId != fillerA.FamilyId && value.ControlScheme == MinigameControlScheme.WasdHorizontal);

            MinigameDefinition[] combo = { rightShift, space, fillerA, fillerB };
            Assert.That(CombinationGenerator.IsValid(combo), Is.True);
            Assert.That((rightShift.InputChannels & space.InputChannels), Is.EqualTo(InputChannel.None));
        }

        [Test]
        public void GameplayKeys_WasdTwoAxisIncludesAllFourKeys()
        {
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.WasdTwoAxis),
                Is.EquivalentTo(new[] { Key.W, Key.A, Key.S, Key.D }));
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.WasdVertical),
                Is.EquivalentTo(new[] { Key.W, Key.S }));
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.SpaceAction),
                Is.EquivalentTo(new[] { Key.Space }));
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.RightShiftAction),
                Is.EquivalentTo(new[] { Key.Numpad0 }));
        }

        [Test]
        public void CombinationGenerator_SameSeedIsDeterministicAndNearbySeedsCanDiffer()
        {
            MinigameDefinition[] variants = LoadVariants();
            var generator = new CombinationGenerator();
            const int seed = 17;
            int[] first = generator.Generate(variants, seed).Select(value => value.LegacyId).ToArray();
            int[] retry = generator.Generate(variants, seed).Select(value => value.LegacyId).ToArray();
            Assert.That(retry, Is.EqualTo(first));

            int changed = 0;
            for (int offset = 1; offset <= 40; offset++)
            {
                int[] next = generator.Generate(variants, seed + offset).Select(value => value.LegacyId).ToArray();
                if (!next.SequenceEqual(first)) changed++;
            }
            Assert.That(changed, Is.GreaterThan(0), "Nearby seeds must be able to change the four-slot set.");
        }

        [Test]
        public void ControlScheme_VerticalPlayAxisMatchesDesignSpec()
        {
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.ArrowVertical), Is.True);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.WasdVertical), Is.True);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.ArrowHorizontal), Is.False);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.WasdHorizontal), Is.False);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.ArrowTwoAxis), Is.False);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.WasdTwoAxis), Is.False);
            Assert.That(MinigameControlUtility.UsesVerticalPlayAxis(MinigameControlScheme.RightShiftAction), Is.False);
        }

        [Test]
        public void AxisSwitchFamilies_FactoryBindsPlayAxisToControlScheme()
        {
            MinigameDefinition[] variants = LoadVariants()
                .Where(value => value.ModuleKind is MinigameModuleKind.Dodge or MinigameModuleKind.Shoot
                    or MinigameModuleKind.Catch or MinigameModuleKind.LaneDodge)
                .ToArray();
            Assert.That(variants, Has.Length.EqualTo(16));

            var factory = new MinigameModuleFactory(null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            foreach (MinigameDefinition definition in variants)
            {
                RectTransform area = CreateRect($"AxisArea-{definition.LegacyId}", new Vector2(400f, 300f));
                bool expectedVertical = MinigameControlUtility.UsesVerticalPlayAxis(definition.ControlScheme);
                IMinigameModule created = factory.Create(0, area, definition);
                Assert.That(created, Is.Not.Null, definition.name);

                switch (created)
                {
                    case DodgeMinigameModule dodge:
                        Assert.That(dodge.UsesVerticalPlayAxis, Is.EqualTo(expectedVertical), definition.name);
                        break;
                    case ShootMinigameModule shoot:
                        Assert.That(shoot.UsesVerticalPlayAxis, Is.EqualTo(expectedVertical), definition.name);
                        break;
                    case CatchMinigameModule catchModule:
                        Assert.That(catchModule.UsesVerticalPlayAxis, Is.EqualTo(expectedVertical), definition.name);
                        break;
                    case LaneDodgeMinigameModule lane:
                        Assert.That(lane.UsesVerticalPlayAxis, Is.EqualTo(expectedVertical), definition.name);
                        Assert.That(Mathf.Abs(lane.PlayerZRotation), Is.LessThan(0.1f), definition.name);
                        break;
                    default:
                        Assert.Fail($"Unexpected module type for {definition.name}: {created.GetType().Name}");
                        break;
                }
            }
        }

        [Test]
        public void Catch_ProgressAxisFlipsWithVerticalControlScheme()
        {
            AssertCatchTravelAxis(vertical: false, expectHorizontalTravel: false);
            AssertCatchTravelAxis(vertical: true, expectHorizontalTravel: true);
        }

        [Test]
        public void CombinationGenerator_WritesSlotBiasReport()
        {
            MinigameDefinition[] variants = LoadVariants();
            var generator = new CombinationGenerator();
            var familyCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var slotFamilyCounts = new Dictionary<(int slot, string family), int>();
            var handCounts = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["left"] = 0,
                ["right"] = 0,
                ["shift"] = 0,
                ["space"] = 0
            };
            var legacyCounts = new Dictionary<int, int>();

            for (int seed = 0; seed < 5000; seed++)
            {
                MinigameDefinition[] combo = generator.Generate(variants, seed);
                for (int slot = 0; slot < combo.Length; slot++)
                {
                    MinigameDefinition definition = combo[slot];
                    familyCounts[definition.FamilyId] = familyCounts.TryGetValue(definition.FamilyId, out int familyCount) ? familyCount + 1 : 1;
                    legacyCounts[definition.LegacyId] = legacyCounts.TryGetValue(definition.LegacyId, out int legacyCount) ? legacyCount + 1 : 1;
                    var key = (slot, definition.FamilyId);
                    slotFamilyCounts[key] = slotFamilyCounts.TryGetValue(key, out int slotCount) ? slotCount + 1 : 1;

                    InputChannel channels = definition.InputChannels;
                    if ((channels & (InputChannel.WasdHorizontal | InputChannel.WasdVertical)) != 0) handCounts["left"]++;
                    if ((channels & (InputChannel.ArrowHorizontal | InputChannel.ArrowVertical)) != 0) handCounts["right"]++;
                    if ((channels & InputChannel.RightShift) != 0) handCounts["shift"]++;
                    if ((channels & InputChannel.Space) != 0) handCounts["space"]++;
                }
            }

            Assert.That(legacyCounts.Count, Is.EqualTo(30));
            Assert.That(legacyCounts.Values.Min(), Is.GreaterThan(0));

            // SPEC §6: no long-run slot bias. Each family's share in every slot stays near its overall share
            // (0.02 is about 4 standard deviations at 5,000 seeds).
            foreach (KeyValuePair<string, int> family in familyCounts)
            {
                double overall = family.Value / (5000.0 * 4);
                for (int slot = 0; slot < 4; slot++)
                {
                    double share = slotFamilyCounts.TryGetValue((slot, family.Key), out int count) ? count / 5000.0 : 0;
                    Assert.That(share, Is.EqualTo(overall).Within(0.02), $"{family.Key} in slot {slot + 1}");
                }
            }

            string evidenceDir = Path.Combine("ValidationArtifacts", "combinations");
            Directory.CreateDirectory(evidenceDir);
            string reportPath = Path.Combine(evidenceDir, "slot-bias-report.md");
            using (var writer = new StreamWriter(reportPath, false))
            {
                writer.WriteLine("# Slot / hand bias report");
                writer.WriteLine();
                writer.WriteLine("- Seeds: 5000");
                writer.WriteLine("- Slots per seed: 4");
                writer.WriteLine($"- Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} local");
                writer.WriteLine();
                writer.WriteLine("## Family frequency");
                writer.WriteLine();
                writer.WriteLine("| familyId | count |");
                writer.WriteLine("|---|---:|");
                foreach (KeyValuePair<string, int> pair in familyCounts.OrderBy(value => value.Key, StringComparer.Ordinal))
                {
                    writer.WriteLine($"| {pair.Key} | {pair.Value} |");
                }

                writer.WriteLine();
                writer.WriteLine("## Legacy ID frequency");
                writer.WriteLine();
                writer.WriteLine("| legacyId | count |");
                writer.WriteLine("|---|---:|");
                foreach (KeyValuePair<int, int> pair in legacyCounts.OrderBy(value => value.Key))
                {
                    writer.WriteLine($"| {pair.Key} | {pair.Value} |");
                }

                writer.WriteLine();
                writer.WriteLine("## Hand / channel occupancy (slot appearances)");
                writer.WriteLine();
                writer.WriteLine("| band | count |");
                writer.WriteLine("|---|---:|");
                foreach (KeyValuePair<string, int> pair in handCounts.OrderBy(value => value.Key, StringComparer.Ordinal))
                {
                    writer.WriteLine($"| {pair.Key} | {pair.Value} |");
                }

                writer.WriteLine();
                writer.WriteLine("## Slot × family (top-level check)");
                writer.WriteLine();
                writer.WriteLine("Each family appears in every slot index at least once across 5000 seeds.");
                writer.WriteLine();
                foreach (string family in familyCounts.Keys.OrderBy(value => value, StringComparer.Ordinal))
                {
                    for (int slot = 0; slot < RunSession.RequiredSlotCount; slot++)
                    {
                        Assert.That(slotFamilyCounts.ContainsKey((slot, family)), Is.True, $"family {family} missing from slot {slot}");
                    }
                }
            }

            Assert.That(File.Exists(reportPath), Is.True);
        }

        private void AssertCatcherHome(bool vertical, bool expectRightEdge)
        {
            CatchMinigameModule module = CreateCatchModule(vertical, out CatchStageView stage);
            module.StartGame();
            module.TickGame(0.05f, 0f);
            Vector2 pos = module.CatcherPosition;
            float z = stage.Catcher.transform.localEulerAngles.z;
            if (expectRightEdge)
            {
                Assert.That(pos.x, Is.GreaterThan(module.BoundsPx.xMax * 0.5f), "WS/↑↓ bowl should sit on the right.");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(z, 90f)), Is.LessThan(0.5f), "Side bowl should open left (+90° Z).");
            }
            else
            {
                Assert.That(pos.y, Is.LessThan(module.BoundsPx.yMin + 80f), "AD/←→ bowl should sit on the bottom.");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(z, 0f)), Is.LessThan(0.5f), "Bottom bowl should open upward.");
            }
        }

        private void AssertDodgePlayerHome(bool vertical, bool expectRightEdge)
        {
            DodgeStageLayout stage = CreateArcadeStage<DodgeStageLayout>(MinigameModuleKind.Dodge, out WorldStageHost host);
            DodgeMinigameModule module = Track(new GameObject(vertical ? "DodgeHomeModuleV" : "DodgeHomeModuleH")).AddComponent<DodgeMinigameModule>();
            module.ConfigureStage(host, stage, vertical, null);
            module.Initialize(ArcadeContext());
            module.StartGame();
            module.TickGame(0.05f, Vector2.zero);
            Vector2 pos = module.PlayerPosition;
            if (expectRightEdge)
            {
                Assert.That(pos.x, Is.GreaterThan(module.BoundsPx.xMax * 0.5f), "WS/↑↓ dodge player should sit on the right.");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(stage.Player.RotationZ, 90f)), Is.LessThan(0.5f));
            }
            else
            {
                Assert.That(pos.y, Is.LessThan(module.BoundsPx.yMin + 80f), "AD/←→ dodge player should sit on the bottom.");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(stage.Player.RotationZ, 0f)), Is.LessThan(0.5f));
            }
        }

        private void AssertCatchTravelAxis(bool vertical, bool expectHorizontalTravel)
        {
            CatchMinigameModule module = CreateCatchModule(vertical, out _);
            module.StartGame();
            module.TickGame(0.41f, 0f);
            Assert.That(module.UsesVerticalPlayAxis, Is.EqualTo(vertical));
            Assert.That(module.TryGetFirstItemPosition(out Vector2 before), Is.True);
            module.TickGame(0.2f, 0f);
            Assert.That(module.TryGetFirstItemPosition(out Vector2 after), Is.True);
            if (expectHorizontalTravel)
            {
                Assert.That(after.x, Is.GreaterThan(before.x));
                Assert.That(Mathf.Abs(after.y - before.y), Is.LessThan(0.01f));
            }
            else
            {
                Assert.That(after.y, Is.LessThan(before.y));
                Assert.That(Mathf.Abs(after.x - before.x), Is.LessThan(0.01f));
            }
        }

        [Test]
        public void Catch_ObjectSpeedMultiplierScalesItemTravel()
        {
            float baseline = CatchTravelOver(0.2f, null);
            DifficultyDefinition fast = ScriptableObject.CreateInstance<DifficultyDefinition>();
            cleanup.Add(fast);
            fast.ConfigurePace(2f, 1f);

            Assert.That(baseline, Is.GreaterThan(1f));
            Assert.That(CatchTravelOver(0.2f, fast), Is.EqualTo(baseline * 2f).Within(0.01f));
        }

        private float CatchTravelOver(float seconds, DifficultyDefinition difficulty)
        {
            CatchMinigameModule module = CreateCatchModule(false, out _, null, difficulty);
            module.StartGame();
            module.TickGame(0.41f, 0f);
            Assert.That(module.TryGetFirstItemPosition(out Vector2 before), Is.True);
            module.TickGame(seconds, 0f);
            Assert.That(module.TryGetFirstItemPosition(out Vector2 after), Is.True);
            return before.y - after.y;
        }

        [Test]
        public void CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants()
        {
            Assert.That(AssetDatabase.FindAssets("t:DifficultyDefinition", new[] { DifficultyFolder }), Has.Length.EqualTo(6));
            Assert.That(AssetDatabase.FindAssets("t:MinigameDefinition", new[] { MinigameFolder }), Has.Length.EqualTo(11));
            Assert.That(LoadVariants(), Has.Length.EqualTo(30));
            // The vector sprites kept after the sprite cleanup; the PNG art (bird, airplane, clouds, ...) adds more.
            Assert.That(AssetDatabase.FindAssets("t:Sprite", new[] { SpriteFolder }).Length, Is.GreaterThanOrEqualTo(52));
            string[] scenePaths =
            {
                GameController.BootScenePath,
                GameController.TitleScenePath,
                GameController.GuideScenePath,
                GameController.SettingScenePath,
                GameController.GameScenePath
            };
            Assert.That(AssetDatabase.FindAssets("t:Scene", new[] { "Assets/01.Scenes" }), Has.Length.EqualTo(scenePaths.Length));
            Assert.That(scenePaths.All(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null), Is.True);
            Assert.That(EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path), Is.EqualTo(scenePaths),
                "BootScene must be first; the content scenes are loaded by path at runtime.");
            GameSpriteLibrary spriteLibrary = AssetDatabase.LoadAssetAtPath<GameSpriteLibrary>(SpriteLibraryPath);
            // The shoot player/projectile/target and the shoot/jump hit pictures were deleted as unused (956927c): shoot and
            // jump draw from their own stage prefabs now, so the library no longer points at them.
            Assert.That(spriteLibrary.AssignedSpriteCount, Is.EqualTo(8));
            Assert.That(spriteLibrary.AssignedStateSpriteCount, Is.EqualTo(19));
            Assert.That(spriteLibrary.ArcheryBows, Has.Length.EqualTo(4));
            Assert.That(spriteLibrary.EnterPlayers, Has.Length.EqualTo(3));
            Assert.That(spriteLibrary.EnterTargets, Has.Length.EqualTo(5));
            Assert.That(spriteLibrary.LaneBackground, Is.Not.Null);
            Assert.That(spriteLibrary.LanePlayer, Is.Not.Null);
            Assert.That(spriteLibrary.LanePlayerHit, Is.Not.Null);
            CatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<CatalogDefinition>("Assets/07.Datas/Catalog/Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.PageCount, Is.EqualTo(CatalogDefinition.RequiredPageCount));
            Assert.That(catalog.GetDescription(1), Does.Contain("{ACTION_KEYS}"));

            Scene scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            try
            {
                GameController controller = scene.GetRootGameObjects().Single(value => value.name == "MultitaskCore").GetComponent<GameController>();
                Assert.That(controller.AvailableDefinitions.Count, Is.EqualTo(30));
                Assert.That(controller.Difficulties.Count, Is.EqualTo(6));
                Assert.That(controller.Catalog, Is.EqualTo(catalog));
                Assert.That(controller.ThemePalette, Is.Not.Null);
                Assert.That(controller.ThemePalette, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<MinigameThemePalette>("Assets/07.Datas/Visuals/MinigameThemePalette.asset")));
                Assert.That(controller.RandomizedSession, Is.True);
                Assert.That(controller.UseFixedSeedForTesting, Is.False);
                Assert.That(controller.GetComponent<GameSettingsService>(), Is.Not.Null);
                GameAudioService audio = controller.GetComponent<GameAudioService>();
                Assert.That(audio.AssignedMusicCount, Is.EqualTo(7));
                Assert.That(audio.AssignedSharedEffectCount, Is.EqualTo(7), "Session result, menu, warning and bind-fail sounds.");
                Assert.That(audio.TimerWarningClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/Session/timer-warning.wav")));
                Assert.That(audio.BindFailClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/UI/bind-fail.wav")));
                Assert.That(audio.StageClearClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/Session/session-clear.mp3")));
                Assert.That(audio.ScreenTransitionClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/UI/screen-transition.mp3")));
                Assert.That(audio.ArcheryMissClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/M_Archery/archeryMissClip.wav")));
                Assert.That(audio.CatchMissClip, Is.EqualTo(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/06.Sounds/M_Catch/catchMissClip.wav")));
                // Last, so a checkout without the LFS audio still runs every other check above.
                Assert.That(audio.FlightFlapClip, Is.Not.Null);
                Assert.That(audio.FlightPlaneClip, Is.Not.Null);
                Assert.That(audio.FlightHitClip, Is.Not.Null);
                Assert.That(audio.FruitSpawnClip, Is.Not.Null);
                Assert.That(audio.FruitCatchClip, Is.Not.Null);
                Assert.That(audio.ArcheryChargeClip, Is.Not.Null);
                Assert.That(audio.ArcheryReleaseClip, Is.Not.Null);
                Assert.That(audio.ArcheryHitClip, Is.Not.Null);
                Assert.That(audio.ArcheryBullseyeClip, Is.Not.Null);
                Assert.That(audio.ArcheryRespawnClip, Is.Not.Null);
                Assert.That(audio.BalanceRollClip, Is.Not.Null);
                Assert.That(audio.BalanceFallClip, Is.Not.Null);
                Assert.That(audio.BalanceRespawnClip, Is.Not.Null);
                Assert.That(audio.BalanceStableClip, Is.Not.Null);
                Assert.That(audio.ShootCannonClip, Is.Not.Null);
                Assert.That(audio.ShootWarningClip, Is.Not.Null);
                Assert.That(audio.ShootMeteorBreakClips.Count, Is.EqualTo(4), "Four break variants.");
                Assert.That(audio.ShootMeteorBreakClips.All(clip => clip != null), Is.True);
                Assert.That(audio.ShootTurretHitClip, Is.Not.Null);
                Assert.That(audio.ShootGroundImpactClip, Is.Not.Null);
                Assert.That(audio.ShootTurretDeployClip, Is.Not.Null);
                Assert.That(audio.ShootMeteorWhooshClip, Is.Not.Null);
                Assert.That(audio.JumpTakeoffClip, Is.Not.Null);
                Assert.That(audio.JumpLandClip, Is.Not.Null);
                Assert.That(audio.JumpHurdleHitClip, Is.Not.Null);
                Assert.That(audio.JumpCoinClip, Is.Not.Null);
                Assert.That(audio.GridMoveClip, Is.Not.Null);
                Assert.That(audio.GridFinWarningClip, Is.Not.Null);
                Assert.That(audio.GridNearMissClip, Is.Not.Null);
                Assert.That(audio.GridHitClip, Is.Not.Null);
                Assert.That(audio.LaneMoveClip, Is.Not.Null);
                Assert.That(audio.LaneArrowWarningClip, Is.Not.Null);
                Assert.That(audio.LaneNearMissClip, Is.Not.Null);
                Assert.That(audio.LaneHitClip, Is.Not.Null);
                Assert.That(audio.LaneArrowStickClip, Is.Not.Null);
                Assert.That(audio.EnterSpotlightOnClip, Is.Not.Null);
                Assert.That(audio.EnterApplauseClip, Is.Not.Null);
                Assert.That(audio.EnterLightsOutClip, Is.Not.Null);
                Assert.That(audio.EnterFlickerClip, Is.Not.Null);
                Assert.That(audio.DodgeCarHornClip, Is.Not.Null);
                Assert.That(audio.DodgeTruckHornClip, Is.Not.Null);
                Assert.That(audio.DodgeNearMissClip, Is.Not.Null);
                Assert.That(audio.DodgeHitClip, Is.Not.Null);
                // 7 music + 7 shared effects, then each game's own: archery (6), balance (4), catch (3), campfire (6),
                // dodge road (4), enter spotlight (4), flight (3), grid pool (4), jump (4), lane castle (5), shoot (10).
                Assert.That(AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }), Has.Length.EqualTo(14 + 53));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Every sound file under 06.Sounds is played by something, and everything the audio service points at exists.</summary>
        [Test]
        public void Sounds_EveryFileIsUsedByTheAudioServiceAndNothingPointsAtAMissingFile()
        {
            Scene scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            try
            {
                GameAudioService audio = scene.GetRootGameObjects().Single(value => value.name == "MultitaskCore").GetComponent<GameAudioService>();
                var used = new HashSet<string>();
                var emptyFields = new List<string>();
                foreach (FieldInfo field in typeof(GameAudioService).GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (field.FieldType == typeof(AudioClip))
                    {
                        var clip = (AudioClip)field.GetValue(audio);
                        if (clip == null) emptyFields.Add(field.Name);
                        else used.Add(AssetDatabase.GetAssetPath(clip));
                    }
                    else if (field.FieldType == typeof(AudioClip[]))
                    {
                        var clips = (AudioClip[])field.GetValue(audio);
                        if (clips == null || clips.Length == 0 || clips.Any(clip => clip == null)) emptyFields.Add(field.Name);
                        else foreach (AudioClip clip in clips) used.Add(AssetDatabase.GetAssetPath(clip));
                    }
                }

                Assert.That(emptyFields, Is.Empty, "A sound slot of the audio service has no file: " + string.Join(", ", emptyFields));
                var files = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
                Assert.That(files.Where(path => !used.Contains(path)), Is.Empty, "Sound files nothing plays.");
                Assert.That(used.Where(path => !files.Contains(path)), Is.Empty, "Sound slots pointing outside 06.Sounds.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Folders are BGM, UI, Session or M_&lt;Game&gt;. Inside M_ folders a file is &lt;game&gt;&lt;Name&gt;Clip(&lt;n&gt;) in camelCase and starts
        /// with its folder's game; everywhere else it is lower-case kebab-case.
        /// </summary>
        [Test]
        public void Sounds_FoldersAndFileNamesFollowTheConvention()
        {
            string[] games = { "Archery", "Balance", "Catch", "ClickGauge", "Dodge", "EnterTarget", "Flight", "GridDodge", "Jump", "LaneDodge", "Shoot" };
            string[] prefixes = { "archery", "balance", "catch", "click", "dodge", "enter", "flight", "grid", "jump", "lane", "shoot" };
            var kebab = new System.Text.RegularExpressions.Regex("^[a-z0-9]+(-[a-z0-9]+)*$");
            var camel = new System.Text.RegularExpressions.Regex("^[a-z][A-Za-z]*Clip[0-9]?$");

            Assert.That(Directory.GetDirectories(AudioFolder).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal),
                Is.EqualTo(new[] { "BGM", "Session", "UI" }.Concat(games.Select(game => "M_" + game)).OrderBy(name => name, StringComparer.Ordinal)),
                "06.Sounds holds BGM, Session, UI and one M_<Game> folder per game, nothing else.");

            foreach (string path in Directory.GetFiles(AudioFolder, "*", SearchOption.AllDirectories).Where(file => !file.EndsWith(".meta", StringComparison.Ordinal)))
            {
                string folder = Path.GetFileName(Path.GetDirectoryName(path));
                string name = Path.GetFileNameWithoutExtension(path);
                if (folder.StartsWith("M_", StringComparison.Ordinal))
                {
                    Assert.That(camel.IsMatch(name), Is.True, $"{path}: a game sound is <game><Name>Clip in camelCase.");
                    int game = Array.IndexOf(games, folder.Substring(2));
                    Assert.That(name.StartsWith(prefixes[game], StringComparison.Ordinal), Is.True, $"{path}: starts with '{prefixes[game]}'.");
                }
                else
                {
                    Assert.That(kebab.IsMatch(name), Is.True, $"{path}: shared sounds are lower-case kebab-case.");
                }
            }
        }

        [Test]
        public void RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy()
        {
            string[] svgPaths = Directory.GetFiles(SpriteFolder, "*.svg", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.That(svgPaths, Has.Length.EqualTo(71), "Vector pictures kept after the 2026-11-13 sprite cleanup plus the four campfire pictures, the five grid pool pictures, the six lane castle pictures, the five enter stage pictures and the six dodge road pictures; PNG art is not counted.");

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

            const string requiredText = "게임 시작 도감 설정 난이도 선택 준비 성공 받기 쏘기 균형 점프 양궁 날기 들어가기 피하기 오른쪽 시프트 플레이 클리어 이전 난이도를 클리어하세요 최종 계정 코드 복사 붙여넣기 적용 불러왔습니다 올바르지 않습니다 동작 키를 누르세요 그 키는 쓸 수 없습니다 bluepixel 로그인하지 않음 로그아웃 이메일 비밀번호 클라우드에 연결하지 못했습니다";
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
