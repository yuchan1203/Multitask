using System;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Settings screen (GAME_DESIGN_SPEC §14): a list of a few pages on the left and the chosen page's controls on
    /// the right. Only page selection lives here; the controls themselves are refreshed by <see cref="GameUiPresenter"/>.
    /// </summary>
    public sealed class SettingsPresenter
    {
        /// <summary>The pages, in list order. Adding one here (and its builder in UiFactory) adds a list row.</summary>
        public static readonly string[] PageNames = { "소리·화면", "조작", "계정 코드", "bluepixel 계정" };

        public static int PageCount => PageNames.Length;

        private readonly UiView view;
        private int pageIndex;

        public SettingsPresenter(UiView view)
        {
            this.view = view;
        }

        public int CurrentIndex => pageIndex;

        /// <summary>Back to the first page (the screen always opens there).</summary>
        public void Reset()
        {
            pageIndex = 0;
            Refresh();
        }

        public void PreviousPage() => SelectPage((pageIndex + PageCount - 1) % PageCount);

        public void NextPage() => SelectPage((pageIndex + 1) % PageCount);

        /// <summary>Selects a page; returns whether the page changed.</summary>
        public bool SelectPage(int index)
        {
            if (index < 0 || index >= PageCount || index == pageIndex) return false;
            pageIndex = index;
            Refresh();
            return true;
        }

        public void Refresh()
        {
            if (view == null) return;
            if (view.SettingsPages != null)
            {
                for (int page = 0; page < view.SettingsPages.Length; page++)
                {
                    if (view.SettingsPages[page] != null) view.SettingsPages[page].SetActive(page == pageIndex);
                }
            }

            if (view.SettingsRows != null)
            {
                for (int row = 0; row < view.SettingsRows.Length; row++)
                {
                    bool chosen = row == pageIndex;
                    Paint(At(view.SettingsRowBorders, row), chosen ? MenuTheme.Ink : Color.clear);
                    Paint(At(view.SettingsRowFills, row), chosen ? MenuTheme.Blue : MenuTheme.Block);
                    SetText(At(view.SettingsRowNames, row), PageNames[Mathf.Min(row, PageNames.Length - 1)]);
                }
            }

            SetText(view.SettingsHeaderTitle, PageNames[pageIndex]);
            SetText(view.SettingsHeaderInfo, $"{pageIndex + 1:00} / {PageCount:00}");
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
