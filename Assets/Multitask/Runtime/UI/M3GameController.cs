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

        private void Awake()
        {
            bootstrap = GetComponent<MultitaskBootstrap>();
            audioService = GetComponent<GameAudioService>();
            View = M3UiFactory.Create(transform);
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
                throw new InvalidOperationException("M3 requires four configured vertical-slice modules.");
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

            string instruction = trainingSlot switch
            {
                0 => "피하기 · ← → 로 이동\nSPACE 연습 시작  ·  ENTER 전체 연습 건너뛰기",
                1 => "클릭 · SPACE를 반복해 게이지 유지\nSPACE 연습 시작  ·  ENTER 전체 연습 건너뛰기",
                2 => "피하기 · W S 로 이동\nSPACE 연습 시작  ·  ENTER 전체 연습 건너뛰기",
                _ => "클릭 · ENTER를 반복해 게이지 유지\nSPACE를 누르면 네 게임이 동시에 시작됩니다"
            };
            if (!waitingForTrainingInput && trainingSlot < TrainingDurations.Length)
            {
                instruction = $"연습 {trainingSlot + 1}/4 진행 중\n{trainingRemaining:0.0}초";
            }
            View.InstructionText.text = instruction;
            View.InstructionOverlay.SetActive(true);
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
                Debug.LogError($"[M3GameController] Expected four definitions, found {verticalSliceDefinitions.Length}.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                RectTransform area = View.SlotAreas[index];
                View.SlotTitles[index].text = verticalSliceDefinitions[index].DisplayName;
                if (index == 0 || index == 2)
                {
                    Image player = M3UiFactory.CreateRuntimeImage("Player", area, new Vector2(46f, 46f), M3UiFactory.Cyan);
                    player.sprite = dodgePlayerSprite;
                    player.preserveAspect = dodgePlayerSprite != null;
                    Image hazard = M3UiFactory.CreateRuntimeImage("HazardTemplate", area, new Vector2(30f, 42f), M3UiFactory.Magenta);
                    hazard.sprite = dodgeProjectileSprite;
                    hazard.preserveAspect = dodgeProjectileSprite != null;
                    hazard.gameObject.SetActive(false);
                    DodgeMinigameModule module = area.gameObject.AddComponent<DodgeMinigameModule>();
                    module.SetDefinition(verticalSliceDefinitions[index]);
                    module.ConfigureView(area, player.rectTransform, player, hazard.gameObject, index == 2, audioService, dodgeProjectileSprite, dodgeHeavySprite);
                    modules.Add(module);
                }
                else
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
                    Image confetti = M3UiFactory.CreateRuntimeImage("ConfettiTemplate", area, new Vector2(13f, 22f), M3UiFactory.Cyan);
                    confetti.gameObject.SetActive(false);
                    ClickGaugeMinigameModule module = area.gameObject.AddComponent<ClickGaugeMinigameModule>();
                    module.SetDefinition(verticalSliceDefinitions[index]);
                    module.ConfigureView(area, button.rectTransform, gaugeFill, status, confetti.gameObject, index == 1 ? "Jump" : "Submit", audioService);
                    modules.Add(module);
                }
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
