using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Progress;
using UnityEngine;

namespace Multitask.UI
{
    public sealed class CatalogPresenter
    {
        private static readonly string[] CatalogPages =
        {
            "01 / 11  피하기\n\n조작  방향키 또는 W S\n목표  날아오는 물체를 피해 HP를 지키세요\n위험  반투명 예고 뒤 날아오는 투사체에 닿으면 HP가 줄어듭니다",
            "02 / 11  클릭\n\n조작  {ACTION_KEYS}\n목표  게이지를 높은 상태로 유지하세요\n위험  입력을 멈추면 게이지가 빠르게 줄어듭니다",
            "03 / 11  쏘기\n\n조작  방향키 이동 | 자동 발사\n목표  내려오는 운석을 먼저 격추하세요\n위험  놓친 운석은 플레이어를 직접 위협합니다",
            "04 / 11  받기\n\n조작  방향키 또는 A D\n목표  7종 수집물을 받아 HP를 지키세요\n위험  놓친 물체만 HP를 깎습니다",
            "05 / 11  칸피하기\n\n조작  A D\n목표  다섯 칸 중 안전한 칸으로 이동하세요\n위험  낙하 경로를 미리 읽어야 합니다",
            "06 / 11  균형\n\n조작  방향키 좌우 또는 A D\n목표  페달을 기울여 공을 막대 위에 유지하세요\n위험  왼쪽 키는 왼쪽이 내려가고, 오른쪽 키는 오른쪽이 내려갑니다",
            "07 / 11  점프\n\n조작  {ACTION_KEYS}\n목표  다가오는 장애물을 타이밍에 맞춰 넘으세요\n위험  너무 이른 점프도 착지 충돌을 만듭니다",
            "08 / 11  양궁\n\n조작  {ACTION_KEYS}\n목표  왼쪽에서 내려오는 과녁을 오른쪽 활의 화살로 맞히세요\n위험  화살 빗나감 4~6 / 과녁 이탈 14~16",
            "09 / 11  날기\n\n조작  {ACTION_KEYS}\n목표  상승과 낙하를 조절해 장애물을 피하세요\n위험  장애물에 닿으면 HP가 줄어듭니다",
            "10 / 11  들어가기\n\n조작  방향키 또는 W A S D\n목표  약 5초 안에 빛나는 목표 영역으로 들어가세요\n위험  목표를 놓치면 HP가 감소하고 위치가 바뀝니다",
            "11 / 11  칸피하기XY\n\n조작  방향키 또는 W A S D\n목표  5 x 5 격자에서 사방의 위험을 피하세요\n위험  두 축의 이동 경로를 함께 읽어야 합니다"
        };

        private readonly M3UiView view;
        private readonly MultitaskBootstrap bootstrap;
        private readonly GameAudioService audioService;
        private readonly GameUiPresenter uiPresenter;
        private readonly bool randomizedSession;
        private int catalogIndex;

        public CatalogPresenter(
            M3UiView view,
            MultitaskBootstrap bootstrap,
            GameAudioService audioService,
            GameUiPresenter uiPresenter,
            bool randomizedSession)
        {
            this.view = view;
            this.bootstrap = bootstrap;
            this.audioService = audioService;
            this.uiPresenter = uiPresenter;
            this.randomizedSession = randomizedSession;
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
            catalogIndex = (catalogIndex + CatalogPages.Length - 1) % CatalogPages.Length;
            RefreshPage();
            audioService.PlayCatalogPage();
        }

        public void NextPage()
        {
            if (!randomizedSession || bootstrap.AppFlow.CurrentState != AppFlowState.Catalog) return;
            catalogIndex = (catalogIndex + 1) % CatalogPages.Length;
            RefreshPage();
            audioService.PlayCatalogPage();
        }

        private void RefreshPage()
        {
            if (!randomizedSession || view.CatalogDetailText == null) return;
            view.CatalogDetailText.text = RuntimeFontProvider.FormatForDisplay(
                CatalogPages[Mathf.Clamp(catalogIndex, 0, CatalogPages.Length - 1)]
                    .Replace("{ACTION_KEYS}", ActionKeyMap.ActionPairHint()));
        }
    }
}
