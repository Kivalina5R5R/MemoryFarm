using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-01 "เอา asset ไปใส่แบบรูปตัวอย่าง": the wall's result screen in the Memory Farm UI set (mock-up GamePlay ColorPlayer
    // / Result folder). A cream card in the middle with the MEMORY FARM logo on its upper left and the dark "BEST MEMORY" bar
    // beside it; WINNER across the top of the card; the best player on an orange row with the trophy and sparkles ("No.1");
    // everyone else below in two columns, each with a blue "No.N" chip. Runs over the baked result poster at start-up
    // (ApplyResultSkin) and lays the rows out every time the result shows (LayoutResultRows). Presentation only.
    public sealed partial class MemoryFarmGameManager
    {
        // Wall fractions.
        const float ResultCardLeft = .355f, ResultCardBottom = .04f, ResultCardRight = .645f, ResultCardTop = .72f;
        const float ResultRowsLeft = .37f, ResultRowsBottom = .07f, ResultRowsRight = .63f, ResultRowsTop = .6f;
        static readonly Color ResultOrangeInk = new Color32(0xF6, 0xE7, 0xC9, 0xFF);
        static readonly Color ResultRankOrange = new Color32(0xE0, 0x8A, 0x2A, 0xFF);
        const string FirstRowName = "First row", RankChipName = "Rank chip", RankTextName = "Rank", TrophyName = "Trophy";

        bool resultSkinned;

        // The card, title bar, logo and WINNER over the baked poster; the old rosette and winner line are hidden.
        void ApplyResultSkin()
        {
            if (resultSkinned || resultPanel == null) return;
            var board = resultPanel.Find("Image == Result Menu") as RectTransform ?? resultPanel;
            float h = Mathf.Max(1f, cutsceneArea != null ? cutsceneArea.rect.height : board.rect.height);

            if (board.Find("Result poster") is RectTransform poster) UiThemeKit.Place(poster, ResultCardLeft, ResultCardBottom, ResultCardRight, ResultCardTop);
            if (board.Find("Rosette") is Transform rosette) rosette.gameObject.SetActive(false);
            if (winnerText != null) winnerText.gameObject.SetActive(false);

            if (board.Find("Result title plank") is RectTransform plank) UiThemeKit.Place(plank, .43f, .7f, .615f, .815f);
            if (FindTMPIn(board, "Result title") is TMP_Text title)
            {
                Style(title, board, .44f, .705f, .605f, .81f, h * .065f);
                MemoryFarmTheme.StyleText(title, true, Color.white, 0, default, 2);
                title.text = MemoryFarmText.BestMemory;
                title.transform.SetAsLastSibling();
            }
            GameUiArt.Picture(board, "Result logo", "ResultLogo", .33f, .6f, .44f, .9f, true).transform.SetAsLastSibling();
            GameUiArt.Picture(board, "Result winner", "WinnerTitle", .44f, .6f, .56f, .685f, true).transform.SetAsLastSibling();

            var rows = ResultRowsPanel;
            if (rows != null) UiThemeKit.Place(rows, ResultRowsLeft, ResultRowsBottom, ResultRowsRight, ResultRowsTop);
            resultSkinned = true;
        }

        // 2026-12-08 "ทำให้เล่นได้8คน": the Wall Result prefab has rows for Players 1-6 only, so a panel with player rows gets
        // the missing ones (Players 7-8) as copies of its last row. Every row's name label is also named after its own row:
        // row 2's label was named "Player 1", so Player 2's launcher name never reached the result. Runtime only; the scene
        // and the prefab stay as they are.
        void EnsureScoreRows(RectTransform panel)
        {
            if (panel == null) return;
            var present = new bool[MaxPlayers];
            Transform last = null;
            int lastIndex = -1;
            foreach (Transform child in panel)
            {
                int index = ParseResultPlayerIndex(child.name);
                if (index < 0 || index >= MaxPlayers) continue;
                present[index] = true;
                NameRowLabel(child, index, false);
                if (index > lastIndex) { lastIndex = index; last = child; }
            }
            if (last == null) return;

            for (int index = 0; index < MaxPlayers; index++)
            {
                if (present[index]) continue;
                var row = Instantiate(last, panel, false);
                row.name = "RawImage == Player" + (index + 1);
                NameRowLabel(row, index, true);
            }
        }

        // The row's name label: any text in it other than the score and the rank chip.
        static void NameRowLabel(Transform row, int index, bool resetText)
        {
            foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name.Contains("Score") || text.name == RankTextName) continue;
                text.name = $"Text (TMP) == Player {index + 1}";
                if (resetText) text.text = $"Player {index + 1}";
            }
        }

        // Result rows follow the sorted sibling order (UpdateScorePanel sorts them): the first is the winner's orange row, the
        // rest go two to a line under it, a last odd one centred.
        void LayoutResultRows(bool live)
        {
            var panel = ResultRowsPanel;
            if (panel == null) return;
            var rows = new List<RectTransform>();
            foreach (Transform child in panel)
                if (child.gameObject.activeSelf && ParseResultPlayerIndex(child.name) >= 0) rows.Add((RectTransform)child);
            if (rows.Count == 0) return;
            float h = Mathf.Max(1f, cutsceneArea != null ? cutsceneArea.rect.height : panel.rect.height);

            int others = rows.Count - 1, lines = (others + 1) / 2;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                HideOldRowArt(row);
                bool first = i == 0;
                if (first) UiThemeKit.Place(row, .1f, .76f, .98f, .98f);
                else
                {
                    int k = i - 1, line = k / 2, column = k % 2;
                    bool lone = k == others - 1 && others % 2 == 1;
                    float top = .66f - line * (.62f / Mathf.Max(1, lines)), height = Mathf.Min(.2f, .62f / Mathf.Max(1, lines) * .8f);
                    float left = lone ? .25f : column * .5f;
                    UiThemeKit.Place(row, left, top - height, left + .5f, top);
                }
                DressRow(row, i + 1, first, h);
            }
        }

        static void HideOldRowArt(RectTransform row)
        {
            var plate = UiThemeKit.FindPlate(row, "Row");
            if (plate == null) return;
            foreach (var graphic in new Graphic[] { plate.frame, plate.fill, plate.trim, plate.glow, plate.gloss })
                if (graphic != null) graphic.enabled = false;
            if (plate.fill != null && plate.fill.transform.Find("Player color") is Transform stripe) stripe.gameObject.SetActive(false);
        }

        // place is 1 for the winner. The pieces are made once per row and only shown, hidden and placed after that.
        void DressRow(RectTransform row, int place, bool first, float h)
        {
            var orange = row.Find(FirstRowName) as RectTransform;
            if (orange == null)
            {
                orange = GameUiArt.Picture(row, FirstRowName, "ResultFirstRow", 0, 0, 1, 1).rectTransform;
                var trophy = GameUiArt.Picture(orange, TrophyName, "Trophy", .02f, -.25f, .14f, 1.25f, true);
                GameUiArt.Picture(orange, "Sparkle 1", "Sparkle", .14f, .62f, .19f, 1.02f, true);
                GameUiArt.Picture(orange, "Sparkle 2", "Sparkle", .9f, .55f, .95f, .95f, true);
                GameUiArt.Picture(orange, "Sparkle 3", "Sparkle", .015f, .0f, .055f, .32f, true);
                trophy.transform.SetAsLastSibling();
                orange.SetAsFirstSibling();
            }
            orange.gameObject.SetActive(first);

            var chip = row.Find(RankChipName) as RectTransform;
            if (chip == null)
            {
                chip = GameUiArt.Picture(row, RankChipName, "ResultRankChip", 0, .08f, .2f, .92f).rectTransform;
                var chipText = UiThemeKit.Text(chip, RankTextName, MemoryFarmTheme.Black);
                UiThemeKit.Stretch(chipText.rectTransform, 0);
                chipText.alignment = TextAlignmentOptions.Center;
            }
            chip.gameObject.SetActive(true);
            // The winner's "No.1" is orange lettering left of the orange row; the others sit on their blue chip.
            if (first) UiThemeKit.Place(chip, -.12f, .1f, 0f, .9f);
            else UiThemeKit.Place(chip, 0f, .08f, .2f, .92f);
            if (chip.TryGetComponent(out RawImage chipArt)) chipArt.enabled = !first;
            if (chip.Find(RankTextName) is Transform rankT && rankT.TryGetComponent(out TMP_Text rank))
            {
                rank.text = "No." + place;
                UiThemeKit.Size(rank, h * (first ? .05f : .038f), .4f);
                if (first) MemoryFarmTheme.StyleText(rank, true, ResultRankOrange, .2f, MemoryFarmTheme.WoodDark, 0);
                else MemoryFarmTheme.StyleText(rank, true, MemoryFarmTheme.Ink, 0, default, 0);
            }

            foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == RankTextName) continue;
                bool score = text.name.Contains("Score");
                if (first) UiThemeKit.Place(text.rectTransform, score ? .66f : .2f, .05f, score ? .93f : .66f, .95f);
                else UiThemeKit.Place(text.rectTransform, score ? .72f : .23f, 0, score ? 1f : .72f, 1);
                text.alignment = score ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
                UiThemeKit.Size(text, h * (first ? .05f : .036f), .35f);
                text.fontStyle |= FontStyles.UpperCase;
                MemoryFarmTheme.StyleText(text, true, first && !score ? ResultOrangeInk : MemoryFarmTheme.Ink, 0, default, 0);
                text.transform.SetAsLastSibling();
            }
            chip.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ result motion
        // 2026-12-01 "ทำให้ UI หน้า result มี animation ลอยขึ้นลงเล็กน้อย ไม่อยากให้นิ่งๆ ... ตัวเลขมี animation การนับ": the card
        // floats gently up and down, the logo bobs on its own beat, WINNER breathes, the trophy rocks and the sparkles twinkle;
        // each score counts up from 0 and pops when it lands.
        const float FloatSeconds = 3.2f, FloatAmount = .007f, LogoBobAmount = .006f, WinnerPulse = .035f, TrophyRock = 5f;
        const float CountDelay = .5f, CountSeconds = 1.6f, CountPop = .25f;

        float resultAge;
        RectTransform resultBoard, resultLogo, resultWinner;
        Vector2 resultBoardHome, resultLogoHome;
        readonly List<(TMP_Text text, int score, Vector3 scale)> resultCounts = new();

        void StartResultMotion()
        {
            resultAge = 0f;
            if (resultBoard == null && resultPanel != null)
            {
                resultBoard = resultPanel.Find("Image == Result Menu") as RectTransform ?? resultPanel;
                resultBoardHome = resultBoard.anchoredPosition;
                resultLogo = resultBoard.Find("Result logo Box") as RectTransform;
                if (resultLogo != null) resultLogoHome = resultLogo.anchoredPosition;
                resultWinner = resultBoard.Find("Result winner Box") as RectTransform;
            }

            resultCounts.Clear();
            var rows = ResultRowsPanel;
            if (rows == null) return;
            foreach (Transform row in rows)
            {
                if (!row.gameObject.activeSelf || ParseResultPlayerIndex(row.name) < 0) continue;
                foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!text.name.Contains("Score") || !int.TryParse(text.text, out int score)) continue;
                    resultCounts.Add((text, score, text.transform.localScale));
                    text.text = "0";
                }
            }
            UpdateResultMotion(0f);
        }

        void UpdateResultMotion(float dt)
        {
            resultAge += dt;
            float h = Mathf.Max(1f, cutsceneArea != null ? cutsceneArea.rect.height : 1080f);
            float wave = Mathf.Sin(resultAge / FloatSeconds * Mathf.PI * 2f);

            if (resultBoard != null) resultBoard.anchoredPosition = resultBoardHome + new Vector2(0f, wave * FloatAmount * h);
            if (resultLogo != null)
                resultLogo.anchoredPosition = resultLogoHome + new Vector2(0f, Mathf.Sin((resultAge / FloatSeconds + .3f) * Mathf.PI * 4f) * LogoBobAmount * h);
            if (resultWinner != null) resultWinner.localScale = Vector3.one * (1f + WinnerPulse * Mathf.Sin(resultAge * Mathf.PI * 2f / 1.6f));
            AnimateFirstRowArt();

            float t = Mathf.Clamp01((resultAge - CountDelay) / CountSeconds);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float landed = resultAge - CountDelay - CountSeconds;
            float pop = landed >= 0f && landed < CountPop ? 1f + .22f * Mathf.Sin(landed / CountPop * Mathf.PI) : 1f;
            foreach (var (text, score, scale) in resultCounts)
            {
                if (text == null) continue;
                text.text = Mathf.RoundToInt(score * eased).ToString();
                text.transform.localScale = scale * pop;
            }
        }

        // The trophy rocks a little and the sparkles twinkle, each on its own beat.
        void AnimateFirstRowArt()
        {
            var rows = ResultRowsPanel;
            if (rows == null) return;
            foreach (Transform row in rows)
            {
                if (!(row.Find(FirstRowName) is Transform orange) || !orange.gameObject.activeSelf) continue;
                if (orange.Find(TrophyName + " Box") is Transform trophy)
                    trophy.localRotation = Quaternion.Euler(0f, 0f, TrophyRock * Mathf.Sin(resultAge * Mathf.PI * 2f / 1.4f));
                for (int i = 1; i <= 3; i++)
                    if (orange.Find($"Sparkle {i} Box") is Transform sparkle)
                        sparkle.localScale = Vector3.one * (.75f + .35f * (.5f + .5f * Mathf.Sin(resultAge * 5f + i * 2.1f)));
            }
        }
    }
}
