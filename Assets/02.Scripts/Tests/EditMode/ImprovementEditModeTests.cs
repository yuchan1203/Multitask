using System.Collections.Generic;
using Multitask.Data;
using Multitask.Events;
using Multitask.Pooling;
using Multitask.Progress;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class ImprovementEditModeTests
    {
        private readonly List<Object> cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in cleanup)
            {
                if (item != null) Object.DestroyImmediate(item);
            }
            cleanup.Clear();
            ActionKeyMap.ResetToDefaults();
        }

        [Test]
        public void Pool_ReleaseTemplatesUnder_DropsBucketsForRebuiltSlots()
        {
            var host = Track(new GameObject("PoolHost"));
            PoolService pool = host.AddComponent<PoolService>();
            var slot = Track(new GameObject("SlotArea"));

            for (int rebuild = 0; rebuild < 20; rebuild++)
            {
                var template = new GameObject($"Template{rebuild}");
                template.transform.SetParent(slot.transform, false);
                GameObject first = pool.Rent(template, slot.transform);
                GameObject second = pool.Rent(template, slot.transform);
                pool.Return(first);

                Assert.That(pool.ReleaseTemplatesUnder(slot.transform), Is.EqualTo(1));
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(template);
            }

            Assert.That(pool.TemplateCount, Is.EqualTo(0));
            Assert.That(pool.TrackedInstanceCount, Is.EqualTo(0));
            Assert.That(host.transform.Find("PoolRoot").childCount, Is.EqualTo(0));
        }

        [Test]
        public void Pool_ReleaseTemplatesUnder_KeepsOtherSlots()
        {
            var host = Track(new GameObject("PoolHost"));
            PoolService pool = host.AddComponent<PoolService>();
            var slotA = Track(new GameObject("SlotA"));
            var slotB = Track(new GameObject("SlotB"));
            var templateA = new GameObject("TemplateA");
            templateA.transform.SetParent(slotA.transform, false);
            var templateB = new GameObject("TemplateB");
            templateB.transform.SetParent(slotB.transform, false);
            pool.Return(pool.Rent(templateA));
            pool.Return(pool.Rent(templateB));

            pool.ReleaseTemplatesUnder(slotA.transform);

            Assert.That(pool.TemplateCount, Is.EqualTo(1));
            Assert.That(pool.TrackedInstanceCount, Is.EqualTo(1));
        }

        [Test]
        public void HighContrast_KeepsNavyAccentDarkAndDefaultFillBright()
        {
            Color accent = Hex(0x3A, 0x4D, 0x78);
            Color fill = Hex(0x58, 0xE1, 0xFF);

            Color accentHigh = GameUiPresenter.HighContrastColor(accent, isText: false);
            Color fillHigh = GameUiPresenter.HighContrastColor(fill, isText: false);

            Assert.That(accentHigh.grayscale, Is.LessThan(accent.grayscale));
            Assert.That(fillHigh.grayscale, Is.GreaterThanOrEqualTo(fill.grayscale));
            Assert.That(fillHigh.grayscale - accentHigh.grayscale, Is.GreaterThan(0.5f),
                "High contrast must keep the accent button clearly apart from the default fill.");
        }

        [Test]
        public void RunSession_SurvivedSecondsSumsStagesAndStopsAtStageEnd()
        {
            var bus = new GameEventBus();
            var session = new RunSession(bus);
            DifficultyDefinition difficulty = Track(ScriptableObject.CreateInstance<DifficultyDefinition>());
            difficulty.Configure(1, "Test", 10f, 30f);
            session.Configure(difficulty, CreateDefinitions());

            session.BeginStageIntroduction();
            session.StartNextStage();
            session.Tick(4f);
            session.Tick(100f);
            Assert.That(session.SurvivedSeconds, Is.EqualTo(RunSession.FirstStageSeconds).Within(0.001f));

            session.BeginStageIntroduction();
            session.StartNextStage();
            session.Tick(2.5f);
            Assert.That(session.SurvivedSeconds, Is.EqualTo(RunSession.FirstStageSeconds + 2.5f).Within(0.001f));

            session.Reset();
            Assert.That(session.SurvivedSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void PlayerAccountStore_RecordSurvivalKeepsOnlyTheBest()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();

            Assert.That(store.RecordSurvival(2, 12.5f), Is.True);
            Assert.That(store.RecordSurvival(2, 8f), Is.False);
            Assert.That(store.RecordSurvival(2, 30f), Is.True);
            Assert.That(store.BestSeconds(2), Is.EqualTo(30f));
            Assert.That(store.BestSeconds(1), Is.EqualTo(0f));
            Assert.That(store.State.IsCloudDefault(), Is.False);
        }

        [Test]
        public void BestSeconds_IsOptionalInOldSavesAndSurvivesAccountCode()
        {
            const string legacyJson = "{\"v\":1,\"difficulties\":[{\"sourceId\":1,\"plays\":3,\"clears\":1}]}";
            PlayerAccountState legacy = PlayerAccountStore.Parse(legacyJson);
            Assert.That(legacy.Get(1).plays, Is.EqualTo(3));
            Assert.That(legacy.Get(1).bestSeconds, Is.EqualTo(0f));

            PlayerAccountState state = PlayerAccountState.CreateDefault();
            state.Get(4).bestSeconds = 77.25f;
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(state), out PlayerAccountState decoded, out _), Is.True);
            Assert.That(decoded.Get(4).bestSeconds, Is.EqualTo(77.25f));

            state.Get(5).bestSeconds = float.NaN;
            state.Get(6).bestSeconds = -3f;
            state.EnsureDifficultySlots();
            Assert.That(state.Get(5).bestSeconds, Is.EqualTo(0f));
            Assert.That(state.Get(6).bestSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void DifficultyPace_DefaultsToOriginalSpeedAndClamps()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:DifficultyDefinition", new[] { "Assets/07.Datas/Difficulties" }))
            {
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<DifficultyDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(asset.ObjectSpeedMultiplier, Is.EqualTo(1f), asset.name);
                Assert.That(asset.SpawnIntervalMultiplier, Is.EqualTo(1f), asset.name);
            }

            DifficultyDefinition difficulty = Track(ScriptableObject.CreateInstance<DifficultyDefinition>());
            Assert.That(difficulty.ObjectSpeedMultiplier, Is.EqualTo(1f));
            difficulty.ConfigurePace(9f, 0.01f);
            Assert.That(difficulty.ObjectSpeedMultiplier, Is.EqualTo(DifficultyDefinition.MaximumMultiplier));
            Assert.That(difficulty.SpawnIntervalMultiplier, Is.EqualTo(DifficultyDefinition.MinimumMultiplier));
        }

        [Test]
        public void Intro_EscSkipsAnytimeOtherInputOnlyAfterTheVideo()
        {
            Assert.That(IntroVideoPlayer.ShouldLeave(finished: false, escapePressed: true, otherInputPressed: false), Is.True);
            Assert.That(IntroVideoPlayer.ShouldLeave(finished: false, escapePressed: false, otherInputPressed: true), Is.False);
            Assert.That(IntroVideoPlayer.ShouldLeave(finished: true, escapePressed: false, otherInputPressed: true), Is.True);
            Assert.That(IntroVideoPlayer.ShouldLeave(finished: true, escapePressed: false, otherInputPressed: false), Is.False);
        }

        [Test]
        public void IntroVideo_IsARealH264FileInStreamingAssets()
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, IntroVideoPlayer.RelativePath);
            Assert.That(System.IO.File.Exists(path), Is.True, path);
            byte[] head = new byte[12];
            using (var stream = System.IO.File.OpenRead(path))
            {
                Assert.That(stream.Length, Is.GreaterThan(10_000), "Looks like a Git LFS pointer, not the video.");
                stream.Read(head, 0, head.Length);
            }

            Assert.That(System.Text.Encoding.ASCII.GetString(head, 4, 4), Is.EqualTo("ftyp"), "Expected an MP4 container.");
        }

        [Test]
        public void ResultPresentation_FailureSummaryShowsRunAndRecord()
        {
            Assert.That(ResultPresentation.FailureSummary(23.44f, 3, 40f, newBest: false),
                Is.EqualTo("버틴 시간 23.4초 · 게임 3/4\n최고 40.0초"));
            Assert.That(ResultPresentation.FailureSummary(41f, 4, 41f, newBest: true), Does.Contain("새 기록!"));
        }

        private List<MinigameDefinition> CreateDefinitions()
        {
            var definitions = new List<MinigameDefinition>();
            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                MinigameDefinition definition = Track(ScriptableObject.CreateInstance<MinigameDefinition>());
                definition.Configure($"test-{index}", $"Test {index}");
                definitions.Add(definition);
            }
            return definitions;
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

        private T Track<T>(T item) where T : Object
        {
            cleanup.Add(item);
            return item;
        }
    }
}
