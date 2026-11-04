using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Cloud;
using Multitask.Feedback;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Input;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Multitask.UI
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MultitaskBootstrap), typeof(GameAudioService), typeof(GameSettingsService))]
    public sealed partial class GameController : MonoBehaviour
    {
        private const int DefaultSessionSeed = 1;

        public const string BootScenePath = "Assets/01.Scenes/BootScene.unity";
        public const string TitleScenePath = "Assets/01.Scenes/TitleScene.unity";
        public const string GuideScenePath = "Assets/01.Scenes/GuideScene.unity";
        public const string SettingScenePath = "Assets/01.Scenes/SettingScene.unity";
        public const string GameScenePath = "Assets/01.Scenes/GameScene.unity";

        [SerializeField] private DifficultyDefinition[] difficultyDefinitions = Array.Empty<DifficultyDefinition>();
        [SerializeField] private MinigameDefinition[] fixedDefinitions = Array.Empty<MinigameDefinition>();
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
        [SerializeField] private MinigameDefinition[] availableDefinitions = Array.Empty<MinigameDefinition>();
        [SerializeField] private GameSpriteLibrary spriteLibrary;
        [SerializeField] private bool randomizedSession;
        [Tooltip("When enabled, Initial Seed is used for reproducible play/tests. Product builds leave this off so start and retry roll a random seed.")]
        [SerializeField] private bool useFixedSeedForTesting;
        [SerializeField] private int initialSeed = DefaultSessionSeed;
        [SerializeField] private CatalogDefinition catalog;
        [SerializeField] private MinigameThemePalette themePalette;
        [Tooltip("Minigame view prefabs per family (Assets/07.Datas/Visuals/MinigameViews.asset). Families without one are built from code.")]
        [SerializeField] private MinigameViewSet minigameViews;
        [Tooltip("Cross-fade from the intro video's frame to the main menu (seconds). 0 = cut straight to the menu (the video's last frame is the menu without labels).")]
        [SerializeField, Min(0f)] private float introHandoffSeconds;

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
        private SettingsPresenter settingsPresenter;
        private DifficultyPresenter difficultyPresenter;
        private SessionFlowController sessionFlow;
        private PracticeController practice;
        private IntroVideoPlayer introPlayer;
        private CatalogVideoPlayer catalogVideo;
        private PlayerAccountStore accountStore;
        private CloudSyncService cloudSync;
        private MinigameDefinition[] activeDefinitions = Array.Empty<MinigameDefinition>();
        private int currentSeed;
        private int actionBindSlot;
        private bool modulesNeedRebuild;
        private string loadedContentScene;
        private string loadingContentScene;
        private Action afterContentLoaded;
        private LoadingCover loadingCover;
        private bool introStartRequested;

        public UiView View { get; private set; }
        public MultitaskBootstrap Bootstrap => bootstrap;
        public IReadOnlyList<IMinigameModule> Modules => modules;
        public IReadOnlyList<DifficultyDefinition> Difficulties => difficultyDefinitions;
        public IReadOnlyList<MinigameDefinition> FixedDefinitions => fixedDefinitions;
        public int ActiveGameCount => bootstrap?.Session?.ActiveGameCount ?? 0;
        public bool WaitingForStageStart => bootstrap?.Session?.Phase == RunPhase.StageIntroduction;
        public int ImportedSourceSpriteCount => new[] { dodgePlayerSprite, dodgeProjectileSprite, dodgeHeavySprite, clickButtonSprite }.Count(sprite => sprite != null);
        public int ImportedMovementSpriteCount => new[] { laneBoardSprite, laneHazardSprite, gridPlayerSprite, gridHazardSprite,
            flightPlayerSprite, flightObstacleSprite, jumpPlayerSprite, jumpObstacleSprite }.Count(sprite => sprite != null);
        public IReadOnlyList<MinigameDefinition> ActiveDefinitions => activeDefinitions;
        public IReadOnlyList<MinigameDefinition> AvailableDefinitions => availableDefinitions;
        public int CurrentSeed => currentSeed;
        public bool RandomizedSession => randomizedSession;
        public bool UseFixedSeedForTesting => useFixedSeedForTesting;
        public CatalogDefinition Catalog => catalog;
        public MinigameThemePalette ThemePalette => themePalette;
        public GameSpriteLibrary GameSprites => spriteLibrary;
        public PlayerAccountStore AccountStore => accountStore;
        public bool IsRunInProgress => bootstrap?.AppFlow != null && bootstrap.AppFlow.CurrentState is
            AppFlowState.SessionSetup or AppFlowState.StageIntroduction or AppFlowState.StageRunning;

        private void Awake()
        {
            loadingCover = LoadingCover.Create(transform);
            MinigameThemeColors.Bind(themePalette);
            bootstrap = GetComponent<MultitaskBootstrap>();
            audioService = GetComponent<GameAudioService>();
            settingsService = GetComponent<GameSettingsService>();
            accountStore = PlayerAccountStore.LoadPersistent();
            audioService.Bind(bootstrap);
            currentSeed = ResolveSeedForBoot();
            ResolveActiveDefinitions();
            View = new UiView();
            introPlayer = GetComponent<IntroVideoPlayer>();
            if (introPlayer == null)
            {
                introPlayer = gameObject.AddComponent<IntroVideoPlayer>();
            }

            UiFactory.EnsureEventSystem(transform);
            RegisterSlotDamageFlashBridge();
            moduleFactory = new MinigameModuleFactory(
                spriteLibrary,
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
                jumpObstacleSprite,
                minigameViews);
            ConfigureModuleRegistry();
            uiPresenter = new GameUiPresenter(View, settingsService, accountStore);
            cloudSync = GetComponent<CloudSyncService>();
            if (cloudSync == null)
            {
                cloudSync = gameObject.AddComponent<CloudSyncService>();
            }

            cloudSync.Bind(accountStore, ApplyCloudSettings, HandleCloudFeedback);
            hudPresenter = new SessionHudPresenter(View, bootstrap, () => WaitingForStageStart, () => activeDefinitions);
            catalogVideo = GetComponent<CatalogVideoPlayer>();
            if (catalogVideo == null)
            {
                catalogVideo = gameObject.AddComponent<CatalogVideoPlayer>();
            }

            catalogPresenter = new CatalogPresenter(View, bootstrap, audioService, randomizedSession, catalog, () => availableDefinitions,
                catalogVideo, (screen, after) => ShowScreen(screen, after));
            settingsPresenter = new SettingsPresenter(View);
            difficultyPresenter = new DifficultyPresenter(View, accountStore, () => difficultyDefinitions);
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
            practice = new PracticeController(bootstrap, View, uiPresenter, moduleRegistry, () => availableDefinitions,
                then => ShowScreen(UiScreen.Practice, then), ShowMenuAt);
            bootstrap.AppFlow.StateChanged += sessionFlow.HandleStateChanged;
            // Enter Intro before TitleScene loads: on the web the load can finish before Start() runs.
            if (bootstrap.AppFlow.CurrentState == AppFlowState.Boot)
            {
                bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Intro);
            }

            // Start reading the symbol music while TitleScene loads, so its first play does not stall the intro.
            audioService.PreloadIntroMusic();
            ShowScreen(UiScreen.Intro, BeginIntro);
        }

        public IntroVideoPlayer Intro => introPlayer;

        /// <summary>
        /// Boot intro (SPEC §6.1): the black cover reads LOADING... while the title scene, the video and the symbol music
        /// load or the window has no focus, then PRESS ANY KEY TO START. The video and music start together on that key
        /// or click (so the browser lets the music play), and hand over to the main menu when they end; Esc skips.
        /// </summary>
        private void BeginIntro()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                return;
            }

            if (View.IntroSkipHint != null) View.IntroSkipHint.gameObject.SetActive(false);
            introStartRequested = false;
            audioService.PreloadIntroMusic();
            introPlayer.Prepare(View.IntroVideoImage, audioService.IntroMusicTime, () =>
            {
                HideLoadingCover();
                if (View.IntroSkipHint != null) View.IntroSkipHint.gameObject.SetActive(false);
                CompleteIntro();
            });
        }

        /// <summary>The intro is loaded and the window has focus, so a key or click can start it.</summary>
        public bool IntroCanStart => bootstrap.AppFlow.CurrentState == AppFlowState.Intro && !IsSceneLoading &&
                                     introPlayer.IsReady && audioService.IsIntroMusicReady && Application.isFocused;

        public string LoadingCoverMessage => loadingCover != null ? loadingCover.Message : string.Empty;

        /// <summary>Starts the prepared intro; the cover lifts and the music starts on its first frame.</summary>
        public void StartIntro()
        {
            if (!IntroCanStart)
            {
                return;
            }

            introStartRequested = true;
            loadingCover?.Show(string.Empty, blink: false);
            introPlayer.Begin(() =>
            {
                HideLoadingCover();
                if (View.IntroSkipHint != null) View.IntroSkipHint.gameObject.SetActive(true);
                audioService.PlayIntroMusic();
            });
        }

        private void HideLoadingCover()
        {
            if (loadingCover != null)
            {
                Destroy(loadingCover.gameObject);
                loadingCover = null;
            }
        }

        private bool HandleIntroKeys()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                return false;
            }

            if (IsSceneLoading)
            {
                return true;
            }

            if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                CompleteIntro();
                return true;
            }

            bool canStart = IntroCanStart;
            if (!introStartRequested)
            {
                loadingCover?.Show(canStart ? LoadingCover.PressAnyKeyText : LoadingCover.LoadingText, blink: canStart);
            }

            if (canStart && WasIntroStartInputPressed())
            {
                StartIntro();
            }

            return true;
        }

        /// <summary>Any key but Esc (which skips) or a bare modifier (Alt+Tab back into the window), or any mouse click.</summary>
        private bool WasIntroStartInputPressed()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                                  mouse.middleButton.wasPressedThisFrame))
            {
                return true;
            }

            return bootstrap.Input.TryGetPressedKeyThisFrame(out Key key) && IsIntroStartKey(key);
        }

        public static bool IsIntroStartKey(Key key)
        {
            return key is not (Key.None or Key.Escape or Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or
                Key.LeftMeta or Key.RightMeta);
        }

        /// <summary>Editor tooling: a factory that builds the code-default minigame views from this controller's sprites.</summary>
        public MinigameModuleFactory CreateDefaultViewFactory()
        {
            return new MinigameModuleFactory(spriteLibrary, null, dodgePlayerSprite, dodgeProjectileSprite, dodgeHeavySprite,
                clickButtonSprite, laneBoardSprite, laneHazardSprite, gridPlayerSprite, gridHazardSprite, flightPlayerSprite,
                flightObstacleSprite, jumpPlayerSprite, jumpObstacleSprite);
        }

        public bool IsSceneLoading => loadingContentScene != null;
        public bool IsGameLoaded => loadedContentScene == GameScenePath && !IsSceneLoading;

        /// <summary>Loads the content scene that owns <paramref name="screen"/>, shows that screen, then runs <paramref name="after"/>.</summary>
        public void ShowScreen(UiScreen screen, Action after = null)
        {
            ShowContent(ScenePathFor(screen), () =>
            {
                uiPresenter.ShowOnly(ScreenObject(screen));
                after?.Invoke();
            });
        }

        public static string ScenePathFor(UiHalf half) => half switch
        {
            UiHalf.Title => TitleScenePath,
            UiHalf.Guide => GuideScenePath,
            UiHalf.Setting => SettingScenePath,
            _ => GameScenePath
        };

        public static string ScenePathFor(UiScreen screen)
        {
            return screen switch
            {
                UiScreen.Intro or UiScreen.MainMenu or UiScreen.Difficulty => TitleScenePath,
                UiScreen.Catalog => GuideScenePath,
                UiScreen.Settings => SettingScenePath,
                _ => GameScenePath
            };
        }

        private GameObject ScreenObject(UiScreen screen)
        {
            return screen switch
            {
                UiScreen.Intro => View.IntroScreen,
                UiScreen.MainMenu => View.MainMenuScreen,
                UiScreen.Difficulty => View.DifficultyScreen,
                UiScreen.Catalog => View.CatalogScreen,
                UiScreen.Settings => View.SettingsScreen,
                UiScreen.Session => View.SessionScreen,
                UiScreen.Result => View.ResultScreen,
                _ => View.PracticeScreen
            };
        }
        public string LoadedContentScene => loadedContentScene;

        /// <summary>
        /// Makes <paramref name="scenePath"/> (Menu or Game) the loaded content scene next to Boot, binds its UI half,
        /// then runs <paramref name="then"/>. Runs immediately when that scene is already loaded.
        /// </summary>
        private void ShowContent(string scenePath, Action then)
        {
            if (loadingContentScene == null && loadedContentScene == scenePath)
            {
                then?.Invoke();
                return;
            }

            afterContentLoaded = then;
            if (loadingContentScene == scenePath)
            {
                return;
            }

            StartCoroutine(SwapContent(scenePath));
        }

        private IEnumerator SwapContent(string scenePath)
        {
            while (loadingContentScene != null)
            {
                yield return null;
            }

            loadingContentScene = scenePath;
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            string previous = loadedContentScene;
            if (previous == GameScenePath)
            {
                ReleaseGameContent();
            }

            if (!string.IsNullOrEmpty(previous) && SceneManager.GetSceneByPath(previous).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(previous);
            }

            BindContent(SceneManager.GetSceneByPath(scenePath));
            loadedContentScene = scenePath;
            loadingContentScene = null;
            Action then = afterContentLoaded;
            afterContentLoaded = null;
            then?.Invoke();
        }

        private void BindContent(Scene scene)
        {
            UiLayout layout = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<UiLayout>(true))
                .FirstOrDefault(value => value != null);
            if (layout == null)
            {
                Debug.LogError($"[GameController] {scene.path} has no UiLayout.");
                return;
            }

            UiView half = layout.Bind();
            View.MergeFrom(half);
            uiPresenter.BindUi(this, half);
            switch (layout.Half)
            {
                case UiHalf.Title:
                    difficultyPresenter.Refresh();
                    uiPresenter.RefreshActionKeyLabels();
                    break;
                case UiHalf.Setting:
                    settingsPresenter.Reset();
                    uiPresenter.RefreshSettingsUi();
                    uiPresenter.RefreshActionKeyLabels();
                    RefreshCloudAccountUi();
                    break;
                case UiHalf.Game:
                    BuildModules();
                    break;
            }

        }

        private void ReleaseGameContent()
        {
            foreach (RectTransform area in View.SlotAreas ?? Array.Empty<RectTransform>())
            {
                if (area != null) bootstrap.Pool?.ReleaseTemplatesUnder(area);
            }

            if (View.PracticeArea != null) bootstrap.Pool?.ReleaseTemplatesUnder(View.PracticeArea);
            modules.Clear();
        }

        private void ShowMenuAt(AppFlowState state)
        {
            if (state == AppFlowState.Catalog)
            {
                ShowScreen(UiScreen.Catalog, catalogPresenter.RefreshCurrentPage);
            }
            else
            {
                ShowScreen(UiScreen.MainMenu);
            }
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
            if (loadingCover != null && bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                HideLoadingCover();
            }

            if (PollActionKeyCapture())
            {
                return;
            }

            if (!HandleIntroKeys() && !HandlePracticeKeys() && !HandleCatalogKeys() && !HandleSettingsKeys() && !HandleDifficultyKeys())
            {
                sessionFlow.HandleKeyboardShortcuts(CompleteIntro, BackFromDifficulty, CloseCatalog, CloseSettings);
            }

            practice.Tick(Time.deltaTime);
            sessionFlow.UpdateStageFlow();
            if (IsGameLoaded) hudPresenter.UpdateHud();
        }

        private void OnDestroy()
        {
            if (bootstrap?.AppFlow != null && sessionFlow != null)
            {
                bootstrap.AppFlow.StateChanged -= sessionFlow.HandleStateChanged;
            }

            sessionFlow?.ClearPause();
            // Content scenes belong to this Boot instance; drop them with it (tests load and unload Boot repeatedly).
            if (!string.IsNullOrEmpty(loadedContentScene) && SceneManager.GetSceneByPath(loadedContentScene).isLoaded)
            {
                SceneManager.UnloadSceneAsync(loadedContentScene);
            }

            hudPresenter?.Dispose();
            hudPresenter = null;
            SlotDamageFlashBridge.Clear();
        }

        // Leaving the window (tab switch, alt-tab, itch iframe blur) must not drain HP while nobody is looking.
        private void OnApplicationFocus(bool hasFocus)
        {
            // Batch-mode test runs have no real window focus, so they would pause spuriously.
            if (Application.isBatchMode)
            {
                return;
            }

            // The intro's music would run on while the picture stops; hold both and carry on together.
            if (introPlayer != null && introPlayer.IsPlaying && bootstrap.AppFlow.CurrentState == AppFlowState.Intro)
            {
                introPlayer.SetPaused(!hasFocus);
                audioService.SetIntroMusicPaused(!hasFocus);
            }

            if (!hasFocus && sessionFlow != null && bootstrap.AppFlow.CurrentState == AppFlowState.StageRunning)
            {
                sessionFlow.Pause();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            OnApplicationFocus(!paused);
        }

        private void RegisterSlotDamageFlashBridge()
        {
            SlotDamageFlashBridge.Register(FlashDamagedSlot);
        }

        private void FlashDamagedSlot(int slotIndex)
        {
            if (slotIndex == PracticeOptions.SlotIndex)
            {
                if (View?.PracticeFlash != null) View.PracticeFlash.Trigger();
                return;
            }

            if (View?.SlotFlashes == null || slotIndex < 0 || slotIndex >= View.SlotFlashes.Length)
            {
                return;
            }

            if (View.SlotFlashes[slotIndex] != null) View.SlotFlashes[slotIndex].Trigger();
        }

        public void CompleteIntro()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                return;
            }

            HideLoadingCover();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            // The video's last frame is the menu without labels; fade whatever frame is showing into the real menu.
            ShowScreen(UiScreen.MainMenu, () => introPlayer.FadeOutAndStop(View.IntroScreen, introHandoffSeconds));
        }

        public void OpenDifficultySelect()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.DifficultySelect);
            ShowScreen(UiScreen.Difficulty, () => difficultyPresenter.OpenAtHighestUnlocked());
        }

        public void BackFromDifficulty()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowScreen(UiScreen.MainMenu);
        }

        public void OpenCatalog() => catalogPresenter.Open();

        public void CloseCatalog()
        {
            practice.CloseSetup();
            catalogPresenter.Close();
        }

        public void PreviousCatalogPage()
        {
            if (!practice.IsSetupOpen) catalogPresenter.PreviousPage();
        }

        public void NextCatalogPage()
        {
            if (!practice.IsSetupOpen) catalogPresenter.NextPage();
        }

        public void SelectCatalogPage(int index)
        {
            if (!practice.IsSetupOpen) catalogPresenter.SelectPage(index);
        }

        public int CatalogPageIndex => catalogPresenter.CurrentIndex;
        public CatalogVideoPlayer CatalogVideo => catalogVideo;

        /// <summary>Catalog list keys (§6.3): W/↑ previous, S/↓ next, Enter opens the practice picker.</summary>
        /// <summary>W/S and the up/down arrows pick the difficulty, Enter starts it.</summary>
        private bool HandleDifficultyKeys()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect || IsSceneLoading)
            {
                return false;
            }

            InputRouter input = bootstrap.Input;
            if (input.WasKeyPressedThisFrame(Key.UpArrow) || input.WasKeyPressedThisFrame(Key.W))
            {
                if (difficultyPresenter.Previous()) audioService.PlayCatalogPage();
                return true;
            }

            if (input.WasKeyPressedThisFrame(Key.DownArrow) || input.WasKeyPressedThisFrame(Key.S))
            {
                if (difficultyPresenter.Next()) audioService.PlayCatalogPage();
                return true;
            }

            if (input.WasKeyPressedThisFrame(Key.Enter) || input.WasKeyPressedThisFrame(Key.NumpadEnter))
            {
                StartSelectedDifficulty();
                return true;
            }

            return false;
        }

        private bool HandleCatalogKeys()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Catalog || practice.IsSetupOpen || !randomizedSession)
            {
                return false;
            }

            InputRouter input = bootstrap.Input;
            if (input.WasKeyPressedThisFrame(Key.UpArrow) || input.WasKeyPressedThisFrame(Key.W))
            {
                PreviousCatalogPage();
                return true;
            }

            if (input.WasKeyPressedThisFrame(Key.DownArrow) || input.WasKeyPressedThisFrame(Key.S))
            {
                NextCatalogPage();
                return true;
            }

            if (input.WasKeyPressedThisFrame(Key.Enter) || input.WasKeyPressedThisFrame(Key.NumpadEnter))
            {
                OpenPracticeSetup();
                return true;
            }

            return false;
        }

        /// <summary>W/S and the up/down arrows pick the settings page, unless a text field is being typed in.</summary>
        private bool HandleSettingsKeys()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings || IsTextFieldFocused())
            {
                return false;
            }

            InputRouter input = bootstrap.Input;
            if (input.WasKeyPressedThisFrame(Key.UpArrow) || input.WasKeyPressedThisFrame(Key.W))
            {
                PreviousSettingsPage();
                return true;
            }

            if (input.WasKeyPressedThisFrame(Key.DownArrow) || input.WasKeyPressedThisFrame(Key.S))
            {
                NextSettingsPage();
                return true;
            }

            return false;
        }

        private static bool IsTextFieldFocused()
        {
            UnityEngine.EventSystems.EventSystem current = UnityEngine.EventSystems.EventSystem.current;
            GameObject selected = current != null ? current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out TMPro.TMP_InputField field) && field.isFocused;
        }

        public PracticeController Practice => practice;
        public void OpenPracticeSetup() => practice.OpenSetup(catalogPresenter.CurrentFamilyId, catalogPresenter.CurrentFamilyName);
        public void ClosePracticeSetup() => practice.CloseSetup();
        public void StartPractice(int optionIndex) => practice.Begin(optionIndex);
        public void RestartPractice() => practice.Restart();

        public void QuitPractice() => practice.Quit();

        /// <summary>Esc closes the practice picker or ends practice; R restarts after a practice ends.</summary>
        private bool HandlePracticeKeys()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state == AppFlowState.Catalog && practice.IsSetupOpen)
            {
                if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape)) practice.CloseSetup();
                return true;
            }

            if (state != AppFlowState.Practice)
            {
                return false;
            }

            if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                QuitPractice();
            }
            else if (practice.IsFinished && bootstrap.Input.WasKeyPressedThisFrame(Key.R))
            {
                practice.Restart();
            }

            return true;
        }

        /// <summary>Picks a difficulty in the list without starting it (a click on a row).</summary>
        public void PickDifficulty(int index)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect) return;
            if (difficultyPresenter.Select(index)) audioService.PlayCatalogPage();
        }

        /// <summary>Starts the difficulty picked in the list (the start button and Enter). Locked ones do not start.</summary>
        public void StartSelectedDifficulty() => SelectDifficulty(difficultyPresenter.SelectedIndex);

        public int DifficultyPageIndex => difficultyPresenter.SelectedIndex;

        /// <summary>Picks and starts a difficulty in one step. Locked ones do not start.</summary>
        public void SelectDifficulty(int index)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect ||
                index < 0 || index >= difficultyDefinitions.Length)
            {
                return;
            }

            DifficultyDefinition difficulty = difficultyDefinitions[index];
            if (difficulty == null || !IsDifficultyUnlocked(difficulty.SourceId) || IsSceneLoading)
            {
                return;
            }

            ShowContent(GameScenePath, () => sessionFlow.BeginSession(difficulty));
        }

        public bool IsPaused => sessionFlow != null && sessionFlow.IsPaused;
        public void PauseRun() => sessionFlow.Pause();
        public void ResumeRun() => sessionFlow.Resume();
        public void QuitRunToMainMenu()
        {
            if (!sessionFlow.IsPaused || !sessionFlow.CanPause)
            {
                return;
            }

            sessionFlow.ClearPause();
            ReturnToMainMenu();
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
            if (state == AppFlowState.Practice)
            {
                practice.Quit(toMainMenu: true);
                return;
            }
            if (state == AppFlowState.Settings)
            {
                CloseSettings();
                return;
            }
            if (state == AppFlowState.MainMenu)
            {
                ShowScreen(UiScreen.MainMenu);
                return;
            }
            if (state == AppFlowState.Intro)
            {
                CompleteIntro();
                return;
            }

            bootstrap.ReturnToMainMenu();
            ShowMenuAt(AppFlowState.MainMenu);
        }

        /// <summary>
        /// Test-only helper: forces fixed-seed policy after Awake (PlayMode / harness).
        /// </summary>
        public void ConfigureSeedPolicyForTests(bool useFixedSeed, int seed)
        {
            accountStore?.IsolateInMemory();
            difficultyPresenter?.Refresh();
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
                activeDefinitions = fixedDefinitions.ToArray();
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
                if (modulesNeedRebuild)
                {
                    RebuildModules();
                }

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
            if (!IsGameLoaded && loadingContentScene != GameScenePath)
            {
                // Slots live in Game.unity; they are built when it loads.
                return;
            }

            modulesNeedRebuild = false;
            foreach (RectTransform area in View.SlotAreas)
            {
                bootstrap.Pool?.ReleaseTemplatesUnder(area);
                foreach (MinigameModuleBase module in area.GetComponents<MinigameModuleBase>()) Destroy(module);
                for (int child = area.childCount - 1; child >= 0; child--) Destroy(area.GetChild(child).gameObject);
            }
            modules.Clear();
            BuildModules();
        }

        private void BuildModules()
        {
            modules.Clear();
            if (View.SlotAreas == null || View.SlotAreas.Length != RunSession.RequiredSlotCount || View.SlotAreas[0] == null)
            {
                return;
            }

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
        }

        private bool IsDifficultyUnlocked(int sourceId)
        {
            return accountStore != null ? accountStore.IsUnlocked(sourceId) : sourceId <= 1;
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
