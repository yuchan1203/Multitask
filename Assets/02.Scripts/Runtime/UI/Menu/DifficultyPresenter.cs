using System;
using System.Collections.Generic;
using Multitask.Data;
using Multitask.Progress;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Difficulty screen (GAME_DESIGN_SPEC §11): a list of the difficulties on the left; the chosen one's rules,
    /// counts and records on the right. Choosing only picks; starting is the yellow button or Enter.
    /// </summary>
    public sealed class DifficultyPresenter
    {
        private readonly UiView view;
        private readonly PlayerAccountStore accountStore;
        private readonly Func<IReadOnlyList<DifficultyDefinition>> definitions;
        private int selected;

        public DifficultyPresenter(UiView view, PlayerAccountStore accountStore, Func<IReadOnlyList<DifficultyDefinition>> definitions)
        {
            this.view = view;
            this.accountStore = accountStore;
            this.definitions = definitions;
        }

        public int SelectedIndex => selected;

        public DifficultyDefinition Selected => At(selected);

        public bool IsSelectedUnlocked => Selected != null && IsUnlocked(Selected);

        /// <summary>Opens on the hardest difficulty the player has unlocked, the one they most likely want next.</summary>
        public void OpenAtHighestUnlocked()
        {
            selected = 0;
            IReadOnlyList<DifficultyDefinition> list = definitions();
            for (int index = 0; list != null && index < list.Count; index++)
            {
                if (list[index] != null && IsUnlocked(list[index])) selected = index;
            }

            Refresh();
        }

        /// <summary>Picks a difficulty; returns whether the pick changed.</summary>
        public bool Select(int index)
        {
            IReadOnlyList<DifficultyDefinition> list = definitions();
            if (list == null || index < 0 || index >= list.Count || list[index] == null || index == selected) return false;
            selected = index;
            Refresh();
            return true;
        }

        public bool Previous() => Select(Wrap(selected - 1));

        public bool Next() => Select(Wrap(selected + 1));

        public void Refresh()
        {
            IReadOnlyList<DifficultyDefinition> list = definitions();
            int count = list != null ? list.Count : 0;
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, count - 1));
            RefreshRows(list, count);
            RefreshDetail(list);
        }

        private void RefreshRows(IReadOnlyList<DifficultyDefinition> list, int count)
        {
            if (view.DifficultyRows == null) return;
            for (int row = 0; row < view.DifficultyRows.Length; row++)
            {
                Button button = view.DifficultyRows[row];
                if (button == null) continue;
                bool used = row < count && list[row] != null;
                button.gameObject.SetActive(used);
                if (!used) continue;
                bool chosen = row == selected;
                bool locked = !IsUnlocked(list[row]);
                Paint(At(view.DifficultyRowBorders, row), chosen ? MenuTheme.Ink : Color.clear);
                // The chosen row is the screen colour; a locked row that is not chosen is paper with muted text (§17.2).
                Paint(At(view.DifficultyRowFills, row), chosen ? MenuTheme.Red : locked ? MenuTheme.Paper : MenuTheme.Block);
                TMPro.TMP_Text name = At(view.DifficultyRowNames, row);
                if (name != null)
                {
                    name.text = RuntimeFontProvider.FormatForDisplay(locked ? $"{list[row].DisplayName}  잠김" : list[row].DisplayName);
                    name.color = locked && !chosen ? MenuTheme.MutedInk : MenuTheme.Ink;
                }
            }
        }

        private void RefreshDetail(IReadOnlyList<DifficultyDefinition> list)
        {
            DifficultyDefinition difficulty = Selected;
            bool unlocked = difficulty != null && IsUnlocked(difficulty);
            SetText(view.DifficultyHeaderTitle, difficulty != null ? difficulty.DisplayName : "준비 중");
            int count = list != null ? list.Count : 0;
            string position = $"{selected + 1} / {count}";
            SetText(view.DifficultyHeaderInfo, unlocked || difficulty == null ? position : $"잠김   |   {position}");
            if (view.DifficultyStartButton != null) view.DifficultyStartButton.interactable = unlocked;
            if (view.DifficultyDetailText == null) return;
            if (difficulty == null)
            {
                SetText(view.DifficultyDetailText, string.Empty);
            }
            else if (!unlocked)
            {
                string previous = selected > 0 && list[selected - 1] != null ? list[selected - 1].DisplayName : string.Empty;
                SetText(view.DifficultyDetailText, DifficultyProgressPresentation.FormatLockedDetail(difficulty, previous));
            }
            else
            {
                int id = difficulty.SourceId;
                SetText(view.DifficultyDetailText, DifficultyProgressPresentation.FormatDetail(
                    difficulty,
                    accountStore != null ? accountStore.Plays(id) : 0,
                    accountStore != null ? accountStore.Clears(id) : 0,
                    accountStore != null ? accountStore.BestClearHealth(id) : 0f,
                    accountStore != null ? accountStore.BestSeconds(id) : 0f));
            }
        }

        private bool IsUnlocked(DifficultyDefinition difficulty)
        {
            return accountStore != null ? accountStore.IsUnlocked(difficulty.SourceId) : difficulty.SourceId <= 1;
        }

        private DifficultyDefinition At(int index)
        {
            IReadOnlyList<DifficultyDefinition> list = definitions();
            return list != null && index >= 0 && index < list.Count ? list[index] : null;
        }

        private int Wrap(int index)
        {
            IReadOnlyList<DifficultyDefinition> list = definitions();
            int count = list != null ? list.Count : 0;
            return count == 0 ? 0 : (index % count + count) % count;
        }

        private static void Paint(Graphic graphic, Color color)
        {
            if (graphic != null) graphic.color = color;
        }

        private static void SetText(TMPro.TMP_Text text, string value)
        {
            if (text != null) text.text = RuntimeFontProvider.FormatForDisplay(value ?? string.Empty);
        }

        private static T At<T>(T[] items, int index) where T : class
        {
            return items != null && index < items.Length ? items[index] : null;
        }
    }
}
