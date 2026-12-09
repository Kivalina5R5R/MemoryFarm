using TMPro;
using UnityEngine;

namespace Deepspace
{
    // Memory Farm wall/floor HUD added on top of the scene panels: the player "ear tag" score strip
    // (Question/Reveal) and the floor watch instruction. Built once (Editor bake or first Play), then only updated.
    [DisallowMultipleComponent]
    public sealed class MemoryFarmPrototypeHud : MonoBehaviour
    {
        // The row of tags along the top of the wall, as fractions of the wall. Six tags fill it; fewer stay the same size, centred.
        // Six tags span .08 to .92, just inside the barn doors.
        const float StripBottom = .80f, StripTop = .992f;
        const float TagWidth = .125f, TagPitch = .143f;
        const float WallDesignHeight = 2160f;
        // Inside one tag. The score takes the whole width until the reveal, then moves over for the verdict.
        const float ScoreLeft = .08f, ScoreBottom = .06f, ScoreTop = .62f, ScoreRight = .92f, ScoreRightWithVerdict = .42f;

        [SerializeField] RectTransform scoreStrip;
        [SerializeField] TMP_Text floorWatch, answerInstruction;
        [SerializeField] RectTransform[] tags = new RectTransform[6];
        [SerializeField] TMP_Text[] tagNames = new TMP_Text[6], tagScores = new TMP_Text[6], tagVerdicts = new TMP_Text[6];
        // Outfit Black / Bold, set by the Editor bake so the fonts travel with the scene into builds.
        [SerializeField] TMP_FontAsset themeBlack, themeBold;

        UiThemeKit.Plate watchPlate, answerPlate, wallWatchPlate;

        // 2026-12-01 game UI set (Memory Farm UI mock-up GamePlayEX): each tag is a player-colour header with the name and a
        // cream score box under it, three tags left of the top plank and three right of it. Set by ApplyGameSkin.
        bool gameSkin;
        // The prefab row of tags (WallPlayerTags) when it exists; the code-built tags below are the fallback.
        WallPlayerTags wallTags;
        const float SkinStripBottom = .79f, SkinStripTop = .965f, SkinTagWidth = .062f;
        // Tag centres: Players 1-3 from the far left, Players 4-6 right of the plank (mock-up GamePlayEX).
        static readonly float[] LeftSlots = { .066f, .194f, .311f }, RightSlots = { .689f, .817f, .934f };
        static readonly string[] HeaderArt = { "Player_Red", "Player_Blue", "Player_Yellow", "Player_Green", "Player_Purple", "Player_Pink" };
        static readonly Vector2 HeaderBorder = new(70f, 70f), ScoreBoxBorder = new(110f, 110f);
        // 2026-11-27 "เอาคำตรงจอพื้นไปอยู่จอกำแพงด้านล่าง จอพื้นควรไม่มีอะไร": the Watch line moved to a sign along the bottom of
        // the wall, since players hardly look down; the floor sign stays hidden. Built at runtime on first use.
        TMP_Text wallWatch;
        readonly UiThemeKit.Plate[] tagPlates = new UiThemeKit.Plate[6], tagBands = new UiThemeKit.Plate[6];
        // Sized for the fallback row's six tags.
        readonly int[] shownScores = { -1, -1, -1, -1, -1, -1 };
        readonly float[] punchAge = { 9, 9, 9, 9, 9, 9 };
        bool reveal;

        public TMP_FontAsset ThemeBlack => themeBlack;
        public TMP_FontAsset ThemeBold => themeBold;
        public void SetFonts(TMP_FontAsset black, TMP_FontAsset bold) { themeBlack = black; themeBold = bold; }
        // The wall panel the HUD's tags and Watch line sit on (the Editor puts the WallPlayerTags prefab here).
        public RectTransform WallRoot => scoreStrip != null ? scoreStrip.parent as RectTransform : null;

        public bool Built => scoreStrip != null && tags != null && tags.Length == 6 && tags[0] != null;

        public void Build(RectTransform wall, RectTransform floor, TMP_Text template)
        {
            if (wall == null || floor == null || template == null) return;
            MemoryFarmTheme.UseFonts(themeBlack != null ? themeBlack : template.font, themeBold);
            float h = Mathf.Max(1, wall.rect.height), u = h / 2160f, fu = floor.rect.height / (float)FloorDisplaySettings.Height;
            var root = Rect(wall, "Prototype HUD == Memory Farm", 0, 0, 1, 1);
            scoreStrip = Rect(root, "Wall Player Scores", .02f, .012f, .98f, .235f);
            // The old plain-text strip (before the ear tags) is replaced, not kept alongside.
            for (int i = 0; i < 6; i++)
            {
                var old = scoreStrip.Find("Player Score " + (i + 1));
                if (old != null) DestroyImmediate(old.gameObject);
            }
            if (tags == null || tags.Length != 6) tags = new RectTransform[6];
            if (tagNames == null || tagNames.Length != 6) tagNames = new TMP_Text[6];
            if (tagScores == null || tagScores.Length != 6) tagScores = new TMP_Text[6];
            if (tagVerdicts == null || tagVerdicts.Length != 6) tagVerdicts = new TMP_Text[6];
            for (int i = 0; i < 6; i++) BuildTag(i, u);
            scoreStrip.gameObject.SetActive(false);

            // Floor: cream plank sign in the middle of the meadow during Watch.
            var watchSign = MemoryFarmTheme.Sign(floor, "Watch sign", MemoryFarmTheme.Cream, fu, true, false, 34, 12);
            UiThemeKit.Place(watchSign.rect, .16f, .41f, .84f, .59f);
            floorWatch = Text(floor, "Memory Farm == Watch Instruction", .19f, .43f, .81f, .57f, floor.rect.height * .07f);
            MemoryFarmTheme.StyleText(floorWatch, true, MemoryFarmTheme.Ink, 0, default, 3);
            floorWatch.text = MemoryFarmText.WatchLine;   // kept hidden: the wall shows this line now (EnsureWallWatch)
            // Under the player cursors, so nobody's ring disappears behind the sign.
            var cursors = floor.Find("Panel == Character");
            if (cursors != null)
            {
                int index = cursors.GetSiblingIndex();
                floorWatch.transform.SetSiblingIndex(index);
                watchSign.rect.SetSiblingIndex(index);
            }
            UiThemeKit.PutBehind(watchSign.rect, floorWatch.transform);
            floorWatch.gameObject.SetActive(false);
            watchSign.rect.gameObject.SetActive(false);

            foreach (var text in wall.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == "Text (TMP) == Answer") { answerInstruction = text; break; }
            Bind();
        }

        // One ear tag: dark-wood frame, cream body, player-colour band with the name, big score, verdict stamp underneath.
        void BuildTag(int i, float u)
        {
            var tag = Rect(scoreStrip, "Player Tag " + (i + 1), i / 6f, 0, (i + 1) / 6f, 1);
            var plate = MemoryFarmTheme.Sign(tag, "Tag", MemoryFarmTheme.Cream, u, true, true, 70, 16);
            UiThemeKit.Stretch(plate.rect, 10 * u);
            plate.rect.SetAsFirstSibling();
            if (plate.trim != null) plate.trim.enabled = false; // lit for the leader at runtime
            var band = UiThemeKit.MakePlate(plate.fill.rectTransform, "Band", MemoryFarmTheme.WoodDark, Color.white, 40 * u, 7 * u);
            UiThemeKit.Place(band.rect, .06f, .70f, .94f, .95f);
            tagNames[i] = Text(tag, "Name", .10f, .71f, .90f, .94f, 88 * u);
            tagScores[i] = Text(tag, "Score", .08f, .24f, .92f, .70f, 220 * u);
            MemoryFarmTheme.StyleText(tagScores[i], true, MemoryFarmTheme.Ink);
            tagVerdicts[i] = Text(tag, "Verdict", .08f, .06f, .92f, .25f, 70 * u);
            MemoryFarmTheme.StyleText(tagVerdicts[i], true, MemoryFarmTheme.Grass, 0, default, 6);
            tagVerdicts[i].text = "";
            tags[i] = tag;
        }

        // Finds the plates by name (built or baked); nothing is moved or restyled here.
        public void Bind()
        {
            MemoryFarmTheme.UseFonts(themeBlack, themeBold);
            var floor = floorWatch != null ? floorWatch.transform.parent : null;
            watchPlate = UiThemeKit.FindPlate(floor, "Watch sign");
            answerPlate = answerInstruction != null ? UiThemeKit.FindPlate(answerInstruction.transform.parent, "Answer sign") : null;
            for (int i = 0; i < 6; i++)
            {
                tagPlates[i] = tags != null && i < tags.Length && tags[i] != null ? UiThemeKit.FindPlate(tags[i], "Tag") : null;
                tagBands[i] = tagPlates[i] != null && tagPlates[i].fill != null ? UiThemeKit.FindPlate(tagPlates[i].fill.transform, "Band") : null;
            }
        }

        // Moves the tags to one short row along the top of the wall. Runs after Build or Bind, over baked tags too.
        public void LayOutScoresAlongTop(float wallHeight)
        {
            if (scoreStrip == null) return;
            float u = wallHeight / WallDesignHeight;
            UiThemeKit.Place(scoreStrip, 0, StripBottom, 1, StripTop);
            for (int i = 0; i < tags.Length; i++)
            {
                if (tagBands[i] != null) UiThemeKit.Place(tagBands[i].rect, .06f, .63f, .94f, .91f);
                PlaceTagText(tagNames[i], .10f, .64f, .90f, .90f, 88 * u);
                PlaceTagText(tagScores[i], ScoreLeft, ScoreBottom, ScoreRight, ScoreTop, 190 * u);
                PlaceTagText(tagVerdicts[i], ScoreRightWithVerdict, .08f, .94f, .60f, 100 * u);
            }
        }

        static void PlaceTagText(TMP_Text text, float left, float bottom, float right, float top, float size)
        {
            if (text == null) return;
            UiThemeKit.Place(text.rectTransform, left, bottom, right, top);
            UiThemeKit.Size(text, size, .5f);
        }

        // count lays out the tags.
        public void ShowState(string phase, int count)
        {
            if (scoreStrip == null || floorWatch == null) return;
            bool question = phase == "Question";
            reveal = phase == "Reveal";
            // The baked answer sign stays hidden: the question board shows the answer now (MemoryFarmAnswerBoard).
            if (answerInstruction != null)
            {
                answerInstruction.gameObject.SetActive(false);
                UiThemeKit.Sync(answerPlate, answerInstruction);
            }
            // 2026-12-01: the scores stay up through the whole round - the walk, the counts, the question, the reveal, the rule
            // card and the minigame - as in the Memory Farm UI mock-ups.
            bool playing = question || reveal || phase == "Watch" || phase == "Countdown" || phase == "Rule" || phase == "Minigame";
            if (wallTags != null)
            {
                scoreStrip.gameObject.SetActive(false);
                wallTags.gameObject.SetActive(playing);
                wallTags.SetCount(count);
            }
            else scoreStrip.gameObject.SetActive(gameSkin ? playing : question || reveal);
            floorWatch.gameObject.SetActive(false);
            UiThemeKit.Sync(watchPlate, floorWatch);
            EnsureWallWatch();
            if (wallWatch != null)
            {
                wallWatch.text = MemoryFarmText.WatchLine.ToUpperInvariant();
                wallWatch.gameObject.SetActive(phase == "Watch");
                UiThemeKit.Sync(wallWatchPlate, wallWatch);
            }
            if (wallTags != null) return;
            // The code-built fallback row has six tags (players past that show only on the WallPlayerTags prefab).
            count = Mathf.Clamp(count, 1, tags.Length);
            if (gameSkin) { PlaceSkinnedTags(count); return; }
            // Whatever the player count, the row as a whole stays centred on the wall.
            float rowWidth = TagPitch * (count - 1) + TagWidth, start = .5f - rowWidth * .5f;
            float scoreRight = reveal ? ScoreRightWithVerdict : ScoreRight;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == null) continue;
                bool active = i < count;
                tags[i].gameObject.SetActive(active);
                if (!active) continue;
                float left = start + TagPitch * i;
                UiThemeKit.Place(tags[i], left, 0, left + TagWidth, 1);
                // Only the anchor: UiThemeKit.Place would also reset the scale that the score punch animates.
                if (tagScores[i] != null) tagScores[i].rectTransform.anchorMax = new Vector2(scoreRight, ScoreTop);
            }
        }

        // label is the name on the tag (the launcher's customer name, 2026-11-27); empty shows "Player N".
        public void SetPlayer(int index, int score, Color color, string verdict, string label = null)
        {
            // 2026-12-01 "เอา correct และ missed ออก": the tags show no CORRECT / MISSED / ABSENT line any more.
            verdict = "";
            if (wallTags != null)
            {
                wallTags.SetPlayer(index, string.IsNullOrEmpty(label) ? $"Player {index + 1}" : label, score, verdict, color);
                return;
            }
            if (tags == null || index < 0 || index >= tags.Length || tags[index] == null) return;
            if (tagNames[index] != null)
            {
                tagNames[index].text = string.IsNullOrEmpty(label) ? $"Player {index + 1}" : label;
                // A launcher name never runs past the band: it shrinks first, then ends in "…".
                tagNames[index].overflowMode = TextOverflowModes.Ellipsis;
                tagNames[index].color = gameSkin ? Color.white : MemoryFarmTheme.InkOn(color);
            }
            if (tagBands[index] != null && tagBands[index].fill != null) tagBands[index].fill.color = color;
            if (tagScores[index] != null) tagScores[index].text = score.ToString();
            if (tagVerdicts[index] != null)
            {
                bool right = verdict == "CORRECT";
                // บาส 2026-11-02 bug hunt: an absent player (no signal / dropped) sat the question out - neutral tag, not a red MISSED.
                bool absent = verdict == "ABSENT";
                tagVerdicts[index].text = string.IsNullOrEmpty(verdict) ? "" : right ? "CORRECT" : absent ? "ABSENT" : "MISSED";
                tagVerdicts[index].color = right ? MemoryFarmTheme.Grass : absent ? MemoryFarmTheme.Faded : MemoryFarmTheme.Wrong;
            }
            if (shownScores[index] >= 0 && score > shownScores[index]) punchAge[index] = 0;
            shownScores[index] = score;
        }

        // Score punch on every point; the leader's tag gets a straw trim and halo while scores are showing.
        void Update()
        {
            float dt = Time.unscaledDeltaTime, pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * 1.1f);
            int top = 0;
            foreach (var s in shownScores) top = Mathf.Max(top, s);
            for (int i = 0; i < tags.Length; i++)
            {
                var plate = tagPlates[i];
                if (plate == null || tags[i] == null || !tags[i].gameObject.activeInHierarchy) continue;
                punchAge[i] += dt;
                if (tagScores[i] != null) tagScores[i].transform.localScale = Vector3.one * UiThemeKit.Punch(punchAge[i], .3f);
                float flash = Mathf.Clamp01(1 - punchAge[i] / .4f);
                bool lead = top > 0 && shownScores[i] == top;
                // A drawn tag hides its flat fill and trim (MemoryFarmWallSkin), so only a flat tag lights its trim; the glow marks a drawn leader.
                bool flatTag = plate.fill == null || plate.fill.enabled;
                if (plate.trim != null) { plate.trim.enabled = lead && flatTag; plate.trim.color = Color.Lerp(MemoryFarmTheme.StrawDeep, MemoryFarmTheme.Straw, pulse); }
                if (plate.glow != null) plate.glow.color = UiThemeKit.Alpha(MemoryFarmTheme.Straw, Mathf.Max(lead ? .2f + .3f * pulse : 0, flash * .8f));
                if (plate.fill != null) plate.fill.color = Color.Lerp(MemoryFarmTheme.Cream, MemoryFarmTheme.Straw, flash * .6f);
            }
            if (answerInstruction != null)
                answerInstruction.transform.localScale = Vector3.one * (reveal && answerInstruction.gameObject.activeInHierarchy ? 1 + .04f * pulse : 1);
        }

        // The new look for the tags: the drawn ear tags are hidden and each gets the mock-up's header and score box. Runs once
        // at start-up, after LayOutScoresAlongTop, over baked and freshly built tags alike.
        public void ApplyGameSkin(float wallHeight)
        {
            if (gameSkin || scoreStrip == null || tags == null) return;
            gameSkin = true;
            // The copy placed in the scene (adjusted by hand on the wall) wins; without one the prefab is put on the wall here.
            wallTags = WallRoot != null ? WallRoot.GetComponentInChildren<WallPlayerTags>(true) : null;
            if (wallTags != null)
            {
                wallTags.gameObject.SetActive(false);
                scoreStrip.gameObject.SetActive(false);
                return;
            }
            var prefab = Resources.Load<WallPlayerTags>(WallPlayerTags.ResourcePath);
            if (prefab != null && scoreStrip.parent is RectTransform wall)
            {
                wallTags = Instantiate(prefab, wall, false);
                wallTags.name = "Wall Player Tags";
                var rect = (RectTransform)wallTags.transform;
                UiThemeKit.Stretch(rect, 0);
                rect.SetAsLastSibling();
                wallTags.FitWall(wallHeight);
                wallTags.gameObject.SetActive(false);
                scoreStrip.gameObject.SetActive(false);
                return;
            }
            UiThemeKit.Place(scoreStrip, 0, SkinStripBottom, 1, SkinStripTop);
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == null) continue;
                HidePlate(tagPlates[i]);
                HidePlate(tagBands[i]);
                var box = GameUiArt.Sliced(tags[i], "Score box", "ScoreBox", ScoreBoxBorder, wallHeight, .1f, 0f, .9f, .7f);
                var header = GameUiArt.Sliced(tags[i], "Header", HeaderArt[i], HeaderBorder, wallHeight, 0f, .58f, 1f, 1f);
                box.transform.SetAsLastSibling();
                header.transform.SetAsLastSibling();
                float strip = (SkinStripTop - SkinStripBottom) * wallHeight;
                Reparent(tagNames[i], tags[i], .07f, .61f, .93f, .97f, strip * .27f, Color.white);
                Reparent(tagScores[i], tags[i], .15f, .04f, .85f, .56f, strip * .44f, MemoryFarmTheme.Ink);
                Reparent(tagVerdicts[i], tags[i], -.2f, -.3f, 1.2f, -.02f, strip * .17f, MemoryFarmTheme.Grass);
            }
        }

        static void HidePlate(UiThemeKit.Plate plate)
        {
            if (plate == null) return;
            foreach (var graphic in new[] { plate.frame, plate.fill, plate.trim, plate.glow, plate.gloss })
                if (graphic != null) graphic.enabled = false;
        }

        static void Reparent(TMP_Text text, RectTransform tag, float left, float bottom, float right, float top, float size, Color color)
        {
            if (text == null) return;
            text.rectTransform.SetParent(tag, false);
            UiThemeKit.Place(text.rectTransform, left, bottom, right, top);
            UiThemeKit.Size(text, size, .45f);
            text.alignment = TextAlignmentOptions.Center;
            MemoryFarmTheme.StyleText(text, true, color, 0, default, 1);
            text.transform.SetAsLastSibling();
        }

        // Fallback when the WallPlayerTags prefab is missing; the same middle-out filling as the prefab.
        void PlaceSkinnedTags(int count)
        {
            int left = Mathf.Min(LeftSlots.Length, (count + 1) / 2);
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == null) continue;
                bool active = i < count;
                tags[i].gameObject.SetActive(active);
                if (!active) continue;
                float centre = i < left ? LeftSlots[LeftSlots.Length - left + i] : RightSlots[i - left];
                UiThemeKit.Place(tags[i], centre - SkinTagWidth * .5f, 0, centre + SkinTagWidth * .5f, 1);
            }
        }

        // The wall's Watch line along the bottom (2026-12-01 Memory Farm UI mock-up): spaced white words on a soft dark band
        // that fades out at its ends, over the parade's scenery.
        void EnsureWallWatch()
        {
            if (wallWatch != null || scoreStrip == null || !(scoreStrip.parent is RectTransform wall)) return;
            float h = Mathf.Max(1, wall.rect.height);
            var band = GameUiArt.Picture(wall, "Wall Watch band", "WatchStrip", .14f, 0f, .86f, .1f);
            wallWatchPlate = new UiThemeKit.Plate { rect = band.rectTransform };
            wallWatch = Text(wall, "Memory Farm == Wall Watch Instruction", .2f, .012f, .8f, .082f, h * .042f);
            MemoryFarmTheme.StyleText(wallWatch, true, Color.white, 0, default, 0);
            // A fixed size with gentle letter spacing and real word gaps: large spacing on an auto-sized line spread the
            // letters unevenly and ate the spaces ("FARMERSAND", fixed 2026-12-01).
            wallWatch.enableAutoSizing = false;
            wallWatch.fontSize = h * .038f;
            wallWatch.characterSpacing = 8f;
            wallWatch.wordSpacing = 25f;
            band.rectTransform.SetAsLastSibling();
            wallWatch.transform.SetAsLastSibling();
            wallWatch.gameObject.SetActive(false);
            band.gameObject.SetActive(false);
        }

        static RectTransform Rect(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var r = UiThemeKit.Child((RectTransform)parent, name);
            UiThemeKit.Place(r, left, bottom, right, top);
            return r;
        }

        static TMP_Text Text(Transform parent, string name, float left, float bottom, float right, float top, float size)
        {
            var t = UiThemeKit.Text((RectTransform)parent, name, MemoryFarmTheme.Black);
            UiThemeKit.Place(t.rectTransform, left, bottom, right, top);
            t.alignment = TextAlignmentOptions.Center;
            UiThemeKit.Size(t, Mathf.Max(24f, size), .5f);
            return t;
        }
    }
}
