using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multitask.UI
{
    /// <summary>
    /// Single-game practice opened from the catalog: HP 100, every hit costs 1, no time limit,
    /// quit any time. Never touches play/clear counts or best records.
    /// </summary>
    public sealed class PracticeController
    {
        private readonly MultitaskBootstrap bootstrap;
        private readonly UiView view;
        private readonly GameUiPresenter uiPresenter;
        private readonly MinigameModuleRegistry moduleRegistry;
        private readonly Func<IReadOnlyList<MinigameDefinition>> getVariants;
        private readonly Action<Action> showGameScene;
        private readonly Action<AppFlowState> showMenuScene;
        private readonly System.Random random = new();
        private DifficultyDefinition practiceDifficulty;
        private PracticeOption[] options = Array.Empty<PracticeOption>();
        private IReadOnlyList<MinigameDefinition> familyVariants = Array.Empty<MinigameDefinition>();
        private string familyName = string.Empty;
        private int chosenOption = -1;
        private IMinigameModule module;

        public PracticeController(
            MultitaskBootstrap bootstrap,
            UiView view,
            GameUiPresenter uiPresenter,
            MinigameModuleRegistry moduleRegistry,
            Func<IReadOnlyList<MinigameDefinition>> getVariants,
            Action<Action> showGameScene,
            Action<AppFlowState> showMenuScene)
        {
            this.showGameScene = showGameScene;
            this.showMenuScene = showMenuScene;
            this.bootstrap = bootstrap;
            this.view = view;
            this.uiPresenter = uiPresenter;
            this.moduleRegistry = moduleRegistry;
            this.getVariants = getVariants;
        }

        public bool IsSetupOpen => view.PracticeSetupPanel != null && view.PracticeSetupPanel.activeSelf;
        public bool IsActive => bootstrap.AppFlow.CurrentState == AppFlowState.Practice;
        public bool IsPlaying => IsActive && module != null && module.IsRunning;
        public bool IsFinished => IsActive && view.PracticeResultPanel != null && view.PracticeResultPanel.activeSelf;
        public float Health { get; private set; }
        public float Elapsed { get; private set; }
        public MinigameDefinition Definition { get; private set; }
        public IReadOnlyList<PracticeOption> Options => options;
        public IMinigameModule Module => module;

        public void OpenSetup(string familyId, string displayName)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Catalog || string.IsNullOrEmpty(familyId))
            {
                return;
            }

            familyName = displayName ?? string.Empty;
            familyVariants = (getVariants() ?? Array.Empty<MinigameDefinition>())
                .Where(variant => variant != null && variant.FamilyId == familyId)
                .ToArray();
            if (familyVariants.Count == 0)
            {
                return;
            }

            options = PracticeOptions.For(familyVariants);
            view.PracticeSetupTitle.text = RuntimeFontProvider.FormatForDisplay($"{familyName} 연습 | 조작 선택");
            for (int index = 0; index < view.PracticeOptionButtons.Length; index++)
            {
                Button button = view.PracticeOptionButtons[index];
                bool available = index < options.Length && (options[index].IsRandom || options[index].Variant != null);
                button.interactable = available;
                SetButtonLabel(button, index < options.Length ? options[index].Label : "-");
            }

            view.PracticeSetupPanel.SetActive(true);
            view.PracticeSetupPanel.transform.SetAsLastSibling();
        }

        public void CloseSetup()
        {
            if (view.PracticeSetupPanel != null) view.PracticeSetupPanel.SetActive(false);
        }

        public void Begin(int optionIndex)
        {
            if (!IsSetupOpen || optionIndex < 0 || optionIndex >= options.Length ||
                bootstrap.AppFlow.CurrentState != AppFlowState.Catalog)
            {
                return;
            }

            chosenOption = optionIndex;
            CloseSetup();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Practice);
            showGameScene(() =>
            {
                if (IsActive) StartRound();
            });
        }

        public void Restart()
        {
            if (!IsActive || chosenOption < 0)
            {
                return;
            }

            StartRound();
        }

        /// <summary>Ends practice and goes back to the catalog (or the main menu), reloading Menu.unity.</summary>
        public void Quit(bool toMainMenu = false)
        {
            if (!IsActive)
            {
                return;
            }

            Teardown();
            AppFlowState target = toMainMenu ? AppFlowState.MainMenu : AppFlowState.Catalog;
            bootstrap.AppFlow.TransitionOrThrow(target);
            showMenuScene(target);
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying)
            {
                return;
            }

            Elapsed += Mathf.Max(0f, deltaTime);
            RefreshHud();
        }

        public void ApplyDamage(float _)
        {
            if (!IsPlaying)
            {
                return;
            }

            Health = Mathf.Max(0f, Health - PracticeOptions.DamagePerHit);
            RefreshHud();
            if (Health <= 0f)
            {
                Finish();
            }
        }

        public void ApplyHeal(float amount)
        {
            if (!IsPlaying || amount <= 0f)
            {
                return;
            }

            Health = Mathf.Min(PracticeOptions.StartingHealth, Health + amount);
            RefreshHud();
        }

        private void StartRound()
        {
            Teardown();
            Definition = PracticeOptions.Resolve(options[chosenOption], familyVariants, random);
            if (Definition == null)
            {
                Quit();
                return;
            }

            practiceDifficulty ??= CreatePracticeDifficulty();
            Health = PracticeOptions.StartingHealth;
            Elapsed = 0f;
            view.PracticeResultPanel.SetActive(false);
            Color theme = MinigameThemeColors.SlotBackground(Definition.ModuleKind);
            view.PracticeSlotPanel.color = theme;
            Image fill = view.PracticeArea.GetComponent<Image>();
            if (fill != null) fill.color = theme;
            view.PracticeFlash?.SetBasePanelColor(theme);
            view.PracticeTitleText.text = RuntimeFontProvider.FormatForDisplay(
                $"연습 | {MinigameControlUtility.ResolvedDisplayName(Definition)}");

            Canvas.ForceUpdateCanvases();
            module = moduleRegistry.Create(0, view.PracticeArea, Definition);
            module.Initialize(new MinigameContext(PracticeOptions.SlotIndex, practiceDifficulty, bootstrap.Input, bootstrap.Events,
                bootstrap.Coordinates, bootstrap.Pool, ApplyDamage, ApplyHeal));
            module.StartGame();
            RefreshHud();
        }

        private void Finish()
        {
            module?.StopGame();
            view.PracticeResultText.text = RuntimeFontProvider.FormatForDisplay(
                $"연습 종료\n버틴 시간 {Elapsed:0.0}초");
            view.PracticeResultPanel.SetActive(true);
            view.PracticeResultPanel.transform.SetAsLastSibling();
        }

        private void Teardown()
        {
            if (module != null)
            {
                module.StopGame();
                module = null;
            }

            RectTransform area = view.PracticeArea;
            if (area == null)
            {
                return;
            }

            bootstrap.Pool?.ReleaseTemplatesUnder(area);
            foreach (MinigameModuleBase component in area.GetComponents<MinigameModuleBase>()) Object.Destroy(component);
            for (int child = area.childCount - 1; child >= 0; child--) Object.Destroy(area.GetChild(child).gameObject);
        }

        private void RefreshHud()
        {
            float normalized = Health / PracticeOptions.StartingHealth;
            view.PracticeHealthText.text = RuntimeFontProvider.FormatForDisplay($"HP {Mathf.CeilToInt(Health)} / {PracticeOptions.StartingHealth:0}");
            if (view.PracticeHealthBar != null)
            {
                view.PracticeHealthBar.SetNormalized(normalized);
                view.PracticeHealthBar.Color = Color.Lerp(UiFactory.Magenta, UiFactory.Lime, normalized);
            }

            view.PracticeTimerText.text = $"{Elapsed:0.0} s";
        }

        private static DifficultyDefinition CreatePracticeDifficulty()
        {
            DifficultyDefinition difficulty = ScriptableObject.CreateInstance<DifficultyDefinition>();
            difficulty.name = "Practice";
            difficulty.hideFlags = HideFlags.DontSave;
            difficulty.Configure(1, "연습", PracticeOptions.StartingHealth, 1f);
            return difficulty;
        }

        private static void SetButtonLabel(Button button, string label)
        {
            TMPro.TMP_Text text = button != null ? button.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (text != null)
            {
                text.text = RuntimeFontProvider.FormatForDisplay(label);
            }
        }
    }
}
