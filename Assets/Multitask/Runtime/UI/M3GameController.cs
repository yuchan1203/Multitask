using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Session;
using UnityEngine;

namespace Multitask.UI
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MultitaskBootstrap), typeof(GameAudioService), typeof(GameSettingsService))]
    public sealed class M3GameController : MonoBehaviour
    {
        private const int DefaultSessionSeed = 1;

        [SerializeField] private DifficultyDefinition[] difficultyDefinitions = Array.Empty<DifficultyDefinition>();
        [SerializeField] private MinigameDefinition[] verticalSliceDefinitions = Array.Empty<MinigameDefinition>();
        [SerializeField] private Sprite dodgePlayerSprite;
        [SerializeField] private Sprite dodgeProjectileSprite;
        [SerializeField] private Sprite dodgeHeavySprite;
        [SerializeField] private Sprite clickButtonSprite;
        [SerializeField] private Sprite laneBoardSprite;
        [SerializeField] private Sprite laneHazardSprite;
        [SerializeField] private Sprite gridPlayerSprite;
        [SerializeField] private Sprite gridHazardSprite;
        [SerializeField] private Sprite flightPlayerSprite;
        [SerializeField] private Sprite flightObstacleSprite;
        [SerializeField] private Sprite jumpPlayerSprite;
        [SerializeField] private Sprite jumpObstacleSprite;
        [SerializeField] private string milestoneLabel = "ORIGINAL PRESERVATION PORT";
        [SerializeField] private int implementedFamilyCount = 11;
        [SerializeField] private MinigameDefinition[] availableDefinitions = Array.Empty<MinigameDefinition>();
        [SerializeField] private Phase2SpriteLibrary phase2SpriteLibrary;
        [SerializeField] private bool randomizedSession;
        [SerializeField] private int initialSeed = DefaultSessionSeed;

        private readonly List<IMinigameModule> modules = new(RunSession.RequiredSlotCount);
        private readonly CombinationGenerator combinationGenerator = new();
        private MultitaskBootstrap bootstrap;
        private GameAudioService audioService;
        private GameSettingsService settingsService;
        private MinigameModuleRegistry moduleRegistry;
        private MinigameModuleFactory moduleFactory;
        private GameUiPresenter uiPresenter;
        private SessionHudPresenter hudPresenter;
        private CatalogPresenter catalogPresenter;
        private SessionFlowController sessionFlow;
        private bool finalUnlocked;
        private MinigameDefinition[] activeDefinitions = Array.Empty<MinigameDefinition>();
        private int currentSeed;

        public M3UiView View { get; private set; }
        public MultitaskBootstrap Bootstrap => bootstrap;
        public IReadOnlyList<IMinigameModule> Modules => modules;
        public IReadOnlyList<DifficultyDefinition> Difficulties => difficultyDefinitions;
        public IReadOnlyList<MinigameDefinition> VerticalSliceDefinitions => verticalSliceDefinitions;
        public int ActiveGameCount => bootstrap?.Session?.ActiveGameCount ?? 0;
        public bool WaitingForStageStart => bootstrap?.Session?.Phase == RunPhase.StageIntroduction;
        public int ImportedSourceSpriteCount => new[] { dodgePlayerSprite, dodgeProjectileSprite, dodgeHeavySprite, clickButtonSprite }.Count(sprite => sprite != null);
        public int ImportedMovementSpriteCount => new[] { laneBoardSprite, laneHazardSprite, gridPlayerSprite, gridHazardSprite,
            flightPlayerSprite, flightObstacleSprite, jumpPlayerSprite, jumpObstacleSprite }.Count(sprite => sprite != null);
        public string MilestoneLabel => milestoneLabel;
        public IReadOnlyList<MinigameDefinition> ActiveDefinitions => activeDefinitions;
        public IReadOnlyList<MinigameDefinition> AvailableDefinitions => availableDefinitions;
        public int CurrentSeed => currentSeed;
        public bool RandomizedSession => randomizedSession;
        public Phase2SpriteLibrary Phase2Sprites => phase2SpriteLibrary;

        private void Awake()
        {
            bootstrap = GetComponent<MultitaskBootstrap>();
            audioService = GetComponent<GameAudioService>();
            settingsService = GetComponent<GameSettingsService>();
            audioService.Bind(bootstrap);
            currentSeed = initialSeed;
            activeDefinitions = randomizedSession
                ? combinationGenerator.Generate(availableDefinitions, currentSeed)
                : verticalSliceDefinitions.ToArray();
            View = M3UiFactory.Create(transform, milestoneLabel, implementedFamilyCount, randomizedSession);
            moduleFactory = new MinigameModuleFactory(
                phase2SpriteLibrary,
                audioService,
                dodgePlayerSprite,
                dodgeProjectileSprite,
                dodgeHeavySprite,
                clickButtonSprite,
                laneBoardSprite,
                laneHazardSprite,
                gridPlayerSprite,
                gridHazardSprite,
                flightPlayerSprite,
                flightObstacleSprite,
                jumpPlayerSprite,
                jumpObstacleSprite);
            ConfigureModuleRegistry();
            uiPresenter = new GameUiPresenter(View, settingsService);
            hudPresenter = new SessionHudPresenter(View, bootstrap, () => WaitingForStageStart);
            catalogPresenter = new CatalogPresenter(View, bootstrap, audioService, uiPresenter, randomizedSession);
            sessionFlow = new SessionFlowController(
                bootstrap,
                audioService,
                View,
                uiPresenter,
                hudPresenter,
                difficultyDefinitions,
                () => activeDefinitions,
                () => modules,
                () => currentSeed,
                seed => currentSeed = seed,
                () => randomizedSession,
                () => WaitingForStageStart,
                RebuildModules,
                () => activeDefinitions = combinationGenerator.Generate(availableDefinitions, currentSeed));
            BuildModules();
            uiPresenter.BindUi(this, audioService);
            bootstrap.AppFlow.StateChanged += sessionFlow.HandleStateChanged;
            uiPresenter.SetDifficultyLabels(difficultyDefinitions, finalUnlocked);
            uiPresenter.CaptureAndApplyVisualSettings();
            uiPresenter.ShowOnly(View.IntroScreen);
        }

        private void Start()
        {
            if (bootstrap.AppFlow.CurrentState == AppFlowState.Boot)
            {
                bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Intro);
            }
        }

        private void Update()
        {
            sessionFlow.HandleKeyboardShortcuts(CompleteIntro, BackFromDifficulty, CloseCatalog, CloseSettings);
            sessionFlow.UpdateStageFlow();
            hudPresenter.UpdateHud();
        }

        private void OnDestroy()
        {
            if (bootstrap?.AppFlow != null && sessionFlow != null)
            {
                bootstrap.AppFlow.StateChanged -= sessionFlow.HandleStateChanged;
            }
        }

        public void CompleteIntro()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        public void OpenDifficultySelect()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.DifficultySelect);
            View.UnlockPanel.SetActive(false);
            uiPresenter.ShowOnly(View.DifficultyScreen);
        }

        public void BackFromDifficulty()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        public void OpenCatalog() => catalogPresenter.Open();
        public void CloseCatalog() => catalogPresenter.Close();
        public void PreviousCatalogPage() => catalogPresenter.PreviousPage();
        public void NextCatalogPage() => catalogPresenter.NextPage();

        public void OpenSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu || View.SettingsScreen == null) return;
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Settings);
            uiPresenter.RefreshSettingsUi();
            uiPresenter.ShowOnly(View.SettingsScreen);
        }

        public void CloseSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings) return;
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        public void DecreaseVolume()
        {
            settingsService.SetEffectsVolume(settingsService.EffectsVolume - 0.1f);
            uiPresenter.RefreshSettingsUi();
        }

        public void IncreaseVolume()
        {
            settingsService.SetEffectsVolume(settingsService.EffectsVolume + 0.1f);
            uiPresenter.RefreshSettingsUi();
        }

        public void ToggleEffects()
        {
            settingsService.ToggleEffects();
            uiPresenter.RefreshSettingsUi();
        }

        public void ToggleHighContrast()
        {
            settingsService.ToggleHighContrast();
            uiPresenter.CaptureAndApplyVisualSettings();
            uiPresenter.RefreshSettingsUi();
        }

        public void ToggleFullscreen()
        {
            settingsService.ToggleFullscreen();
            uiPresenter.RefreshSettingsUi();
        }

        public void CycleResolution()
        {
            settingsService.CycleResolution();
            uiPresenter.RefreshSettingsUi();
        }

        public void SelectDifficulty(int index)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect ||
                index < 0 || index >= difficultyDefinitions.Length)
            {
                return;
            }

            DifficultyDefinition difficulty = difficultyDefinitions[index];
            if (difficulty.Hidden && !finalUnlocked)
            {
                View.UnlockInput.text = string.Empty;
                View.UnlockFeedback.text = string.Empty;
                View.UnlockPanel.SetActive(true);
                View.UnlockInput.ActivateInputField();
                return;
            }

            sessionFlow.BeginSession(difficulty);
        }

        public void SubmitFinalUnlock()
        {
            DifficultyDefinition hiddenDifficulty = Array.Find(difficultyDefinitions, definition => definition != null && definition.Hidden);
            if (hiddenDifficulty == null || View.UnlockInput.text != hiddenDifficulty.LegacyUnlockCode)
            {
                View.UnlockFeedback.text = "코드가 일치하지 않습니다";
                return;
            }

            finalUnlocked = true;
            View.UnlockPanel.SetActive(false);
            uiPresenter.SetDifficultyLabels(difficultyDefinitions, finalUnlocked);
            sessionFlow.BeginSession(hiddenDifficulty);
        }

        public void CancelFinalUnlock()
        {
            View.UnlockPanel.SetActive(false);
        }

        public void StartCurrentStage() => sessionFlow.StartCurrentStage();
        public void PrepareNextStageIntroduction() => sessionFlow.PrepareNextStageIntroduction();
        public void Retry() => sessionFlow.Retry();
        public void NewCombination() => sessionFlow.NewCombination();

        public void ReturnToMainMenu()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state == AppFlowState.DifficultySelect)
            {
                BackFromDifficulty();
                return;
            }
            if (state == AppFlowState.Catalog)
            {
                CloseCatalog();
                return;
            }
            if (state == AppFlowState.Settings)
            {
                CloseSettings();
                return;
            }
            if (state == AppFlowState.MainMenu)
            {
                uiPresenter.ShowOnly(View.MainMenuScreen);
                return;
            }
            if (state == AppFlowState.Intro)
            {
                CompleteIntro();
                return;
            }

            bootstrap.ReturnToMainMenu();
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        private void ConfigureModuleRegistry()
        {
            moduleRegistry = new MinigameModuleRegistry();
            foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
            {
                if (kind != MinigameModuleKind.Unknown) moduleRegistry.Register(kind, moduleFactory.Create);
            }
        }

        private void RebuildModules()
        {
            foreach (RectTransform area in View.SlotAreas)
            {
                foreach (MinigameModuleBase module in area.GetComponents<MinigameModuleBase>()) Destroy(module);
                for (int child = area.childCount - 1; child >= 0; child--) Destroy(area.GetChild(child).gameObject);
            }
            modules.Clear();
            BuildModules();
        }

        private void BuildModules()
        {
            modules.Clear();
            if (activeDefinitions.Length != RunSession.RequiredSlotCount)
            {
                Debug.LogError($"[MultitaskGameController] Expected four definitions, found {activeDefinitions.Length}.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                RectTransform area = View.SlotAreas[index];
                MinigameDefinition definition = activeDefinitions[index];
                View.SlotTitles[index].text = RuntimeFontProvider.FormatForDisplay(definition.DisplayName);
                modules.Add(moduleRegistry.Create(index, area, definition));
            }
            uiPresenter.RefreshCombinationUi(activeDefinitions, randomizedSession);
            uiPresenter.CaptureAndApplyVisualSettings();
        }
    }
}
