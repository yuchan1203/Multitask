using System;
using System.Collections.Generic;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Progress;
using Multitask.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    public sealed class SessionHudPresenter
    {
        private readonly M3UiView view;
        private readonly MultitaskBootstrap bootstrap;
        private readonly Func<bool> waitingForStageStart;
        private readonly Func<IReadOnlyList<MinigameDefinition>> getActiveDefinitions;

        public SessionHudPresenter(
            M3UiView view,
            MultitaskBootstrap bootstrap,
            Func<bool> waitingForStageStart,
            Func<IReadOnlyList<MinigameDefinition>> getActiveDefinitions)
        {
            this.view = view;
            this.bootstrap = bootstrap;
            this.waitingForStageStart = waitingForStageStart;
            this.getActiveDefinitions = getActiveDefinitions;
        }

        public void Dispose()
        {
        }

        public void UpdateHud()
        {
            RunSession session = bootstrap.Session;
            if (session?.Difficulty == null || view == null)
            {
                return;
            }

            float maximumHealth = session.Difficulty.StartingHealth;
            float normalized = maximumHealth <= 0f ? 0f : session.Health / maximumHealth;
            if (view.HealthBar != null)
            {
                view.HealthBar.SetNormalized(normalized);
                view.HealthBar.Color = Color.Lerp(M3UiFactory.Magenta, M3UiFactory.Lime, normalized);
            }
            else if (view.HealthFill != null)
            {
                view.HealthFill.fillAmount = normalized;
                view.HealthFill.color = Color.Lerp(M3UiFactory.Magenta, M3UiFactory.Lime, normalized);
            }

            view.HealthText.text = $"HP {Mathf.CeilToInt(session.Health)} / {Mathf.CeilToInt(maximumHealth)}";
            if (bootstrap.AppFlow.CurrentState == AppFlowState.StageRunning)
            {
                view.PhaseText.text = $"게임 {session.ActiveGameCount}/4";
                view.TimerText.text = $"{session.RemainingTime:0.0} s";
            }
            else
            {
                view.PhaseText.text = $"게임 {session.NextGameIndex + 1}/4 준비";
                view.TimerText.text = "준비";
            }
        }

        public void UpdateInstruction(IReadOnlyList<MinigameDefinition> activeDefinitions)
        {
            int nextGameIndex = bootstrap.Session.NextGameIndex;
            if (nextGameIndex < 0 || nextGameIndex >= RunSession.RequiredSlotCount)
            {
                return;
            }

            MinigameDefinition definition = activeDefinitions[nextGameIndex];
            string controlHint = ControlHintFor(definition);
            string instruction = $"게임 {nextGameIndex + 1} 추가\n{MinigameControlUtility.ResolvedDisplayName(definition)}\n{controlHint}\n표시된 조작 키를 누르고 시작하세요";
            view.InstructionText.text = RuntimeFontProvider.FormatForDisplay(instruction);
            if (view.InstructionKeyText != null)
            {
                view.InstructionKeyText.text = RuntimeFontProvider.FormatForDisplay(KeycapLabelFor(definition.ControlScheme));
            }
            view.InstructionOverlay.SetActive(waitingForStageStart());
            PositionInstructionOverlay(nextGameIndex);
            UpdateSlotCovers();
            UpdateSlotTitles();
        }

        private void PositionInstructionOverlay(int slotIndex)
        {
            if (view.InstructionOverlay == null || slotIndex < 0 || slotIndex >= RunSession.RequiredSlotCount)
            {
                return;
            }

            RectTransform rect = view.InstructionOverlay.GetComponent<RectTransform>();
            if (rect == null)
            {
                return;
            }

            SessionScreenLayout.GetInstructionOverlayBounds(slotIndex, out Vector2 overlayMin, out Vector2 overlayMax);
            rect.anchorMin = overlayMin;
            rect.anchorMax = overlayMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public void UpdateSlotCovers()
        {
            if (view.SlotCovers == null)
            {
                return;
            }

            bool intro = waitingForStageStart();
            int activeCount = bootstrap.Session?.ActiveGameCount ?? 0;
            for (int index = 0; index < view.SlotCovers.Length; index++)
            {
                GameObject cover = view.SlotCovers[index];
                if (cover == null)
                {
                    continue;
                }

                cover.SetActive(intro || index >= activeCount);
            }
        }

        public void UpdateSlotTitles()
        {
            if (view.SlotTitles == null)
            {
                return;
            }

            bool intro = waitingForStageStart();
            int activeCount = bootstrap.Session?.ActiveGameCount ?? 0;
            IReadOnlyList<MinigameDefinition> definitions = getActiveDefinitions();
            for (int index = 0; index < view.SlotTitles.Length; index++)
            {
                TMP_Text title = view.SlotTitles[index];
                if (title == null)
                {
                    continue;
                }

                bool revealed = !intro && index < activeCount &&
                    definitions != null && index < definitions.Count && definitions[index] != null;
                title.text = revealed
                    ? RuntimeFontProvider.FormatForDisplay(MinigameControlUtility.ResolvedDisplayName(definitions[index]))
                    : RuntimeFontProvider.FormatForDisplay($"게임 {index + 1}");
            }
        }

        public void UpdateSlotFocus()
        {
            if (view.SlotTitles == null)
            {
                return;
            }

            for (int index = 0; index < view.SlotTitles.Length; index++)
            {
                if (view.SlotTitles[index] != null)
                {
                    view.SlotTitles[index].color = M3UiFactory.SlotTitle;
                }
            }
        }

        public static string KeycapLabelFor(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.RightShiftAction => ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey),
                MinigameControlScheme.SpaceAction => ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey),
                MinigameControlScheme.WasdHorizontal => "A     D",
                MinigameControlScheme.WasdVertical => "W     S",
                MinigameControlScheme.WasdTwoAxis => "W A S D",
                MinigameControlScheme.ArrowHorizontal => "LEFT   RIGHT",
                MinigameControlScheme.ArrowVertical => "UP   DOWN",
                MinigameControlScheme.ArrowTwoAxis => "ARROW KEYS",
                _ => "-"
            };
        }

        private static string ControlHintFor(MinigameDefinition definition)
        {
            return definition == null ? "-" : MinigameControlUtility.ResolvedControlHint(definition);
        }
    }
}
