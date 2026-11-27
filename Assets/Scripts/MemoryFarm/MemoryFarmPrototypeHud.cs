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
        // 2026-11-27 "เอาคำตรงจอพื้นไปอยู่จอกำแพงด้านล่าง จอพื้นควรไม่มีอะไร": the Watch line moved to a sign along the bottom of
        // the wall, since players hardly look down; the floor sign stays hidden. Built at runtime on first use.
        TMP_Text wallWatch;
        const string WatchLine = "Watch the farmers and remember the sequence";
        readonly UiThemeKit.Plate[] tagPlates = new UiThemeKit.Plate[6], tagBands = new UiThemeKit.Plate[6];
        readonly int[] shownScores = { -1, -1, -1, -1, -1, -1 };
        readonly float[] punchAge = { 9, 9, 9, 9, 9, 9 };
        bool reveal;

        public TMP_FontAsset ThemeBlack => themeBlack;
        public TMP_FontAsset ThemeBold => themeBold;
        public void SetFonts(TMP_FontAsset black, TMP_FontAsset bold) { themeBlack = black; themeBold = bold; }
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
            floorWatch.text = WatchLine;   // kept hidden: the wall shows this line now (EnsureWallWatch)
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
            scoreStrip.gameObject.SetActive(question || reveal);
            floorWatch.gameObject.SetActive(false);
            UiThemeKit.Sync(watchPlate, floorWatch);
            EnsureWallWatch();
            if (wallWatch != null)
            {
                wallWatch.gameObject.SetActive(phase == "Watch");
                UiThemeKit.Sync(wallWatchPlate, wallWatch);
            }
            count = Mathf.Clamp(count, 1, 6);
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
            if (tags == null || index < 0 || index >= tags.Length || tags[index] == null) return;
            if (tagNames[index] != null)
            {
                tagNames[index].text = string.IsNullOrEmpty(label) ? $"Player {index + 1}" : label;
                // A launcher name never runs past the band: it shrinks first, then ends in "…".
                tagNames[index].overflowMode = TextOverflowModes.Ellipsis;
                tagNames[index].color = MemoryFarmTheme.InkOn(color);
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

        // The wall's Watch sign: a cream board across the bottom middle of the wall, over the parade's scenery.
        void EnsureWallWatch()
        {
            if (wallWatch != null || scoreStrip == null || !(scoreStrip.parent is RectTransform wall)) return;
            float u = Mathf.Max(1, wall.rect.height) / WallDesignHeight;
            wallWatchPlate = MemoryFarmTheme.Sign(wall, "Wall Watch sign", MemoryFarmTheme.Cream, u, true, false, 34, 12);
            UiThemeKit.Place(wallWatchPlate.rect, .27f, .035f, .73f, .135f);
            wallWatch = Text(wall, "Memory Farm == Wall Watch Instruction", .29f, .045f, .71f, .125f, 96 * u);
            MemoryFarmTheme.StyleText(wallWatch, true, MemoryFarmTheme.Ink, 0, default, 3);
            wallWatch.text = WatchLine;
            wallWatchPlate.rect.SetAsLastSibling();
            wallWatch.transform.SetAsLastSibling();
            wallWatch.gameObject.SetActive(false);
            wallWatchPlate.rect.gameObject.SetActive(false);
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
