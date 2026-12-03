using TMPro;
using UnityEngine;

namespace Deepspace
{
    // Places the answering screen on the wall: the cream question card in the middle and the timer bar inside it, under the
    // question (2026-12-01, from the Memory Farm UI mock-up GamePlayEX). Runs at start-up over baked and freshly built panels
    // alike, so a layout change needs no re-bake.
    public static class MemoryFarmQuestionLayout
    {
        const string BoardName = "Question board";
        const float BoardLeft = .352f, BoardBottom = .23f, BoardRight = .648f, BoardTop = .65f;
        // The question sits in the card's upper part, clear of its drawn edge; the timer bar runs under it.
        const float TextLeft = .372f, TextBottom = .37f, TextRight = .628f, TextTop = .615f;
        const float QuestionTextSize = .07f, QuestionMinFraction = .5f;
        const float TimerLeft = .388f, TimerBottom = .3f, TimerRight = .612f, TimerTop = .322f;

        // The cream card; null when the panel has none.
        public static RectTransform Board(RectTransform panel) => panel.Find(BoardName) as RectTransform;

        // Any part that is missing is skipped. panel holds the board and the question text.
        public static void Apply(RectTransform panel, TMP_Text question, RectTransform timerRail, float wallHeight)
        {
            if (panel == null) return;
            PlaceBoard(panel, question, wallHeight);
            if (timerRail == null) return;
            UiThemeKit.Place(timerRail, TimerLeft, TimerBottom, TimerRight, TimerTop);
            // The bar now sits on the card, so it must draw after it.
            if (timerRail.parent == panel) timerRail.SetAsLastSibling();
        }

        static void PlaceBoard(RectTransform panel, TMP_Text question, float wallHeight)
        {
            if (Board(panel) is RectTransform board) UiThemeKit.Place(board, BoardLeft, BoardBottom, BoardRight, BoardTop);
            if (question == null) return;
            UiThemeKit.Place(question.rectTransform, TextLeft, TextBottom, TextRight, TextTop);
            UiThemeKit.Size(question, wallHeight * QuestionTextSize, QuestionMinFraction);
            // The board is tall enough for two lines, so a long question wraps instead of shrinking.
            question.textWrappingMode = TextWrappingModes.Normal;
        }
    }
}
