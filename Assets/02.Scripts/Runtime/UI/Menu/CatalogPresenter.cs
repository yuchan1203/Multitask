using System;
using System.Collections.Generic;
using System.Text;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Progress;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Catalog screen (GAME_DESIGN_SPEC §6.3): a list of the eleven families on the left, the chosen family's loop
    /// video, control group colour and description on the right.
    /// </summary>
    public sealed class CatalogPresenter
    {
        private static readonly string[] SectionLabels = { "조작", "목표", "위험" };

        private readonly UiView view;
        private readonly MultitaskBootstrap bootstrap;
        private readonly GameAudioService audioService;
        private readonly Action<UiScreen, Action> showScreen;
        private readonly CatalogDefinition catalog;
        private readonly Func<IReadOnlyList<MinigameDefinition>> variants;
        private readonly CatalogVideoPlayer video;
        private readonly bool randomizedSession;
        private int catalogIndex;

        public CatalogPresenter(
            UiView view,
            MultitaskBootstrap bootstrap,
            GameAudioService audioService,
            bool randomizedSession,
            CatalogDefinition catalog,
            Func<IReadOnlyList<MinigameDefinition>> variants,
            CatalogVideoPlayer video,
            Action<UiScreen, Action> showScreen)
        {
            this.showScreen = showScreen;
            this.view = view;
            this.bootstrap = bootstrap;
            this.audioService = audioService;
            this.randomizedSession = randomizedSession;
            this.catalog = catalog;
            this.variants = variants;
            this.video = video;
        }

        public void Open()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Catalog);
            catalogIndex = 0;
            showScreen(UiScreen.Catalog, RefreshPage);
        }

        public void Close()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Catalog)
            {
                return;
            }

            if (video != null) video.Stop();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            showScreen(UiScreen.MainMenu, null);
        }

        public void PreviousPage()
        {
            int count = PageCount;
            if (count > 0) SelectPage((catalogIndex + count - 1) % count);
        }

        public void NextPage()
        {
            int count = PageCount;
            if (count > 0) SelectPage((catalogIndex + 1) % count);
        }

        public void SelectPage(int index)
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            if (index < 0 || index >= PageCount || index == catalogIndex) return;
            catalogIndex = index;
            RefreshPage();
            audioService.PlayCatalogPage();
        }

        private int PageCount => catalog != null ? catalog.PageCount : 0;

        public int CurrentIndex => catalogIndex;
        public string CurrentFamilyId => catalog != null ? catalog.GetFamilyId(catalogIndex) : string.Empty;
        public string CurrentFamilyName => catalog != null ? catalog.GetFamilyName(catalogIndex) : string.Empty;

        public void RefreshCurrentPage() => RefreshPage();

        private void RefreshPage()
        {
            if (!randomizedSession || view.CatalogDetailText == null) return;
            int count = PageCount;
            int index = Mathf.Clamp(catalogIndex, 0, Mathf.Max(0, count - 1));
            IReadOnlyList<MinigameDefinition> definitions = variants?.Invoke();
            RefreshRows(count, index, definitions);

            string familyId = catalog != null ? catalog.GetFamilyId(index) : string.Empty;
            CatalogControlGroup group = CatalogControlGroups.Of(familyId, definitions);
            ShowShape(view.CatalogHeaderShapes, 0, group);
            SetText(view.CatalogHeaderTitle, catalog != null ? catalog.GetFamilyName(index) : string.Empty);
            string position = $"{index + 1:00} / {count:00}";
            SetText(view.CatalogHeaderInfo, CatalogControlGroups.HasVerticalVariant(familyId, definitions) ? $"세로 변형 있음   |   {position}" : position);
            string body = catalog != null ? catalog.GetDescription(index) : string.Empty;
            view.CatalogDetailText.text = RuntimeFontProvider.FormatForDisplay(
                FormatDetail(body.Replace("{ACTION_KEYS}", ActionKeyMap.ActionPairHint())));

            if (video != null)
            {
                Color empty = MinigameThemeColors.SlotBackground(CatalogControlGroups.KindOf(familyId, definitions));
                video.Show(view.CatalogVideoImage, view.CatalogVideoFallback, familyId, empty);
            }
        }

        private void RefreshRows(int count, int selected, IReadOnlyList<MinigameDefinition> definitions)
        {
            if (view.CatalogRows == null) return;
            for (int row = 0; row < view.CatalogRows.Length; row++)
            {
                Button button = view.CatalogRows[row];
                if (button == null) continue;
                bool used = row < count;
                button.gameObject.SetActive(used);
                if (!used) continue;
                bool chosen = row == selected;
                string familyId = catalog.GetFamilyId(row);
                Paint(At(view.CatalogRowBorders, row), chosen ? MenuTheme.Ink : Color.clear);
                Paint(At(view.CatalogRowFills, row), chosen ? MenuTheme.Green : MenuTheme.Block);
                ShowShape(view.CatalogRowShapes, row * 3, CatalogControlGroups.Of(familyId, definitions));
                SetText(At(view.CatalogRowNames, row), catalog.GetFamilyName(row));
            }
        }

        /// <summary>
        /// Catalog description without its first line (the "NN / 11 name" heading, now in the header), with the
        /// 조작/목표/위험 labels in bold.
        /// </summary>
        public static string FormatDetail(string description)
        {
            if (string.IsNullOrEmpty(description)) return string.Empty;
            string[] lines = description.Replace("\r", string.Empty).Split('\n');
            var builder = new StringBuilder();
            for (int line = 1; line < lines.Length; line++)
            {
                string text = lines[line].Trim();
                if (text.Length == 0) continue;
                foreach (string label in SectionLabels)
                {
                    if (!text.StartsWith(label, StringComparison.Ordinal)) continue;
                    text = $"<b>{label}</b>   {text.Substring(label.Length).Trim()}";
                    break;
                }

                if (builder.Length > 0) builder.Append('\n');
                builder.Append(text);
            }

            return builder.ToString();
        }

        /// <summary>Shows the mark of <paramref name="group"/> among the three shapes that start at <paramref name="first"/>.</summary>
        private static void ShowShape(GameObject[] shapes, int first, CatalogControlGroup group)
        {
            if (shapes == null) return;
            for (int shape = 0; shape < 3; shape++)
            {
                int index = first + shape;
                if (index < shapes.Length && shapes[index] != null) shapes[index].SetActive(shape == (int)group);
            }
        }

        private void Paint(Graphic graphic, Color color)
        {
            if (graphic == null) return;
            graphic.color = color;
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
