using TMPro;
using UnityEngine;

namespace Deepspace
{
    // The top of the wall during play (2026-12-01, from the Memory Farm UI mock-up GamePlayEX): a cream plank in the middle
    // with the question ("QUESTION 1/5"), and the dark set pill with its chicken on the plank's upper left ("SET 1-5"). The
    // plank's text is the panel's own set text, moved; the pill's is a copy of it. The old ribbons are hidden.
    public sealed class MemoryFarmTopBar
    {
        const string RibbonName = "Set ribbon";
        // 2026-12-01 "ขยับป้ายขึ้นอีกหน่อย": raised .06 of the wall from the mock-up's place.
        const float PlankLeft = .404f, PlankBottom = .794f, PlankRight = .596f, PlankTop = .899f;
        const float PillLeft = .41f, PillBottom = .872f, PillTop = .942f;
        // The pill picture: the chicken takes its left part, the words go on the dark bar to its right.
        const float PillWidthOfHeight = 595f / 162f, PillTextFrom = .29f, PillTextTo = .95f;
        const float PlankTextSize = .05f, PillTextSize = .044f;
        static readonly Vector2 PlankBorder = new(115f, 100f);

        readonly TMP_Text setLabel, middleLabel;

        MemoryFarmTopBar(TMP_Text set, TMP_Text middle)
        {
            setLabel = set;
            middleLabel = middle;
        }

        // Lays the bar out on panel, or returns null when its ribbon or text is missing.
        public static MemoryFarmTopBar Build(RectTransform panel, TMP_Text text, float wallHeight)
        {
            var ribbon = panel != null ? panel.Find(RibbonName) as RectTransform : null;
            if (ribbon == null || text == null) return null;
            ribbon.gameObject.SetActive(false);

            var plank = GameUiArt.Sliced(panel, "Topic plank", "TopicPlank", PlankBorder, wallHeight, PlankLeft, PlankBottom, PlankRight, PlankTop);
            plank.transform.SetAsLastSibling();
            UiThemeKit.PlaceText(text, panel, PlankLeft + .012f, PlankBottom + .012f, PlankRight - .012f, PlankTop - .012f, wallHeight * PlankTextSize);
            MemoryFarmTheme.StyleText(text, true, MemoryFarmTheme.Ink, 0, default, 2);
            text.transform.SetAsLastSibling();

            float wallWidth = Mathf.Max(1f, panel.rect.width);
            float pillRight = PillLeft + (PillTop - PillBottom) * wallHeight * PillWidthOfHeight / wallWidth;
            var pill = GameUiArt.Picture(panel, "Set pill", "SetPill", PillLeft, PillBottom, pillRight, PillTop);
            pill.transform.SetAsLastSibling();
            var set = Object.Instantiate(text, panel);
            set.name = "Text == Set pill";
            float from = Mathf.Lerp(PillLeft, pillRight, PillTextFrom), to = Mathf.Lerp(PillLeft, pillRight, PillTextTo);
            UiThemeKit.PlaceText(set, panel, from, PillBottom + .006f, to, PillTop - .006f, wallHeight * PillTextSize);
            MemoryFarmTheme.StyleText(set, true, MemoryFarmTheme.Cream, 0, default, 3);
            set.transform.SetAsLastSibling();
            return new MemoryFarmTopBar(set, text);
        }

        // count is no longer shown (the mock-up's top bar has no farmer count); it is kept so callers need not change.
        public void Show(string set, string middle, string count)
        {
            setLabel.text = set;
            middleLabel.text = middle;
        }
    }
}
