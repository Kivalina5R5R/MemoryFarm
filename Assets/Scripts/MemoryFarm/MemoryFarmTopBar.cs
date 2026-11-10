using TMPro;
using UnityEngine;

namespace Deepspace
{
    // The three ribbons along the top of the wall during play: the set on the left, the question in the middle and the farmer
    // count on the right. The middle one is the panel's own ribbon and text, moved; the side ones are copies of them.
    public sealed class MemoryFarmTopBar
    {
        const string RibbonName = "Set ribbon";
        const float Bottom = .861f, Top = .995f;
        // The barn doors cover the wall up to .067 on the left and from .941 on the right, so the side ribbons start inside that.
        const float SideLeft = .075f, SideWidth = .121f;
        const float MiddleLeft = .275f, MiddleRight = .725f;
        const float TextSize = .08f;
        // Keeps the words clear of the ribbon's notched ends and its outline.
        const float TextInsetX = .012f, TextInsetY = .018f;

        readonly TMP_Text setLabel, middleLabel, countLabel;

        MemoryFarmTopBar(TMP_Text set, TMP_Text middle, TMP_Text count)
        {
            setLabel = set;
            middleLabel = middle;
            countLabel = count;
        }

        // Lays the ribbons out on panel, or returns null when its ribbon or text is missing.
        public static MemoryFarmTopBar Build(RectTransform panel, TMP_Text text, float wallHeight)
        {
            var ribbon = panel != null ? panel.Find(RibbonName) as RectTransform : null;
            if (ribbon == null || text == null) return null;

            float size = wallHeight * TextSize;
            var set = Copy(panel, ribbon, text, "Set");
            var count = Copy(panel, ribbon, text, "Count");
            Lay(panel, ribbon, text, MiddleLeft, MiddleRight, size);
            Lay(panel, set.ribbon, set.label, SideLeft, SideLeft + SideWidth, size);
            Lay(panel, count.ribbon, count.label, 1f - SideLeft - SideWidth, 1f - SideLeft, size);
            return new MemoryFarmTopBar(set.label, text, count.label);
        }

        static (RectTransform ribbon, TMP_Text label) Copy(RectTransform panel, RectTransform ribbon, TMP_Text text, string name)
        {
            var ribbonCopy = Object.Instantiate(ribbon, panel);
            ribbonCopy.name = RibbonName + " " + name;
            ribbonCopy.SetAsLastSibling();
            var textCopy = Object.Instantiate(text, panel);
            textCopy.name = "Text == " + name;
            textCopy.transform.SetAsLastSibling();
            return (ribbonCopy, textCopy);
        }

        static void Lay(RectTransform panel, RectTransform ribbon, TMP_Text label, float left, float right, float size)
        {
            UiThemeKit.Place(ribbon, left, Bottom, right, Top);
            UiThemeKit.PlaceText(label, panel, left + TextInsetX, Bottom + TextInsetY, right - TextInsetX, Top - TextInsetY, size);
        }

        public void Show(string set, string middle, string count)
        {
            setLabel.text = set;
            middleLabel.text = middle;
            countLabel.text = count;
        }
    }
}
