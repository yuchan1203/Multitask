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
    [RequireComponent(typeof(MultitaskBootstrap), typeof(GameAudioService))]
    public sealed class M3GameController : MonoBehaviour
    {
        private static readonly float[] TrainingDurations = { 10f, 15f, 20f };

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
        [SerializeField] private string milestoneLabel = "M3 VERTICAL SLICE";
        [SerializeField] private int implementedFamilyCount = 2;

        private readonly List<IMinigameModule> modules = new(RunSession.RequiredSlotCount);
        private MultitaskBootstrap bootstrap;
        private GameAudioService audioService;
        private int trainingSlot;
        private float trainingRemaining;
        private bool waitingForTrainingInput;
        private bool finalUnlocked;

        public M3UiView View { get; private set; }
        public MultitaskBootstrap Bootstrap => bootstrap;
        public IReadOnlyList<IMinigameModule> Modules => modules;
        public IReadOnlyList<DifficultyDefinition> Difficulties => difficultyDefinitions;
        public IReadOnlyList<MinigameDefinition> VerticalSliceDefinitions => verticalSliceDefinitions;
        public int TrainingSlot => trainingSlot;
        public bool WaitingForTrainingInput => waitingForTrainingInput;
        public int ImportedSourceSpriteCount => new[] { dodgePlayerSprite, dodgeProjectileSprite, dodgeHeavySprite, clickButtonSprite }.Count(sprite => sprite != null);
        public int ImportedMovementSpriteCount => new[] { laneBoardSprite, laneHazardSprite, gridPlayerSprite, gridHazardSprite,
            flightPlayerSprite, flightObstacleSprite, jumpPlayerSprite, jumpObstacleSprite }.Count(sprite => sprite != null);
        public string MilestoneLabel => milestoneLabel;

        private void Awake()
        {
            bootstrap = GetComponent<MultitaskBootstrap>();
            audioService = GetComponent<GameAudioService>();
            View = M3UiFactory.Create(transform, milestoneLabel, implementedFamilyCount);
            BuildModules();
            BindUi();
            bootstrap.AppFlow.StateChanged += HandleStateChanged;
            SetDifficultyLabels();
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
            UpdateTraining(Time.deltaTime);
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

        public void StartCurrentTraining()
        {
            if (!waitingForTrainingInput ||
                (bootstrap.AppFlow.CurrentState != AppFlowState.SessionSetup && bootstrap.AppFlow.CurrentState != AppFlowState.Training))
            {
                return;
            }

            waitingForTrainingInput = false;
            if (trainingSlot >= TrainingDurations.Length)
            {
                StartFullRun();
                return;
            }

            bootstrap.StartTrainingSlot(trainingSlot);
            trainingRemaining = TrainingDurations[trainingSlot];
            UpdateInstruction();
        }

        public void SkipTraining()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state != AppFlowState.SessionSetup && state != AppFlowState.Training)
            {
                return;
            }

            if (bootstrap.Session.ActiveTrainingSlot >= 0)
            {
                bootstrap.CompleteTrainingSlot(bootstrap.Session.ActiveTrainingSlot);
            }

            trainingSlot = RunSession.RequiredSlotCount - 1;
            waitingForTrainingInput = false;
            StartFullRun();
        }

        public void Retry()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state != AppFlowState.Success && state != AppFlowState.Failure)
            {
                return;
            }

            bootstrap.RetrySession();
            PrepareTraining();
            ShowOnly(View.SessionScreen);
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
            if (verticalSliceDefinitions.Length != RunSession.RequiredSlotCount || modules.Count != RunSession.RequiredSlotCount)
            {
                throw new InvalidOperationException("The playable scene requires four configured minigame modules.");
            }

            bootstrap.BeginSession(difficulty, verticalSliceDefinitions, modules);
            PrepareTraining();
            ShowOnly(View.SessionScreen);
        }

        private void PrepareTraining()
        {
            trainingSlot = 0;
            trainingRemaining = 0f;
            waitingForTrainingInput = true;
            View.InstructionOverlay.SetActive(true);
            View.SkipTrainingButton.gameObject.SetActive(true);
            UpdateSlotFocus();
            UpdateInstruction();
            UpdateHud();
        }

        private void UpdateTraining(float deltaTime)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Training || waitingForTrainingInput)
            {
                return;
            }

            trainingRemaining -= deltaTime;
            if (trainingRemaining > 0f)
            {
                return;
            }

            bootstrap.CompleteTrainingSlot(trainingSlot);
            trainingSlot++;
            waitingForTrainingInput = true;
            UpdateSlotFocus();
            UpdateInstruction();
        }

        private void StartFullRun()
        {
            bootstrap.StartFullRun();
            waitingForTrainingInput = false;
            View.InstructionOverlay.SetActive(false);
            View.SkipTrainingButton.gameObject.SetActive(false);
            UpdateSlotFocus();
            UpdateHud();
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
            if ((state == AppFlowState.SessionSetup || state == AppFlowState.Training) && waitingForTrainingInput)
            {
                if (bootstrap.Input.WasKeyPressedThisFrame(Key.Enter) || bootstrap.Input.WasKeyPressedThisFrame(Key.NumpadEnter))
                {
                    SkipTraining();
                }
                else if (bootstrap.Input.WasKeyPressedThisFrame(Key.Space))
                {
                    StartCurrentTraining();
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
            View.ResultTitle.text = success ? "성공!" : "다시 도전!";
            View.ResultTitle.color = success ? M3UiFactory.Lime : M3UiFactory.Magenta;
            View.ResultSummary.text = success
                ? $"{bootstrap.Session.Difficulty.DisplayName} 완료 · 남은 HP {Mathf.CeilToInt(bootstrap.Session.Health)}"
                : "한 가지씩 보지 말고 화면 전체의 리듬을 읽어 보세요";
            ShowOnly(View.ResultScreen);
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

            if (bootstrap.AppFlow.CurrentState == AppFlowState.FullRun)
            {
                View.PhaseText.text = "FULL RUN";
                View.TimerText.text = $"{session.RemainingTime:0.0} s";
            }
            else
            {
                View.PhaseText.text = $"연습 {Mathf.Min(trainingSlot + 1, RunSession.RequiredSlotCount)}/4";
                View.TimerText.text = waitingForTrainingInput ? "준비" : $"{Mathf.Max(0f, trainingRemaining):0.0} s";
            }
        }

        private void UpdateInstruction()
        {
            if (trainingSlot >= RunSession.RequiredSlotCount)
            {
                StartFullRun();
                return;
            }

            MinigameDefinition definition = verticalSliceDefinitions[trainingSlot];
            string controlHint = ControlHintFor(definition);
            string instruction = trainingSlot < RunSession.RequiredSlotCount - 1
                ? $"{definition.DisplayName}\n{controlHint}\nSPACE 연습 시작  ·  ENTER 전체 연습 건너뛰기"
                : $"{definition.DisplayName}\n{controlHint}\nSPACE를 누르면 네 게임이 동시에 시작됩니다";
            if (!waitingForTrainingInput && trainingSlot < TrainingDurations.Length)
            {
                instruction = $"연습 {trainingSlot + 1}/4 진행 중\n{trainingRemaining:0.0}초";
            }
            View.InstructionText.text = instruction;
            View.InstructionOverlay.SetActive(true);
        }

        private static string ControlHintFor(MinigameDefinition definition)
        {
            string id = definition?.Id ?? string.Empty;
            if (id.Contains("lane-dodge", StringComparison.Ordinal)) return "A / D로 안전한 칸을 선택하세요";
            if (id.Contains("xy-dodge", StringComparison.Ordinal)) return "방향키로 5×5 격자를 이동하세요";
            if (id.Contains("fly", StringComparison.Ordinal)) return "SPACE로 상승해 장애물 틈을 통과하세요";
            if (id.Contains("jump", StringComparison.Ordinal)) return "ENTER로 장애물을 뛰어넘으세요";
            if (id.Contains("dodge-vertical", StringComparison.Ordinal)) return "W / S로 이동해 투사체를 피하세요";
            if (id.Contains("dodge", StringComparison.Ordinal)) return "← / →로 이동해 투사체를 피하세요";
            if (id.Contains("click-enter", StringComparison.Ordinal)) return "ENTER를 반복해 게이지를 유지하세요";
            if (id.Contains("click", StringComparison.Ordinal)) return "SPACE를 반복해 게이지를 유지하세요";
            return "화면에 표시된 조작으로 버티세요";
        }

        private void UpdateSlotFocus()
        {
            for (int index = 0; index < View.SlotTitles.Length; index++)
            {
                bool focused = bootstrap.AppFlow.CurrentState == AppFlowState.FullRun || index == trainingSlot;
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
            if (verticalSliceDefinitions.Length != RunSession.RequiredSlotCount)
            {
                Debug.LogError($"[MultitaskGameController] Expected four definitions, found {verticalSliceDefinitions.Length}.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                RectTransform area = View.SlotAreas[index];
                MinigameDefinition definition = verticalSliceDefinitions[index];
                View.SlotTitles[index].text = definition.DisplayName;
                modules.Add(CreateModule(index, area, definition));
            }
        }

        private IMinigameModule CreateModule(int index, RectTransform area, MinigameDefinition definition)
        {
            string id = definition.Id;
            if (id.Contains("lane-dodge", StringComparison.Ordinal))
            {
                Image board = M3UiFactory.CreateRuntimeImage("LaneBoard", area, new Vector2(500f, 125f), new Color(1f, 1f, 1f, 0.28f));
                board.sprite = laneBoardSprite;
                board.preserveAspect = laneBoardSprite != null;
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(42f, 42f), M3UiFactory.Cyan);
                Image hazard = CreateTemplateImage("LaneHazardTemplate", area, new Vector2(34f, 46f), laneHazardSprite, M3UiFactory.Magenta);
                LaneDodgeMinigameModule module = area.gameObject.AddComponent<LaneDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, Key.A, Key.D, audioService);
                return module;
            }

            if (id.Contains("xy-dodge", StringComparison.Ordinal))
            {
                CreateGridGuide(area);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(40f, 40f), M3UiFactory.Lime);
                player.sprite = gridPlayerSprite;
                player.preserveAspect = gridPlayerSprite != null;
                Image hazard = CreateTemplateImage("GridHazardTemplate", area, new Vector2(32f, 44f), gridHazardSprite, M3UiFactory.Magenta);
                GridDodgeMinigameModule module = area.gameObject.AddComponent<GridDodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject,
                    Key.LeftArrow, Key.RightArrow, Key.DownArrow, Key.UpArrow, audioService);
                return module;
            }

            if (id.Contains("fly", StringComparison.Ordinal))
            {
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(58f, 48f), Color.white);
                player.sprite = flightPlayerSprite;
                player.preserveAspect = flightPlayerSprite != null;
                Image obstacle = CreateTemplateImage("FlightObstacleTemplate", area, new Vector2(48f, 170f), flightObstacleSprite, M3UiFactory.Magenta);
                FlightMinigameModule module = area.gameObject.AddComponent<FlightMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, Key.Space, audioService);
                return module;
            }

            if (id.Contains("jump", StringComparison.Ordinal))
            {
                Image ground = M3UiFactory.CreateRuntimeImage("Ground", area, new Vector2(700f, 5f), M3UiFactory.PanelLight);
                ground.rectTransform.anchoredPosition = new Vector2(0f, area.rect.yMin + 10f);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(48f, 48f), Color.white);
                player.sprite = jumpPlayerSprite;
                player.preserveAspect = jumpPlayerSprite != null;
                Image obstacle = CreateTemplateImage("JumpObstacleTemplate", area, new Vector2(48f, 44f), jumpObstacleSprite, M3UiFactory.Orange);
                JumpMinigameModule module = area.gameObject.AddComponent<JumpMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, obstacle.gameObject, Key.Enter, audioService);
                return module;
            }

            if (id.Contains("dodge", StringComparison.Ordinal))
            {
                bool vertical = id.Contains("vertical", StringComparison.Ordinal);
                Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(46f, 46f), M3UiFactory.Cyan);
                player.sprite = dodgePlayerSprite;
                player.preserveAspect = dodgePlayerSprite != null;
                Image hazard = CreateTemplateImage("HazardTemplate", area, new Vector2(30f, 42f), dodgeProjectileSprite, M3UiFactory.Magenta);
                DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                module.SetDefinition(definition);
                module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, vertical, audioService, dodgeProjectileSprite, dodgeHeavySprite);
                return module;
            }

            if (id.Contains("click", StringComparison.Ordinal))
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
                    id.Contains("enter", StringComparison.Ordinal) ? "Submit" : "Jump", audioService);
                return module;
            }

            throw new InvalidOperationException($"No runtime module is registered for minigame '{id}'.");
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

        private void BindUi()
        {
            View.IntroContinueButton.onClick.AddListener(CompleteIntro);
            View.StartButton.onClick.AddListener(OpenDifficultySelect);
            View.CatalogButton.onClick.AddListener(OpenCatalog);
            View.DifficultyBackButton.onClick.AddListener(BackFromDifficulty);
            for (int index = 0; index < View.DifficultyButtons.Length; index++)
            {
                int capturedIndex = index;
                View.DifficultyButtons[index].onClick.AddListener(() => SelectDifficulty(capturedIndex));
            }
            View.UnlockSubmitButton.onClick.AddListener(SubmitFinalUnlock);
            View.UnlockCancelButton.onClick.AddListener(CancelFinalUnlock);
            View.SkipTrainingButton.onClick.AddListener(SkipTraining);
            View.RetryButton.onClick.AddListener(Retry);
            View.ResultMenuButton.onClick.AddListener(ReturnToMainMenu);
            View.CatalogBackButton.onClick.AddListener(CloseCatalog);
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
                View.CatalogScreen
            };
            foreach (GameObject screen in screens)
            {
                screen.SetActive(screen == activeScreen);
            }
        }
    }
}
