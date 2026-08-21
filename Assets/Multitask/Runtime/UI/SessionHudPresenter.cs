using System;
using System.Collections.Generic;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Session;
using UnityEngine;

namespace Multitask.UI
{
    public sealed class SessionHudPresenter
    {
        private readonly M3UiView view;
        private readonly MultitaskBootstrap bootstrap;
        private readonly Func<bool> waitingForStageStart;

        public SessionHudPresenter(M3UiView view, MultitaskBootstrap bootstrap, Func<bool> waitingForStageStart)
        {
            this.view = view;
            this.bootstrap = bootstrap;
            this.waitingForStageStart = waitingForStageStart;
        }

        public void UpdateHud()
        {
            RunSession session = bootstrap.Session;
            if (session?.Difficulty == null || view == null)
            {
                return;
            }

            float maximumHealth = session.Difficulty.StartingHealth;
            view.HealthFill.fillAmount = maximumHealth <= 0f ? 0f : session.Health / maximumHealth;
            view.HealthFill.color = Color.Lerp(M3UiFactory.Magenta, M3UiFactory.Lime, view.HealthFill.fillAmount);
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
            string instruction = $"게임 {nextGameIndex + 1} 추가\n{definition.DisplayName}\n{controlHint}\n표시된 조작 키를 누르고 시작하세요";
            view.InstructionText.text = RuntimeFontProvider.FormatForDisplay(instruction);
            if (view.InstructionKeyText != null)
            {
                view.InstructionKeyText.text = RuntimeFontProvider.FormatForDisplay(KeycapLabelFor(definition.ControlScheme));
            }
            view.InstructionOverlay.SetActive(waitingForStageStart());
        }

        public void UpdateSlotFocus()
        {
            for (int index = 0; index < view.SlotTitles.Length; index++)
            {
                bool focused = index < bootstrap.Session.ActiveGameCount ||
                    (bootstrap.AppFlow.CurrentState == AppFlowState.StageIntroduction && index == bootstrap.Session.NextGameIndex);
                view.SlotTitles[index].color = focused ? M3UiFactory.Cyan : M3UiFactory.Muted;
            }
        }

        public static string KeycapLabelFor(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.RightShiftAction => "R SHIFT",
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
            if (definition != null && !string.IsNullOrWhiteSpace(definition.ControlHint)) return definition.ControlHint;
            string id = definition?.Id ?? string.Empty;
            if (id.Contains("lane-dodge", StringComparison.Ordinal)) return "표시된 방향키 또는 WASD로 안전한 칸을 선택하세요";
            if (id.Contains("xy-dodge", StringComparison.Ordinal)) return "방향키로 5 x 5 격자를 이동하세요";
            if (id.Contains("fly", StringComparison.Ordinal)) return "RIGHT SHIFT로 상승하세요";
            if (id.Contains("jump", StringComparison.Ordinal)) return "RIGHT SHIFT로 장애물을 뛰어넘으세요";
            if (id.Contains("dodge-vertical", StringComparison.Ordinal)) return "W / S로 이동해 투사체를 피하세요";
            if (id.Contains("dodge", StringComparison.Ordinal)) return "좌우 방향키로 이동해 투사체를 피하세요";
            if (id.Contains("click-right-shift", StringComparison.Ordinal)) return "RIGHT SHIFT를 반복해 게이지를 유지하세요";
            return "화면에 표시된 조작으로 버티세요";
        }
    }
}
