using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-01 "เปลี่ยน UI ของจอพื้น" (floor mock-up): each floor answer card shows, near its bottom, a farmer face and
    // "X<n>", how many players stand on that answer right now. The row is centred on the card whatever the number's width.
    public sealed class MemoryFarmChoiceCounts
    {
        const string RowName = "Player count", FaceArt = "FarmerFace";
        // The row on the card, as card fractions (left, bottom, right, top).
        const float RowLeft = .05f, RowBottom = .13f, RowRight = .95f, RowTop = .23f;
        const float TextHeight = .9f, Gap = .08f;

        readonly List<RawImage> faces = new();
        readonly List<TMP_Text> numbers = new();

        // cards are the floor answer cards in order; font is the cards' own word font.
        public MemoryFarmChoiceCounts(IReadOnlyList<RawImage> cards, TMP_FontAsset font)
        {
            var faceArt = GameUiArt.Load(FaceArt);
            foreach (var card in cards)
            {
                if (card == null) { faces.Add(null); numbers.Add(null); continue; }
                var row = UiThemeKit.Child(card.rectTransform, RowName);
                UiThemeKit.Place(row, RowLeft, RowBottom, RowRight, RowTop);
                if (!row.TryGetComponent(out HorizontalLayoutGroup layout)) layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;

                var faceRect = UiThemeKit.Child(row, "Farmer face");
                if (!faceRect.TryGetComponent(out RawImage face)) face = faceRect.gameObject.AddComponent<RawImage>();
                face.texture = faceArt;
                face.raycastTarget = false;
                if (!faceRect.TryGetComponent(out LayoutElement _)) faceRect.gameObject.AddComponent<LayoutElement>();

                var number = UiThemeKit.Text(row, "Count", font);
                MemoryFarmTheme.StyleText(number, true, MemoryFarmTheme.Ink);
                // A fixed size, so the row can measure the text (an auto-sized text has no width of its own).
                number.enableAutoSizing = false;
                number.textWrappingMode = TextWrappingModes.NoWrap;
                number.alignment = TextAlignmentOptions.Center;

                row.SetAsLastSibling();
                faces.Add(face);
                numbers.Add(number);
            }
            Hide();
        }

        // counts[i] is how many players stand on card i; cards past shownCards stay hidden.
        public void Show(IReadOnlyList<int> counts, int shownCards)
        {
            for (int i = 0; i < numbers.Count; i++)
            {
                var number = numbers[i];
                if (number == null) continue;
                var row = (RectTransform)number.transform.parent;
                bool shown = i < shownCards && i < counts.Count;
                row.gameObject.SetActive(shown);
                if (!shown) continue;
                Fit(row, faces[i], number);
                number.text = "X" + counts[i];
            }
        }

        public void Hide()
        {
            foreach (var number in numbers)
                if (number != null) number.transform.parent.gameObject.SetActive(false);
        }

        // Sizes the face and the text to the row's height, read now: the cards may not be laid out when they are built.
        static void Fit(RectTransform row, RawImage face, TMP_Text number)
        {
            float h = row.rect.height;
            if (h <= 0f) return;
            row.GetComponent<HorizontalLayoutGroup>().spacing = h * Gap;
            number.fontSize = h * TextHeight;
            if (face == null) return;
            var size = face.GetComponent<LayoutElement>();
            float aspect = face.texture != null ? face.texture.width / (float)Mathf.Max(1, face.texture.height) : 1f;
            size.preferredHeight = h;
            size.preferredWidth = h * aspect;
            face.gameObject.SetActive(face.texture != null);
        }
    }
}
