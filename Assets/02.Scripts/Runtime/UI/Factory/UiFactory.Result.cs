using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>Pause card, result screen and practice result card in the toy theme (GAME_DESIGN_SPEC §17).</summary>
    internal static partial class UiFactory
    {
        private static readonly Color OverlayDim = new Color32(0x2B, 0x2B, 0x2B, 0xB0);

        /// <summary>White ink-bordered card with a state band on top. Returns the card's inner fill.</summary>
        private static Image CreateStateCard(
            string name, Transform parent, Vector2 minimum, Vector2 maximum,
            string bandText, int bandFontSize, Color bandColor, out Image band, out TMP_Text bandLabel)
        {
            Image card = CreateThemeBlock(name, parent, minimum, maximum, MenuTheme.Block, MenuTheme.BlockRadius, pressable: false);
            band = CreateThemeBlock("Band", card.transform, new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.92f),
                bandColor, MenuTheme.BlockRadius, pressable: false);
            bandLabel = CreateText("Label", band.transform, bandText, bandFontSize, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, MenuTheme.Ink);
            return card;
        }

        private static void BuildPauseCard(UiView view)
        {
            view.PauseOverlay = CreatePanel("PauseOverlay", view.SessionScreen.transform, Vector2.zero, Vector2.one, OverlayDim, 0f);
            Image card = CreateStateCard("PauseCard", view.PauseOverlay.transform, new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f),
                "PAUSE", 48, MenuTheme.Red, out _, out _);
            CreateText("PauseHint", card.transform, "ESC로 계속", 24, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.64f), MenuTheme.MutedInk);
            view.PauseResumeButton = CreateThemeButton("PauseResume", card.transform, "계속", 28,
                new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.38f), MenuTheme.PrimaryAction);
            view.PauseMenuButton = CreateThemeButton("PauseMenu", card.transform, "메인 메뉴", 28,
                new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.38f), MenuTheme.Block);
            view.PauseOverlay.SetActive(false);
        }

        private static void BuildResultScreen(UiView view, RectTransform canvas)
        {
            view.ResultScreen = CreatePanel("ResultScreen", canvas, Vector2.zero, Vector2.one, MenuTheme.Paper);
            Image card = CreateStateCard("ResultCard", view.ResultScreen.transform, new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.8f),
                "성공!", 72, MenuTheme.PrimaryAction, out view.ResultBand, out view.ResultTitle);
            view.ResultSummary = CreateText("ResultSummary", card.transform, "멀티태스킹 완료", 32, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.66f), MenuTheme.Ink);
            view.RetryButton = CreateThemeButton("Retry", card.transform, "다시 도전", 30,
                new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.28f), MenuTheme.PrimaryAction);
            view.NewCombinationButton = null;
            view.ResultMenuButton = CreateThemeButton("ResultMenu", card.transform, "메인 메뉴", 30,
                new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.28f), MenuTheme.Block);
            CreateText("ResultKeyHint", view.ResultScreen.transform, "다시 도전  R", 22, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.02f), new Vector2(0.4f, 0.07f), MenuTheme.MutedInk);
        }

        private static void BuildPracticeResultCard(UiView view, Transform screen)
        {
            view.PracticeResultPanel = CreatePanel("PracticeResult", screen, Vector2.zero, Vector2.one, OverlayDim, 0f);
            Image card = CreateStateCard("PracticeResultCard", view.PracticeResultPanel.transform, new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f),
                "PRACTICE", 44, MenuTheme.Red, out _, out _);
            view.PracticeResultText = CreateText("PracticeResultText", card.transform, "연습 종료", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.66f), MenuTheme.Ink);
            view.PracticeRetryButton = CreateThemeButton("PracticeRetry", card.transform, "다시 (R)", 26,
                new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.38f), MenuTheme.PrimaryAction);
            view.PracticeResultBackButton = CreateThemeButton("PracticeResultBack", card.transform, "도감", 26,
                new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.38f), MenuTheme.Block);
            view.PracticeResultPanel.SetActive(false);
        }
    }
}
