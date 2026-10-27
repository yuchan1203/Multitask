using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Progress;
using UnityEngine;

namespace Multitask.UI
{
    public sealed class CatalogPresenter
    {
        private readonly UiView view;
        private readonly MultitaskBootstrap bootstrap;
        private readonly GameAudioService audioService;
        private readonly GameUiPresenter uiPresenter;
        private readonly CatalogDefinition catalog;
        private readonly bool randomizedSession;
        private int catalogIndex;

        public CatalogPresenter(
            UiView view,
            MultitaskBootstrap bootstrap,
            GameAudioService audioService,
            GameUiPresenter uiPresenter,
            bool randomizedSession,
            CatalogDefinition catalog)
        {
            this.view = view;
            this.bootstrap = bootstrap;
            this.audioService = audioService;
            this.uiPresenter = uiPresenter;
            this.randomizedSession = randomizedSession;
            this.catalog = catalog;
        }

        public void Open()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Catalog);
            catalogIndex = 0;
            RefreshPage();
            uiPresenter.ShowOnly(view.CatalogScreen);
        }

        public void Close()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Catalog)
            {
                return;
            }

            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            uiPresenter.ShowOnly(view.MainMenuScreen);
        }

        public void PreviousPage()
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            int count = PageCount;
            if (count <= 0) return;
            catalogIndex = (catalogIndex + count - 1) % count;
            RefreshPage();
            audioService.PlayCatalogPage();
        }

        public void NextPage()
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            int count = PageCount;
            if (count <= 0) return;
            catalogIndex = (catalogIndex + 1) % count;
            RefreshPage();
            audioService.PlayCatalogPage();
        }

        private int PageCount => catalog != null ? catalog.PageCount : 0;

        public string CurrentFamilyId => catalog != null ? catalog.GetFamilyId(catalogIndex) : string.Empty;
        public string CurrentFamilyName => catalog != null ? catalog.GetFamilyName(catalogIndex) : string.Empty;

        public void RefreshCurrentPage() => RefreshPage();

        private void RefreshPage()
        {
            if (!randomizedSession || view.CatalogDetailText == null) return;
            string body = catalog != null
                ? catalog.GetDescription(Mathf.Clamp(catalogIndex, 0, Mathf.Max(0, PageCount - 1)))
                : string.Empty;
            view.CatalogDetailText.text = RuntimeFontProvider.FormatForDisplay(
                body.Replace("{ACTION_KEYS}", ActionKeyMap.ActionPairHint()));
        }
    }
}
