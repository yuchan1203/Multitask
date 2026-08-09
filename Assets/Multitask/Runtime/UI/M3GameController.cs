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
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.UI
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MultitaskBootstrap), typeof(GameAudioService), typeof(GameSettingsService))]
    public sealed class M3GameController : MonoBehaviour
    {
        private const int VeryHardSourceId = 5;
        private const string DefaultFinalUnlockCode = "1203";
        private static readonly string[] CatalogPages =
        {
            "01 / 11  피하기\n\n조작  ← → 또는 W S\n목표  날아오는 물체를 피해 HP를 지키세요\n위험  반투명 예고 뒤 날아오는 투사체에 닿으면 HP가 줄어듭니다",
            "02 / 11  클릭\n\n조작  RIGHT SHIFT 반복\n목표  게이지를 높은 상태로 유지하세요\n위험  입력을 멈추면 게이지가 빠르게 줄어듭니다",
            "03 / 11  쏘기\n\n조작  ← → 이동 · 자동 발사\n목표  내려오는 운석을 먼저 격추하세요\n위험  놓친 운석은 플레이어를 직접 위협합니다",
            "04 / 11  받기\n\n조작  ← → 또는 A D\n목표  8종 수집물을 모두 받아 HP를 지키세요\n위험  놓친 물체만 HP를 깎습니다",
            "05 / 11  칸피하기\n\n조작  A D\n목표  다섯 칸 중 안전한 칸으로 이동하세요\n위험  낙하 경로를 미리 읽어야 합니다",
            "06 / 11  균형\n\n조작  ← → 또는 A D\n목표  막대를 직접 기울여 공을 지키세요\n위험  공이 경계 밖으로 나가면 HP가 줄어듭니다",
            "07 / 11  점프\n\n조작  RIGHT SHIFT\n목표  다가오는 장애물을 타이밍에 맞춰 넘으세요\n위험  너무 이른 점프도 착지 충돌을 만듭니다",
            "08 / 11  양궁\n\n조작  RIGHT SHIFT\n목표  활을 충전해 화살로 내려오는 표적을 맞히세요\n위험  화살과 표적을 놓치면 HP가 줄어듭니다",
            "09 / 11  날기\n\n조작  RIGHT SHIFT\n목표  상승과 낙하를 조절해 장애물을 피하세요\n위험  장애물에 닿으면 HP가 줄어듭니다",
            "10 / 11  들어가기\n\n조작  방향키 또는 W A S D\n목표  약 5초 안에 빛나는 목표 영역으로 들어가세요\n위험  목표를 놓치면 HP가 감소하고 위치가 바뀝니다",
            "11 / 11  칸피하기XY\n\n조작  방향키 또는 W A S D\n목표  5×5 격자에서 사방의 위험을 피하세요\n위험  두 축의 이동 경로를 함께 읽어야 합니다"
        };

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
        [SerializeField] private int initialSeed = 1203;

        private readonly List<IMinigameModule> modules = new(RunSession.RequiredSlotCount);
        private MultitaskBootstrap bootstrap;
        private GameAudioService audioService;
        private bool finalUnlocked;
        private MinigameDefinition[] activeDefinitions = Array.Empty<MinigameDefinition>();
        private readonly CombinationGenerator combinationGenerator = new();
        private MinigameModuleRegistry moduleRegistry;
        private GameSettingsService settingsService;
        private int currentSeed;
        private int catalogIndex;
        private readonly Dictionary<Graphic, Color> baseGraphicColors = new();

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
            ConfigureModuleRegistry();
            BuildModules();
            BindUi();
            bootstrap.AppFlow.StateChanged += HandleStateChanged;
            SetDifficultyLabels();
            CaptureAndApplyVisualSettings();
            ShowOnly(View.IntroScreen);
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
            HandleKeyboardShortcuts();
            UpdateStageFlow();
            UpdateHud();
        }

        private void OnDestroy()
        {
            if (bootstrap?.AppFlow != null)
            {
                bootstrap.AppFlow.StateChanged -= HandleStateChanged;
            }
        }

        public void ConfigureForAuthoring(
            DifficultyDefinition[] difficulties,
            MinigameDefinition[] definitions,
            Sprite playerSprite,
            Sprite projectileSprite,
            Sprite heavySprite,
            Sprite buttonSprite)
        {
            difficultyDefinitions = difficulties ?? Array.Empty<DifficultyDefinition>();
            verticalSliceDefinitions = definitions ?? Array.Empty<MinigameDefinition>();
            dodgePlayerSprite = playerSprite;
            dodgeProjectileSprite = projectileSprite;
            dodgeHeavySprite = heavySprite;
            clickButtonSprite = buttonSprite;
            milestoneLabel = "M3 VERTICAL SLICE";
            implementedFamilyCount = 2;
            randomizedSession = false;
            availableDefinitions = Array.Empty<MinigameDefinition>();
        }

        public void ConfigureMovementWaveForAuthoring(
            DifficultyDefinition[] difficulties,
            MinigameDefinition[] definitions,
            Sprite laneBoard,
            Sprite laneHazard,
            Sprite gridPlayer,
            Sprite gridHazard,
            Sprite flightPlayer,
            Sprite flightObstacle,
            Sprite jumpPlayer,
            Sprite jumpObstacle)
        {
            difficultyDefinitions = difficulties ?? Array.Empty<DifficultyDefinition>();
            verticalSliceDefinitions = definitions ?? Array.Empty<MinigameDefinition>();
            laneBoardSprite = laneBoard;
            laneHazardSprite = laneHazard;
            gridPlayerSprite = gridPlayer;
            gridHazardSprite = gridHazard;
            flightPlayerSprite = flightPlayer;
            flightObstacleSprite = flightObstacle;
            jumpPlayerSprite = jumpPlayer;
            jumpObstacleSprite = jumpObstacle;
            milestoneLabel = "M4 MOVEMENT WAVE";
            implementedFamilyCount = 6;
            randomizedSession = false;
            availableDefinitions = Array.Empty<MinigameDefinition>();
        }

        public void ConfigurePhase2ForAuthoring(
            DifficultyDefinition[] difficulties,
            MinigameDefinition[] definitions,
            MinigameDefinition[] playableVariants,
            Phase2SpriteLibrary spriteLibrary,
            Sprite dodgePlayer,
            Sprite dodgeProjectile,
            Sprite dodgeHeavy,
            Sprite clickButton,
            Sprite laneBoard,
            Sprite laneHazard,
            Sprite gridPlayer,
            Sprite gridHazard,
            Sprite flightPlayer,
            Sprite flightObstacle,
            Sprite jumpPlayer,
            Sprite jumpObstacle,
            bool randomize,
            string label)
        {
            difficultyDefinitions = difficulties ?? Array.Empty<DifficultyDefinition>();
            verticalSliceDefinitions = definitions ?? Array.Empty<MinigameDefinition>();
            availableDefinitions = playableVariants ?? Array.Empty<MinigameDefinition>();
            phase2SpriteLibrary = spriteLibrary;
            dodgePlayerSprite = dodgePlayer;
            dodgeProjectileSprite = dodgeProjectile;
            dodgeHeavySprite = dodgeHeavy;
            clickButtonSprite = clickButton;
            laneBoardSprite = laneBoard;
            laneHazardSprite = laneHazard;
            gridPlayerSprite = gridPlayer;
            gridHazardSprite = gridHazard;
            flightPlayerSprite = flightPlayer;
            flightObstacleSprite = flightObstacle;
            jumpPlayerSprite = jumpPlayer;
            jumpObstacleSprite = jumpObstacle;
            randomizedSession = randomize;
            milestoneLabel = string.IsNullOrWhiteSpace(label) ? "PHASE 2" : label;
            implementedFamilyCount = 11;
        }

        public void CompleteIntro()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Intro)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowOnly(View.MainMenuScreen);
        }

        public void OpenDifficultySelect()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.DifficultySelect);
            View.UnlockPanel.SetActive(false);
            ShowOnly(View.DifficultyScreen);
        }

        public void BackFromDifficulty()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.DifficultySelect)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowOnly(View.MainMenuScreen);
        }

        public void OpenCatalog()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Catalog);
            catalogIndex = 0;
            RefreshCatalogPage();
            ShowOnly(View.CatalogScreen);
        }

        public void CloseCatalog()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Catalog)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowOnly(View.MainMenuScreen);
        }

        public void PreviousCatalogPage()
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            catalogIndex = (catalogIndex + CatalogPages.Length - 1) % CatalogPages.Length;
            RefreshCatalogPage();
            audioService.PlayCatalogPage();
        }

        public void NextCatalogPage()
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            catalogIndex = (catalogIndex + 1) % CatalogPages.Length;
            RefreshCatalogPage();
            audioService.PlayCatalogPage();
        }

        public void OpenSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu || View.SettingsScreen == null) return;
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Settings);
            RefreshSettingsUi();
            ShowOnly(View.SettingsScreen);
        }

        public void CloseSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings) return;
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowOnly(View.MainMenuScreen);
        }

        public void DecreaseVolume()
        {
            settingsService.SetEffectsVolume(settingsService.EffectsVolume - 0.1f);
            RefreshSettingsUi();
        }

        public void IncreaseVolume()
        {
            settingsService.SetEffectsVolume(settingsService.EffectsVolume + 0.1f);
            RefreshSettingsUi();
        }

        public void ToggleEffects()
        {
            settingsService.ToggleEffects();
            RefreshSettingsUi();
        }

        public void ToggleHighContrast()
        {
            settingsService.ToggleHighContrast();
            CaptureAndApplyVisualSettings();
            RefreshSettingsUi();
        }

        public void ToggleFullscreen()
        {
            settingsService.ToggleFullscreen();
            RefreshSettingsUi();
        }

        public void CycleResolution()
        {
            settingsService.CycleResolution();
            RefreshSettingsUi();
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

            BeginSession(difficulty);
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
            SetDifficultyLabels();
            BeginSession(hiddenDifficulty);
        }

        public void CancelFinalUnlock()
        {
            View.UnlockPanel.SetActive(false);
        }

        public void StartCurrentStage()
        {
            if (!WaitingForStageStart || bootstrap.AppFlow.CurrentState != AppFlowState.StageIntroduction)
            {
                return;
            }

            bootstrap.StartNextStage();
            View.InstructionOverlay.SetActive(false);
            UpdateSlotFocus();
            UpdateInstruction();
        }

        public void Retry()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state != AppFlowState.Success && state != AppFlowState.Failure)
            {
                return;
            }

            UnityEngine.Random.InitState(currentSeed);
            bootstrap.RetrySession();
            PrepareNextStageIntroduction();
            ShowOnly(View.SessionScreen);
        }

        public void NewCombination()
        {
            if (!randomizedSession || (bootstrap.AppFlow.CurrentState != AppFlowState.Success && bootstrap.AppFlow.CurrentState != AppFlowState.Failure))
            {
                return;
            }

            DifficultyDefinition difficulty = bootstrap.Session.Difficulty;
            bootstrap.ReturnToMainMenu();
            currentSeed++;
            activeDefinitions = combinationGenerator.Generate(availableDefinitions, currentSeed);
            RebuildModules();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.DifficultySelect);
            BeginSession(difficulty);
        }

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
                ShowOnly(View.MainMenuScreen);
                return;
            }
            if (state == AppFlowState.Intro)
            {
                CompleteIntro();
                return;
            }

            bootstrap.ReturnToMainMenu();
            ShowOnly(View.MainMenuScreen);
        }

        private void BeginSession(DifficultyDefinition difficulty)
        {
            if (activeDefinitions.Length != RunSession.RequiredSlotCount || modules.Count != RunSession.RequiredSlotCount)
            {
                throw new InvalidOperationException("The playable scene requires four configured minigame modules.");
            }

            UnityEngine.Random.InitState(currentSeed);
            bootstrap.BeginSession(difficulty, activeDefinitions, modules);
            PrepareNextStageIntroduction();
            ShowOnly(View.SessionScreen);
        }

        private void PrepareNextStageIntroduction()
        {
            bootstrap.BeginStageIntroduction();
            View.InstructionOverlay.SetActive(true);
            UpdateSlotFocus();
            UpdateInstruction();
            UpdateHud();
        }

        private void UpdateStageFlow()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.StageRunning || bootstrap.Session.Phase != RunPhase.Ready)
            {
                return;
            }

            audioService.PlayMissionSuccess();
            PrepareNextStageIntroduction();
        }

        private void HandleKeyboardShortcuts()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state == AppFlowState.Intro && bootstrap.Input.AnyKeyWasPressedThisFrame())
            {
                CompleteIntro();
                return;
            }
            if (state == AppFlowState.DifficultySelect && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                BackFromDifficulty();
                return;
            }
            if (state == AppFlowState.Catalog && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                CloseCatalog();
                return;
            }
            if (state == AppFlowState.Settings && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                CloseSettings();
                return;
            }
            if (state == AppFlowState.StageIntroduction && WaitingForStageStart)
            {
                int nextGameIndex = bootstrap.Session.NextGameIndex;
                if (nextGameIndex >= 0 && nextGameIndex < activeDefinitions.Length &&
                    bootstrap.Input.IsKeyHeld(activeDefinitions[nextGameIndex].StartKey))
                {
                    StartCurrentStage();
                }
                return;
            }
            if ((state == AppFlowState.Success || state == AppFlowState.Failure) && bootstrap.Input.WasKeyPressedThisFrame(Key.R))
            {
                Retry();
            }
        }

        private void HandleStateChanged(AppFlowState previous, AppFlowState current)
        {
            if (current != AppFlowState.Success && current != AppFlowState.Failure)
            {
                return;
            }

            bool success = current == AppFlowState.Success;
            DifficultyDefinition completedDifficulty = bootstrap.Session.Difficulty;
            bool revealFinalCode = success && completedDifficulty != null &&
                completedDifficulty.SourceId == VeryHardSourceId && !completedDifficulty.Hidden;
            View.ResultTitle.text = revealFinalCode ? "VERY HARD CLEAR!" : success ? "성공!" : "다시 도전!";
            View.ResultTitle.color = revealFinalCode ? M3UiFactory.Orange : success ? M3UiFactory.Lime : M3UiFactory.Magenta;
            View.ResultSummary.text = success
                ? $"{completedDifficulty.DisplayName} 완료 · 남은 HP {Mathf.CeilToInt(bootstrap.Session.Health)}"
                : "한 가지씩 보지 말고 화면 전체의 리듬을 읽어 보세요";
            ConfigureFinalCodeReveal(revealFinalCode);
            ShowOnly(View.ResultScreen);
        }

        private void ConfigureFinalCodeReveal(bool visible)
        {
            if (View.FinalCodePanel == null)
            {
                return;
            }

            View.ResultSummary.gameObject.SetActive(!visible);
            if (visible && View.FinalCodeText != null)
            {
                DifficultyDefinition hiddenDifficulty = Array.Find(
                    difficultyDefinitions,
                    definition => definition != null && definition.Hidden);
                string unlockCode = string.IsNullOrWhiteSpace(hiddenDifficulty?.LegacyUnlockCode)
                    ? DefaultFinalUnlockCode
                    : hiddenDifficulty.LegacyUnlockCode.Trim();
                View.FinalCodeText.text = string.Join("  ", unlockCode.ToCharArray());
            }
            View.FinalCodePanel.SetActive(visible);
        }

        private void UpdateHud()
        {
            RunSession session = bootstrap.Session;
            if (session?.Difficulty == null || View == null)
            {
                return;
            }

            float maximumHealth = session.Difficulty.StartingHealth;
            View.HealthFill.fillAmount = maximumHealth <= 0f ? 0f : session.Health / maximumHealth;
            View.HealthFill.color = Color.Lerp(M3UiFactory.Magenta, M3UiFactory.Lime, View.HealthFill.fillAmount);
            View.HealthText.text = $"HP {Mathf.CeilToInt(session.Health)} / {Mathf.CeilToInt(maximumHealth)}";
            if (View.SeedText != null)
            {
                View.SeedText.text = randomizedSession ? $"SEED {currentSeed}" : string.Empty;
            }

            if (bootstrap.AppFlow.CurrentState == AppFlowState.StageRunning)
            {
                View.PhaseText.text = $"게임 {session.ActiveGameCount}/4";
                View.TimerText.text = $"{session.RemainingTime:0.0} s";
            }
            else
            {
                View.PhaseText.text = $"게임 {session.NextGameIndex + 1}/4 준비";
                View.TimerText.text = "준비";
            }
        }

        private void UpdateInstruction()
        {
            int nextGameIndex = bootstrap.Session.NextGameIndex;
            if (nextGameIndex < 0 || nextGameIndex >= RunSession.RequiredSlotCount)
            {
                return;
            }

            MinigameDefinition definition = activeDefinitions[nextGameIndex];
            string controlHint = ControlHintFor(definition);
            string instruction = $"게임 {nextGameIndex + 1} 추가\n{definition.DisplayName}\n{controlHint}\n표시된 조작 키를 누르고 시작하세요";
            View.InstructionText.text = instruction;
            View.InstructionOverlay.SetActive(WaitingForStageStart);
        }

        private static string ControlHintFor(MinigameDefinition definition)
        {
            if (definition != null && !string.IsNullOrWhiteSpace(definition.ControlHint)) return definition.ControlHint;
            string id = definition?.Id ?? string.Empty;
            if (id.Contains("lane-dodge", StringComparison.Ordinal)) return "표시된 방향키 또는 WASD로 안전한 칸을 선택하세요";
            if (id.Contains("xy-dodge", StringComparison.Ordinal)) return "방향키로 5×5 격자를 이동하세요";
            if (id.Contains("fly", StringComparison.Ordinal)) return "RIGHT SHIFT로 상승하세요";
            if (id.Contains("jump", StringComparison.Ordinal)) return "RIGHT SHIFT로 장애물을 뛰어넘으세요";
            if (id.Contains("dodge-vertical", StringComparison.Ordinal)) return "W / S로 이동해 투사체를 피하세요";
            if (id.Contains("dodge", StringComparison.Ordinal)) return "← / →로 이동해 투사체를 피하세요";
            if (id.Contains("click-right-shift", StringComparison.Ordinal)) return "RIGHT SHIFT를 반복해 게이지를 유지하세요";
            return "화면에 표시된 조작으로 버티세요";
        }

        private void UpdateSlotFocus()
        {
            for (int index = 0; index < View.SlotTitles.Length; index++)
            {
                bool focused = index < bootstrap.Session.ActiveGameCount ||
                    (bootstrap.AppFlow.CurrentState == AppFlowState.StageIntroduction && index == bootstrap.Session.NextGameIndex);
                View.SlotTitles[index].color = focused ? M3UiFactory.Cyan : M3UiFactory.Muted;
            }
        }

        private void SetDifficultyLabels()
        {
            for (int index = 0; index < View.DifficultyButtons.Length; index++)
            {
                Text label = View.DifficultyButtons[index].GetComponentInChildren<Text>();
                if (index >= difficultyDefinitions.Length || difficultyDefinitions[index] == null)
                {
                    label.text = "준비 중";
                    View.DifficultyButtons[index].interactable = false;
                    continue;
                }

                DifficultyDefinition difficulty = difficultyDefinitions[index];
                label.text = difficulty.Hidden && !finalUnlocked
                    ? "FINAL · 잠김"
                    : $"{difficulty.DisplayName}\nHP {difficulty.StartingHealth:0} · {difficulty.FullRunSeconds:0}초";
            }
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
                View.SlotTitles[index].text = definition.DisplayName;
                modules.Add(moduleRegistry.Create(index, area, definition));
            }
            RefreshCombinationUi();
            CaptureAndApplyVisualSettings();
        }

        private void ConfigureModuleRegistry()
        {
            moduleRegistry = new MinigameModuleRegistry();
            foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
            {
                if (kind != MinigameModuleKind.Unknown) moduleRegistry.Register(kind, CreateModule);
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

        private IMinigameModule CreateModule(int index, RectTransform area, MinigameDefinition definition)
        {
            switch (definition.ModuleKind)
            {
            case MinigameModuleKind.LaneDodge:
            {
                bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
                AxisKeys(definition.ControlScheme, out Key left, out Key right);
                Image board = M3UiFactory.CreateRuntimeImage("LaneBoard", area, new Vector2(500f, 125f), new Color(1f, 1f, 1f, 0.28f));
                board.sprite = laneBoardSprite;
                board.preserveAspect = laneBoardSprite != null;
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(42f, 42f), M3UiFactory.Cyan);
                Image hazard = CreateTemplateImage("LaneHazardTemplate", area, new Vector2(34f, 46f), laneHazardSprite, M3UiFactory.Magenta);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, left, right, vertical, audioService);
                return module;
            }
            case MinigameModuleKind.GridDodge:
            {
                TwoAxisKeys(definition.ControlScheme, out Key left, out Key right, out Key down, out Key up);
                CreateGridGuide(area);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(40f, 40f), M3UiFactory.Lime);
                player.sprite = gridPlayerSprite;
                player.preserveAspect = gridPlayerSprite != null;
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
                Image obstacle = CreateTemplateImage("FlightObstacleTemplate", area, new Vector2(48f, 170f), flightObstacleSprite, M3UiFactory.Magenta);
                FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.Jump:
            {
                Image ground = M3UiFactory.CreateRuntimeImage("Ground", area, new Vector2(700f, 5f), M3UiFactory.PanelLight);
                ground.rectTransform.anchoredPosition = new Vector2(0f, area.rect.yMin + 10f);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(48f, 48f), Color.white);
                player.sprite = jumpPlayerSprite;
                player.preserveAspect = jumpPlayerSprite != null;
                Image obstacle = CreateTemplateImage("JumpObstacleTemplate", area, new Vector2(48f, 44f), jumpObstacleSprite, M3UiFactory.Orange);
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, ActionKey(definition.ControlScheme), audioService);
                return module;
            }
            case MinigameModuleKind.Dodge:
            {
                bool vertical = definition.ControlScheme is MinigameControlScheme.WasdVertical or MinigameControlScheme.ArrowVertical;
                AxisKeys(definition.ControlScheme, out Key negative, out Key positive);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(46f, 46f), M3UiFactory.Cyan);
                player.sprite = dodgePlayerSprite;
                player.preserveAspect = dodgePlayerSprite != null;
                Image hazard = CreateTemplateImage("HazardTemplate", area, new Vector2(30f, 42f), dodgeProjectileSprite, M3UiFactory.Magenta);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, vertical, audioService,
                    dodgeProjectileSprite, dodgeHeavySprite, negative, positive);
                return module;
            }
            case MinigameModuleKind.ClickGauge:
            {
                Image button = M3UiFactory.CreateRuntimeImage("ClickButton", area, new Vector2(118f, 118f), index == 1 ? M3UiFactory.Magenta : M3UiFactory.Orange);
                button.sprite = clickButtonSprite;
                button.preserveAspect = clickButtonSprite != null;
                button.rectTransform.anchoredPosition = new Vector2(0f, 28f);
                Image gaugeBackground = M3UiFactory.CreateRuntimeImage("GaugeBackground", area, new Vector2(300f, 30f), M3UiFactory.PanelLight);
                gaugeBackground.rectTransform.anchoredPosition = new Vector2(0f, -112f);
                Image gaugeFill = M3UiFactory.CreateRuntimeImage("GaugeFill", gaugeBackground.rectTransform, new Vector2(286f, 18f), M3UiFactory.Lime);
                gaugeFill.type = Image.Type.Filled;
                gaugeFill.fillMethod = Image.FillMethod.Horizontal;
                Text status = M3UiFactory.CreateRuntimeText("GaugeStatus", area, "100%", 22,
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

        private IMinigameModule CreateShootModule(RectTransform area, MinigameDefinition definition)
        {
            bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Player", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootPlayer, M3UiFactory.Cyan);
            Image shot = CreateTemplateImage("ShotTemplate", area, new Vector2(12f, 42f), phase2SpriteLibrary?.ShootProjectile, M3UiFactory.Cyan);
            Image target = CreateTemplateImage("TargetTemplate", area, new Vector2(58f, 58f), phase2SpriteLibrary?.ShootTarget, M3UiFactory.Magenta);
            Text status = StatusText(area, "격추 0");
            ShootMinigameModule module = area.gameObject.AddComponent<ShootMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, shot.gameObject, target.gameObject, status, left, right, vertical, audioService);
            return module;
        }

        private IMinigameModule CreateCatchModule(RectTransform area, MinigameDefinition definition)
        {
            bool vertical = definition.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
            AxisKeys(definition.ControlScheme, out Key left, out Key right);
            Image player = RuntimeSprite("Catcher", area, new Vector2(76f, 48f), phase2SpriteLibrary?.CatchPlayer, M3UiFactory.Cyan);
            Image item = CreateTemplateImage("ItemTemplate", area, new Vector2(44f, 44f), phase2SpriteLibrary?.CatchItem, M3UiFactory.Lime);
            Text status = StatusText(area, "받기 0");
            CatchMinigameModule module = area.gameObject.AddComponent<CatchMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, item.gameObject, status, left, right, vertical, audioService);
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
            Text status = StatusText(area, "활을 충전하세요");
            ArcheryMinigameModule module = area.gameObject.AddComponent<ArcheryMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(bow, area, target.rectTransform, arrow.rectTransform, target, status, ActionKey(definition.ControlScheme), audioService);
            return module;
        }

        private IMinigameModule CreateBalanceModule(RectTransform area, MinigameDefinition definition)
        {
            HorizontalKeys(definition.ControlScheme, out Key left, out Key right);
            Image bar = RuntimeSprite("BalanceBar", area, new Vector2(330f, 34f), phase2SpriteLibrary?.BalanceBar, M3UiFactory.Cyan);
            Image ball = RuntimeSprite("BalanceBall", bar.rectTransform, new Vector2(48f, 48f), phase2SpriteLibrary?.BalanceBall, M3UiFactory.Orange);
            ball.rectTransform.anchoredPosition = new Vector2(0f, 32f);
            Text status = StatusText(area, "균형 100%");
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
            Text status = StatusText(area, "빛나는 목표 안으로");
            EnterTargetMinigameModule module = area.gameObject.AddComponent<EnterTargetMinigameModule>();
            module.SetDefinition(definition);
            module.ConfigureView(area, player.rectTransform, target.rectTransform, target, status, left, right, down, up, audioService);
            return module;
        }

        private static Image RuntimeSprite(string name, RectTransform area, Vector2 size, Sprite sprite, Color color)
        {
            Image image = M3UiFactory.CreateRuntimeImage(name, area, size, color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            return image;
        }

        private static Text StatusText(RectTransform area, string value)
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
            Image image = M3UiFactory.CreateRuntimeImage(name, area, size, color);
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

        private void RefreshCombinationUi()
        {
            if (View.CombinationText != null)
            {
                View.CombinationText.text = string.Join("  ·  ", activeDefinitions.Select(definition => definition.DisplayName));
            }
            if (View.NewCombinationButton != null)
            {
                View.NewCombinationButton.gameObject.SetActive(randomizedSession);
            }
        }

        private void RefreshSettingsUi()
        {
            if (View.SettingsSummary == null || settingsService == null) return;
            View.SettingsSummary.text =
                $"효과음 {Mathf.RoundToInt(settingsService.EffectsVolume * 100f)}% · {(settingsService.EffectsEnabled ? "켜짐" : "꺼짐")}\n" +
                $"고대비 보조 {(settingsService.HighContrast ? "켜짐" : "꺼짐")}\n" +
                $"화면 {(settingsService.Fullscreen ? "전체 화면" : "창 모드")} · {settingsService.ResolutionLabel}";
        }

        private void RefreshCatalogPage()
        {
            if (!randomizedSession || View.CatalogDetailText == null) return;
            View.CatalogDetailText.text = CatalogPages[Mathf.Clamp(catalogIndex, 0, CatalogPages.Length - 1)];
        }

        private void CaptureAndApplyVisualSettings()
        {
            if (View?.Root == null || settingsService == null) return;
            Graphic[] graphics = View.Root.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic graphic in graphics)
            {
                if (graphic == null) continue;
                if (!baseGraphicColors.ContainsKey(graphic)) baseGraphicColors[graphic] = graphic.color;
                Color original = baseGraphicColors[graphic];
                if (!settingsService.HighContrast)
                {
                    graphic.color = original;
                    continue;
                }

                if (graphic is Text)
                {
                    graphic.color = Color.Lerp(original, Color.white, 0.25f);
                    continue;
                }

                if (original.grayscale < 0.25f)
                {
                    graphic.color = new Color(0f, 0f, 0f, original.a);
                    continue;
                }
                float maximum = Mathf.Max(original.r, Mathf.Max(original.g, original.b));
                float scale = maximum <= 0.001f ? 1f : 1f / maximum;
                graphic.color = new Color(original.r * scale, original.g * scale, original.b * scale, original.a);
            }
        }

        private void BindUi()
        {
            View.IntroContinueButton.onClick.AddListener(CompleteIntro);
            View.StartButton.onClick.AddListener(OpenDifficultySelect);
            View.CatalogButton.onClick.AddListener(OpenCatalog);
            View.SettingsButton?.onClick.AddListener(OpenSettings);
            View.DifficultyBackButton.onClick.AddListener(BackFromDifficulty);
            for (int index = 0; index < View.DifficultyButtons.Length; index++)
            {
                int capturedIndex = index;
                View.DifficultyButtons[index].onClick.AddListener(() => SelectDifficulty(capturedIndex));
            }
            View.UnlockSubmitButton.onClick.AddListener(SubmitFinalUnlock);
            View.UnlockCancelButton.onClick.AddListener(CancelFinalUnlock);
            View.RetryButton.onClick.AddListener(Retry);
            View.NewCombinationButton?.onClick.AddListener(NewCombination);
            View.ResultMenuButton.onClick.AddListener(ReturnToMainMenu);
            View.CatalogBackButton.onClick.AddListener(CloseCatalog);
            View.CatalogPreviousButton?.onClick.AddListener(PreviousCatalogPage);
            View.CatalogNextButton?.onClick.AddListener(NextCatalogPage);
            View.SettingsBackButton?.onClick.AddListener(CloseSettings);
            View.VolumeDownButton?.onClick.AddListener(DecreaseVolume);
            View.VolumeUpButton?.onClick.AddListener(IncreaseVolume);
            View.EffectsToggleButton?.onClick.AddListener(ToggleEffects);
            View.ContrastToggleButton?.onClick.AddListener(ToggleHighContrast);
            View.FullscreenToggleButton?.onClick.AddListener(ToggleFullscreen);
            View.ResolutionButton?.onClick.AddListener(CycleResolution);

            foreach (Button button in View.Root.GetComponentsInChildren<Button>(true))
            {
                button.onClick.AddListener(audioService.PlayButtonClick);
            }
        }

        private void ShowOnly(GameObject activeScreen)
        {
            GameObject[] screens =
            {
                View.IntroScreen,
                View.MainMenuScreen,
                View.DifficultyScreen,
                View.SessionScreen,
                View.ResultScreen,
                View.CatalogScreen,
                View.SettingsScreen
            };
            foreach (GameObject screen in screens)
            {
                if (screen != null) screen.SetActive(screen == activeScreen);
            }
        }
    }
}
