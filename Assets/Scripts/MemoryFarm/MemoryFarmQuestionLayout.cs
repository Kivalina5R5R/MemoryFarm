using TMPro;
using UnityEngine;

namespace Deepspace
{
    // Places the answering screen on the wall: a large question board in the middle and the timer rail under it. Runs at
    // start-up over baked and freshly built panels alike, so a layout change needs no re-bake.
    public static class MemoryFarmQuestionLayout
    {
        const string BoardName = "Question board";
        const float BoardLeft = .113f, BoardBottom = .236f, BoardRight = .887f, BoardTop = .697f;
        // Keeps the question clear of the board's drawn edge.
        const float BoardTextInsetX = .022f, BoardTextInsetY = .03f;
        const float QuestionTextSize = .105f, QuestionMinFraction = .5f;
        const float TimerLeft = .237f, TimerBottom = .058f, TimerRight = .763f, TimerTop = .128f;

        // Any part that is missing is skipped. panel holds the board and the question text.
        public static void Apply(RectTransform panel, TMP_Text question, RectTransform timerRail, float wallHeight)
        {
            if (panel == null) return;
            PlaceBoard(panel, question, wallHeight);
            if (timerRail != null) UiThemeKit.Place(timerRail, TimerLeft, TimerBottom, TimerRight, TimerTop);
        }

        static void PlaceBoard(RectTransform panel, TMP_Text question, float wallHeight)
        {
            if (panel.Find(BoardName) is RectTransform board) UiThemeKit.Place(board, BoardLeft, BoardBottom, BoardRight, BoardTop);
            if (question == null) return;
            UiThemeKit.Place(question.rectTransform, BoardLeft + BoardTextInsetX, BoardBottom + BoardTextInsetY, BoardRight - BoardTextInsetX, BoardTop - BoardTextInsetY);
            UiThemeKit.Size(question, wallHeight * QuestionTextSize, QuestionMinFraction);
            // The board is tall enough for two lines, so a long question wraps instead of shrinking.
            question.textWrappingMode = TextWrappingModes.Normal;
        }
    }
}
