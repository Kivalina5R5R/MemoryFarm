using TMPro;
using UnityEngine;

namespace Deepspace
{
    // The large question board on the wall. During the reveal it turns green and shows the answer in cream in place of the question.
    public sealed class MemoryFarmAnswerBoard
    {
        const string BoardName = "Question board";

        readonly TMP_Text text;
        readonly UiThemeKit.Plate board;

        public MemoryFarmAnswerBoard(TMP_Text text, RectTransform panel)
        {
            this.text = text;
            board = UiThemeKit.FindPlate(panel, BoardName);
        }

        public void Show(bool revealing, string question, string answer)
        {
            if (text == null) return;
            text.text = revealing ? $"ANSWER: {answer.ToUpperInvariant()}" : question;
            text.color = revealing ? MemoryFarmTheme.Cream : MemoryFarmTheme.Ink;
            Tint(revealing);
        }

        // A board dressed in a picture (MemoryFarmWallSkin) has its flat fill off, so the green tints the picture instead.
        void Tint(bool revealing)
        {
            if (board == null) return;
            if (board.fill != null && board.fill.enabled) board.fill.color = revealing ? MemoryFarmTheme.Grass : MemoryFarmTheme.Cream;
            else if (board.frame != null) board.frame.color = revealing ? MemoryFarmTheme.Grass : Color.white;
        }
    }
}
