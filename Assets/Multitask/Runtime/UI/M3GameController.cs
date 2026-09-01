using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Cloud;
using Multitask.Feedback;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
        [Tooltip("When enabled, Initial Seed is used for reproducible play/tests. Product builds leave this off so start and retry roll a random seed.")]
        [SerializeField] private bool useFixedSeedForTesting;
        [SerializeField] private int initialSeed = DefaultSessionSeed;
        [SerializeField] private CatalogDefinition catalog;
        [SerializeField] private MinigameThemePalette themePalette;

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
        private PlayerAccountStore accountStore;
        private CloudSyncService cloudSync;
        private MinigameDefinition[] activeDefinitions = Array.Empty<MinigameDefinition>();
        private int currentSeed;
        private int actionBindSlot;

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
        public bool UseFixedSeedForTesting => useFixedSeedForTesting;
        public CatalogDefinition Catalog => catalog;
        public MinigameThemePalette ThemePalette => themePalette;
        public Phase2SpriteLibrary Phase2Sprites => phase2SpriteLibrary;
        public PlayerAccountStore AccountStore => accountStore;

        private void Awake()
        {
            MinigameThemeColors.Bind(themePalette);
            bootstrap = GetComponent<MultitaskBootstrap>();
            audioService = GetComponent<GameAudioService>();
            settingsService = GetComponent<GameSettingsService>();
            accountStore = PlayerAccountStore.LoadPersistent();
            audioService.Bind(bootstrap);
            currentSeed = ResolveSeedForBoot();
            ResolveActiveDefinitions();
            View = M3UiFactory.Create(transform, milestoneLabel, implementedFamilyCount, randomizedSession);
            RegisterSlotDamageFlashBridge();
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
            uiPresenter = new GameUiPresenter(View, settingsService, accountStore);
            cloudSync = GetComponent<CloudSyncService>();
            if (cloudSync == null)
            {
                cloudSync = gameObject.AddComponent<CloudSyncService>();
            }

            cloudSync.Bind(accountStore, ApplyCloudSettings, HandleCloudFeedback);
            hudPresenter = new SessionHudPresenter(View, bootstrap, () => WaitingForStageStart, () => activeDefinitions);
            catalogPresenter = new CatalogPresenter(View, bootstrap, audioService, uiPresenter, randomizedSession, catalog);
            sessionFlow = new SessionFlowController(
                bootstrap,
                audioService,
                View,
                uiPresenter,
                hudPresenter,
                () => activeDefinitions,
                () => modules,
                () => currentSeed,
                () => randomizedSession,
                () => useFixedSeedForTesting,
                () => WaitingForStageStart,
                PrepareCombinationForSessionStart,
                PrepareCombinationForRetry,
                PrepareCombinationForNewCombination,
                accountStore);
            BuildModules();
            uiPresenter.BindUi(this, audioService);
            bootstrap.AppFlow.StateChanged += sessionFlow.HandleStateChanged;
            uiPresenter.SetDifficultyLabels(difficultyDefinitions);
            uiPresenter.CaptureAndApplyVisualSettings();
            RefreshCloudAccountUi();
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        private void Start()
        {
            if (bootstrap.AppFlow.CurrentState == AppFlowState.Boot)
            {
                bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            }
        }

        private void Update()
        {
            if (PollActionKeyCapture())
            {
                hudPresenter.UpdateHud();
                return;
            }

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

            hudPresenter?.Dispose();
            hudPresenter = null;
            SlotDamageFlashBridge.Clear();
        }

        private void RegisterSlotDamageFlashBridge()
        {
            SlotDamageFlashBridge.Register(FlashDamagedSlot);
        }

        private void FlashDamagedSlot(int slotIndex)
        {
            if (View?.SlotFlashes == null || slotIndex < 0 || slotIndex >= View.SlotFlashes.Length)
            {
                return;
            }

            View.SlotFlashes[slotIndex]?.Trigger();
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
            uiPresenter.SetDifficultyLabels(difficultyDefinitions);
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
            uiPresenter.RefreshActionKeyLabels();
            uiPresenter.SetAccountCodeFeedback(string.Empty);
            RefreshCloudAccountUi();
            uiPresenter.ShowOnly(View.SettingsScreen);
        }

        public void CloseSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings) return;
            CancelActionKeyCapture();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            uiPresenter.ShowOnly(View.MainMenuScreen);
        }

        public void DecreaseVolume()
        {
            bool changed = settingsService.SetEffectsVolume(settingsService.EffectsVolume - 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void IncreaseVolume()
        {
            bool changed = settingsService.SetEffectsVolume(settingsService.EffectsVolume + 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void ToggleEffects()
        {
            settingsService.ToggleEffects();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void ToggleHighContrast()
        {
            settingsService.ToggleHighContrast();
            uiPresenter.CaptureAndApplyVisualSettings();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void ToggleFullscreen()
        {
            settingsService.ToggleFullscreen();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void CycleResolution()
        {
            settingsService.CycleResolution();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void CopyAccountCode()
        {
            if (View.AccountCodeInput == null || accountStore == null)
            {
                return;
            }

            uiPresenter.RefreshSettingsUi();
            string code = View.AccountCodeInput.text;
            if (TrySetClipboard(code))
            {
                uiPresenter.SetAccountCodeFeedback("코드를 복사했습니다");
                return;
            }

            SelectAccountCodeText();
            uiPresenter.SetAccountCodeFeedback("코드를 직접 복사하세요");
        }

        public void PasteAccountCode()
        {
            if (View.AccountCodeInput == null)
            {
                return;
            }

            string clip = TryGetClipboard();
            if (!string.IsNullOrWhiteSpace(clip))
            {
                View.AccountCodeInput.text = clip.Trim();
                uiPresenter.SetAccountCodeFeedback("붙여넣었습니다");
                return;
            }

            View.AccountCodeInput.ActivateInputField();
            uiPresenter.SetAccountCodeFeedback("입력칸에 코드를 붙여넣으세요");
        }

        public void ApplyAccountCode()
        {
            if (View.AccountCodeInput == null || accountStore == null || settingsService == null)
            {
                return;
            }

            if (!AccountCodeCodec.TryDecode(View.AccountCodeInput.text, out PlayerAccountState imported, out AccountCodeError error))
            {
                uiPresenter.SetAccountCodeFeedback(AccountCodeCodec.FeedbackFor(error));
                return;
            }

            accountStore.ReplaceState(imported);
            settingsService.ApplyFrom(imported);
            uiPresenter.CaptureAndApplyVisualSettings();
            uiPresenter.SetDifficultyLabels(difficultyDefinitions);
            RebuildModules();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.RefreshActionKeyLabels();
            uiPresenter.SetAccountCodeFeedback(AccountCodeCodec.FeedbackFor(AccountCodeError.None));
        }

        public void SubmitCloudLogin()
        {
            if (cloudSync == null || View.CloudEmailInput == null)
            {
                return;
            }

            string password = View.CloudPasswordInput != null ? View.CloudPasswordInput.text : string.Empty;
            cloudSync.Login(View.CloudEmailInput.text, password, cloudSync.RememberSession);
            if (View.CloudPasswordInput != null)
            {
                View.CloudPasswordInput.text = string.Empty;
            }
        }

        public void SubmitCloudLogout()
        {
            cloudSync?.Logout();
            RefreshCloudAccountUi();
        }

        public void ToggleCloudRememberSession()
        {
            if (cloudSync == null)
            {
                return;
            }

            cloudSync.SetRememberSession(!cloudSync.RememberSession);
            RefreshCloudAccountUi();
        }

        private void ApplyCloudSettings(PlayerAccountState state)
        {
            if (settingsService == null || state == null)
            {
                return;
            }

            settingsService.ApplyFrom(state);
            uiPresenter?.CaptureAndApplyVisualSettings();
            uiPresenter?.SetDifficultyLabels(difficultyDefinitions);
            RebuildModules();
            uiPresenter?.RefreshSettingsUi();
            uiPresenter?.RefreshActionKeyLabels();
            RefreshCloudAccountUi();
        }

        private void HandleCloudFeedback(string _)
        {
            RefreshCloudAccountUi();
        }

        private void RefreshCloudAccountUi()
        {
            if (uiPresenter == null || cloudSync == null)
            {
                return;
            }

            uiPresenter.SetCloudAccount(
                CloudUserMessages.Status(cloudSync.HasSession, cloudSync.SignedInEmail, cloudSync.LastSyncLabel),
                cloudSync.LastFeedback);
            uiPresenter.SetCloudRememberSession(cloudSync.RememberSession);
        }

        public void BeginBindRightShiftAction() => BeginActionKeyCapture(rightShiftSlot: true);

        public void BeginBindSpaceAction() => BeginActionKeyCapture(rightShiftSlot: false);

        public void SelectDifficulty(int index)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect ||
                index < 0 || index >= difficultyDefinitions.Length)
            {
                return;
            }

            DifficultyDefinition difficulty = difficultyDefinitions[index];
            if (difficulty == null || !IsDifficultyUnlocked(difficulty.SourceId))
            {
                return;
            }

            sessionFlow.BeginSession(difficulty);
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

        /// <summary>
        /// Test-only helper: forces fixed-seed policy after Awake (PlayMode / harness).
        /// </summary>
        public void ConfigureSeedPolicyForTests(bool useFixedSeed, int seed)
        {
            accountStore?.IsolateInMemory();
            uiPresenter?.SetDifficultyLabels(difficultyDefinitions);
            uiPresenter?.RefreshActionKeyLabels();
            useFixedSeedForTesting = useFixedSeed;
            initialSeed = seed;
            currentSeed = seed;
            if (!randomizedSession)
            {
                return;
            }

            activeDefinitions = combinationGenerator.Generate(availableDefinitions, currentSeed);
            RebuildModules();
        }

        private void ConfigureModuleRegistry()
        {
            moduleRegistry = new MinigameModuleRegistry();
            foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
            {
                if (kind != MinigameModuleKind.Unknown) moduleRegistry.Register(kind, moduleFactory.Create);
            }
        }

        private void ResolveActiveDefinitions()
        {
            if (randomizedSession)
            {
                activeDefinitions = combinationGenerator.Generate(availableDefinitions, currentSeed);
            }
            else
            {
                activeDefinitions = verticalSliceDefinitions.ToArray();
            }

            if (CombinationGenerator.IsValid(activeDefinitions))
            {
                return;
            }

            Debug.LogError("[MultitaskGameController] Combination overlapped an input band or family. Regenerating a valid set.");
            currentSeed = CreateRandomSessionSeed();
            activeDefinitions = combinationGenerator.Generate(availableDefinitions, currentSeed);
        }

        private int ResolveSeedForBoot()
        {
            if (!randomizedSession || useFixedSeedForTesting)
            {
                return initialSeed;
            }

            return CreateRandomSessionSeed();
        }

        private void PrepareCombinationForSessionStart()
        {
            if (randomizedSession)
            {
                currentSeed = useFixedSeedForTesting ? initialSeed : CreateRandomSessionSeed();
            }

            ResolveActiveDefinitions();
            RebuildModules();
        }

        private void PrepareCombinationForRetry()
        {
            if (!randomizedSession || useFixedSeedForTesting)
            {
                return;
            }

            currentSeed = CreateRandomSessionSeed();
            ResolveActiveDefinitions();
            RebuildModules();
        }

        private void PrepareCombinationForNewCombination()
        {
            if (!randomizedSession)
            {
                return;
            }

            currentSeed = useFixedSeedForTesting ? currentSeed + 1 : CreateRandomSessionSeed();
            ResolveActiveDefinitions();
            RebuildModules();
        }

        private static int CreateRandomSessionSeed()
        {
            unchecked
            {
                int mixed = Environment.TickCount * 397 ^ Guid.NewGuid().GetHashCode();
                return mixed == int.MinValue ? 1 : mixed;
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
                View.SlotTitles[index].text = RuntimeFontProvider.FormatForDisplay($"게임 {index + 1}");
                modules.Add(moduleRegistry.Create(index, area, definition));
            }
            ApplySlotThemeColors();
            hudPresenter.UpdateSlotTitles();
            uiPresenter.RefreshCombinationUi(activeDefinitions, randomizedSession);
            uiPresenter.CaptureAndApplyVisualSettings();
        }

        private bool IsDifficultyUnlocked(int sourceId)
        {
            return accountStore != null ? accountStore.IsUnlocked(sourceId) : sourceId <= 1;
        }

        private void BeginActionKeyCapture(bool rightShiftSlot)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                return;
            }

            View.AccountCodeInput?.DeactivateInputField();
            actionBindSlot = rightShiftSlot ? 1 : 2;
            uiPresenter.RefreshActionKeyLabels(waitingRightShift: rightShiftSlot, waitingSpace: !rightShiftSlot);
            uiPresenter.SetAccountCodeFeedback(ActionKeyMap.WaitingFeedback);
        }

        private void CancelActionKeyCapture()
        {
            if (actionBindSlot == 0)
            {
                return;
            }

            actionBindSlot = 0;
            uiPresenter.RefreshActionKeyLabels();
        }

        private bool PollActionKeyCapture()
        {
            if (actionBindSlot == 0 || bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                return false;
            }

            if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                CancelActionKeyCapture();
                uiPresenter.SetAccountCodeFeedback(string.Empty);
                return true;
            }

            if (!bootstrap.Input.TryGetPressedKeyThisFrame(out Key key))
            {
                return true;
            }

            bool rightShiftSlot = actionBindSlot == 1;
            if (accountStore.TryBindAction(rightShiftSlot, key, out string error))
            {
                actionBindSlot = 0;
                RebuildModules();
                uiPresenter.RefreshSettingsUi();
                uiPresenter.RefreshActionKeyLabels();
                uiPresenter.SetAccountCodeFeedback("동작 키를 저장했습니다");
                return true;
            }

            audioService.PlayBindFail();
            uiPresenter.RefreshActionKeyLabels(waitingRightShift: rightShiftSlot, waitingSpace: !rightShiftSlot);
            uiPresenter.SetAccountCodeFeedback(error);
            return true;
        }

        private void SelectAccountCodeText()
        {
            if (View.AccountCodeInput == null)
            {
                return;
            }

            View.AccountCodeInput.ActivateInputField();
            View.AccountCodeInput.caretPosition = View.AccountCodeInput.text.Length;
            View.AccountCodeInput.selectionAnchorPosition = 0;
            View.AccountCodeInput.selectionFocusPosition = View.AccountCodeInput.text.Length;
        }

        private static bool TrySetClipboard(string value)
        {
            try
            {
                GUIUtility.systemCopyBuffer = value ?? string.Empty;
                return GUIUtility.systemCopyBuffer == (value ?? string.Empty);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string TryGetClipboard()
        {
            try
            {
                return GUIUtility.systemCopyBuffer ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private void ApplySlotThemeColors()
        {
            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                Color theme = MinigameThemeColors.SlotBackground(activeDefinitions[index].ModuleKind);
                if (View.SlotPanels[index] != null)
                {
                    View.SlotPanels[index].color = theme;
                }

                Image playAreaFill = View.SlotAreas[index] != null
                    ? View.SlotAreas[index].GetComponent<Image>()
                    : null;
                if (playAreaFill != null)
                {
                    playAreaFill.color = theme;
                }

                View.SlotBaseColors[index] = theme;
                if (View.SlotFlashes[index] != null)
                {
                    View.SlotFlashes[index].SetBasePanelColor(theme);
                }
            }
        }
    }
}
