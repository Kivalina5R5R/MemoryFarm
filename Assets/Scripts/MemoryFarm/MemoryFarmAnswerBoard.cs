using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // The question card on the wall. During the reveal the card stays cream and solid: the question goes and a green check
    // with the right answer shows on it (2026-12-01, from the Memory Farm UI mock-up GamePlay4).
    public sealed class MemoryFarmAnswerBoard
    {
        const string CheckArt = "MemoryFarm/GameUi/Check";
        // The check and the answer are one row, centred on the card (wall fractions, MemoryFarmQuestionLayout): the row is as
        // wide as the answer needs, so a short "1" and a long "WATERMELON" both sit in the card's middle (2026-12-01).
        const float RowLeft = .372f, RowBottom = .37f, RowRight = .628f, RowTop = .6f;
        const float CheckHeight = .12f, AnswerTextSize = .1f, Gap = .012f;

        readonly TMP_Text question;
        readonly RawImage check;
        readonly TMP_Text answer;

        // The check and the answer word; null when the panel was missing.
        public RectTransform Row { get; }

        public MemoryFarmAnswerBoard(TMP_Text question, RectTransform panel)
        {
            this.question = question;
            if (panel == null || question == null) return;
            float h = Mathf.Max(1f, panel.rect.height);

            var row = UiThemeKit.Child(panel, "Answer row");
            Row = row;
            UiThemeKit.Place(row, RowLeft, RowBottom, RowRight, RowTop);
            if (!row.TryGetComponent(out HorizontalLayoutGroup layout)) layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = h * Gap;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var checkRect = UiThemeKit.Child(row, "Answer check");
            if (!checkRect.TryGetComponent(out check)) check = checkRect.gameObject.AddComponent<RawImage>();
            check.texture = Resources.Load<Texture2D>(CheckArt);
            check.raycastTarget = false;
            float checkH = h * CheckHeight;
            float aspect = check.texture != null ? check.texture.width / (float)Mathf.Max(1, check.texture.height) : 1f;
            if (!checkRect.TryGetComponent(out LayoutElement checkSize)) checkSize = checkRect.gameObject.AddComponent<LayoutElement>();
            checkSize.preferredWidth = checkH * aspect;
            checkSize.preferredHeight = checkH;

            answer = UiThemeKit.Text(row, "Answer word", question.font);
            MemoryFarmTheme.StyleText(answer, true, MemoryFarmTheme.Ink, 0, default, 2);
            // A fixed size, so the row can measure the word (an auto-sized text has no width of its own).
            answer.enableAutoSizing = false;
            answer.fontSize = h * AnswerTextSize;
            answer.textWrappingMode = TextWrappingModes.NoWrap;
            answer.alignment = TextAlignmentOptions.Center;

            row.SetAsLastSibling();
            Show(false, "", "");
        }

        public void Show(bool revealing, string questionText, string answerText)
        {
            if (question == null) return;
            question.text = questionText;
            // 2026-12-01 "ไม่ต้องมี opacity ให้มองเห็นคำถาม": during the reveal the card shows only the answer, the question is gone.
            question.color = MemoryFarmTheme.Ink;
            question.enabled = !revealing;
            if (check != null) check.gameObject.SetActive(revealing && check.texture != null);
            if (check != null) check.transform.parent.gameObject.SetActive(revealing);
            if (answer == null) return;
            answer.gameObject.SetActive(revealing);
            answer.text = revealing ? answerText.ToUpperInvariant() : "";
        }
    }
}
