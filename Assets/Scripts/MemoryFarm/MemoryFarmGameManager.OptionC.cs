using System.Collections.Generic;
using FortalReplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // บาส 2026-10-21 (แบบ C, web prototype claude.ai/artifact/2dvdkh5nDH1iY6DSDUikHL): Memory Farm stretched toward the
    // 15-minute venue slot without just repeating sets. Five sets: 4 / 5 / 6 farmers as before, then
    //  • set 4 DOUBLE QUESTION: one 6-farmer parade, two questions in a row (two different kinds),
    //  • set 5 FINAL ROUND x2: points x2, and some parades end with a quick re-walk minus one farmer - "who is missing?",
    // a rule card before each of those, and a floor minigame instead of the set break after sets 2 and 4 (CHICKEN CHASE,
    // EGG HUNT) so players move between the long watch-and-stand stretches. Balance Note B1/E values stay as they were
    // (8 s to answer, 4/5/6 farmers, no penalty for a wrong answer). Minigame points go into the same score.
    // Look: the farm's own wooden signs, cream boards, straw and barn red (MemoryFarmTheme), and on the floor the same
    // picture chickens and eggs from ART/Minigame (MemoryFarmFloorStage).
    public sealed partial class MemoryFarmGameManager
    {
        [Header("แบบ C (15 min, 2026-10-21)")]
        [SerializeField] int doubleQuestionSet = 4;
        [SerializeField] int finalSet = 5;
        [SerializeField, Min(1)] int finalScoreMultiplier = 2;
        [Tooltip("Final set: chance a parade ends with a quick re-walk without one farmer and asks who is missing.")]
        [SerializeField, Range(0f, 1f)] float missingQuestionChance = .35f;
        [SerializeField, Min(.2f)] float rewalkSeconds = 1.1f;
        [Tooltip("How long the WHO IS MISSING? notice stays open before the re-walk; its entrance and exit play on top of this.")]
        [SerializeField, Min(0f)] float missingNoticeSeconds = 1.4f;
        [SerializeField, Min(0f)] float ruleCardSeconds = 4f;
        // บาส 2026-11-02 (C): a third minigame after set 3 - the longest stretch of watch-and-answer drops from ~5 to ~4 min
        [Tooltip("A floor minigame replaces the set break after these sets (1-based), alternating CHICKEN CHASE, EGG HUNT, CHICKEN CHASE...")]
        [SerializeField] int[] minigameAfterSets = { 2, 3, 4 };
        [SerializeField, Min(0f)] float miniIntroSeconds = 5f;
        // บาส 2026-11-02: 40 -> 55 s ("เพิ่มเวลามินิเกม") - the game measured ~14:10, this brings it to ~15 min with more
        // time on the move instead of more watch-and-stand
        [SerializeField, Min(0f)] float miniPlaySeconds = 55f;
        [Tooltip("How long the TIME'S UP sign stays open for reading; its entrance and exit play on top of this.")]
        [SerializeField, Min(0f)] float miniTimeOutSeconds = 1.6f;
        [SerializeField] int miniCatchPoints = 2, miniGoldPoints = 5;

        // ------------------------------------------------------------------ parade twists
        int ruleShownSet, questionInParade, firstQuestionKind = -1, missingIndex = -1;
        bool missingThisParade, rewatching;
        readonly List<ParadeItem> fullParade = new();

        bool DoubleSet => currentSet == doubleQuestionSet;
        bool FinalSet => currentSet == finalSet;
        int ScoreMultiplier => FinalSet ? Mathf.Max(1, finalScoreMultiplier) : 1;
        // False for a set without a rule of its own.
        bool HasRule(int set) => set == doubleQuestionSet || set == finalSet;
        TwoLanguageLine RuleTitle(int set) => set == doubleQuestionSet ? MemoryFarmText.DoubleTitle : MemoryFarmText.FinalTitle(Mathf.Max(1, finalScoreMultiplier));
        // The replay log's rule name, English whatever the players see.
        string RuleLogName(int set) => set == doubleQuestionSet ? "DOUBLE QUESTION" : $"FINAL ROUND ×{Mathf.Max(1, finalScoreMultiplier)}";
        string RuleLine(int set) => set == doubleQuestionSet ? MemoryFarmText.DoubleRule : MemoryFarmText.FinalRule(Mathf.Max(1, finalScoreMultiplier));

        void ResetOptionC()
        {
            ruleShownSet = 0; countedSet = 0; questionInParade = 0; firstQuestionKind = -1; missingThisParade = rewatching = rewalkWaitsForVoice = false; fullParade.Clear();
            HideOptionCUi();
        }

        void HideOptionCUi()
        {
            ShowRuleUi(false);
            EndMinigame();
        }

        // StartWatch asks first: a set with a new rule opens with its card (once per set).
        bool RuleCardDue() => currentSection == 1 && ruleCardSeconds > 0 && HasRule(currentSet) && ruleShownSet != currentSet;

        void StartRuleCard()
        {
            ruleShownSet = currentSet;
            sceneJuice?.Clear();
            if (farmVfx != null) farmVfx.Clear();
            state = GameState.Rule;
            stateTimer = ruleCardSeconds;
            ruleAge = 0;
            ClearParadeViews();
            HideQuestion();
            SetStagePauseVisible(false);
            SetSetAndSectionVisible(false);
            ShowRuleUi(true);
            if (sfx != null) sfx.Play(MemoryFarmSound.Rule);
            VoiceOnRuleCard(currentSet);
            if (music != null) music.Duck(1f);
            ReplayLog.Event("rule_card", 0, 4, null, ReplayLog.Data().Add("set", currentSet).Add("rule", RuleLogName(currentSet)).Add("scores", ReplayScores()));
        }

        void UpdateRuleCard(float dt)
        {
            stateTimer -= dt; ruleAge += dt;
            AnimateRuleUi();
            if (stateTimer > 0f) return;
            ShowRuleUi(false);
            StartWatch();
        }

        // After GenerateParade: decide this parade's twist.
        void PrepareParade()
        {
            questionInParade = 0; firstQuestionKind = -1; rewatching = false; missingIndex = -1;
            missingThisParade = FinalSet && parade.Count >= 2 && Random.value < missingQuestionChance;
            if (missingThisParade)
            {
                missingIndex = Random.Range(0, parade.Count);
                // Nobody else may look like the missing farmer, or "who is missing?" has two right answers.
                for (int guard = 0; guard < 60 && LookTaken(parade, missingIndex); guard++)
                    parade[missingIndex] = new ParadeItem { Farmer = Random.Range(0, farmerTypes.Length), Held = Random.Range(0, HeldTypes.Length), Female = Random.value < .5f };
            }
            fullParade.Clear(); fullParade.AddRange(parade);
        }

        static bool SameLook(ParadeItem a, ParadeItem b) => a.Farmer == b.Farmer && a.Held == b.Held;
        static bool LookTaken(List<ParadeItem> list, int index)
        {
            for (int i = 0; i < list.Count; i++) if (i != index && SameLook(list[i], list[index])) return true;
            return false;
        }

        // End of the parade in the final set: walk it again, quickly, without the missing farmer.
        bool BeginRewatch()
        {
            if (!missingThisParade || rewatching || missingIndex < 0) return false;
            rewatching = true;
            parade.Clear();
            for (int i = 0; i < fullParade.Count; i++) if (i != missingIndex) parade.Add(fullParade[i]);
            walkPaces.Clear();
            for (int i = 0; i < parade.Count; i++) walkPaces.Add(rewalkSeconds);
            walkingIndex = 0; walkTimer = 0f;
            ClearParadeViews();
            OpenMissingNotice();
            if (missingNotice == null) StartRewalk();
            ReplayLog.Event("missing_rewalk", 0, 0, null, ReplayLog.Data().Add("set", currentSet).Add("question", currentSection).Add("farmers", fullParade.Count).Add("missing", missingIndex + 1));
            return true;
        }

        // 2026-12-03 "ขึ้น pop up ตรงกลางใหญ่ๆ ว่าใครหายไป ก่อนที่ NPC จะเดินใหม่": the re-walk waits for this notice to come and go.
        WallNotice missingNotice;

        void OpenMissingNotice()
        {
            if (missingNotice == null && cutsceneArea != null && OptionCWallParent != null)
                missingNotice = WallNotice.WhoIsMissing(OptionCWallParent, Mathf.Max(1f, cutsceneArea.rect.height));
            if (missingNotice == null) return;
            missingNotice.Write(MemoryFarmText.WhoIsMissing);
            missingNotice.Open(missingNoticeSeconds);
            if (sfx != null) sfx.Play(MemoryFarmSound.WhoIsMissing);
            VoiceOnMissingNotice();
        }

        // True while the notice is up; the farmers set off as it ends.
        bool MissingNoticeHolds(float dt)
        {
            if (missingNotice == null) return false;
            if (!missingNotice.Finished)
            {
                missingNotice.Step(dt);
                if (!missingNotice.Finished) return true;
                rewalkWaitsForVoice = true;
            }
            if (!rewalkWaitsForVoice) return false;
            // 2026-12-08: Thomas's "who's missing?" is heard to its end before the farmers set off again
            if (VoiceBusy) return true;
            rewalkWaitsForVoice = false;
            StartRewalk();
            return true;
        }
        bool rewalkWaitsForVoice;

        void StartRewalk()
        {
            if (sfx != null) sfx.Play(MemoryFarmSound.Whoosh);
            ShowCurrentFarmer();
        }

        // DOUBLE QUESTION: after the first reveal of a parade, ask the second one (different kind, same parade).
        bool SecondQuestionDue()
        {
            if (!DoubleSet || missingThisParade || questionInParade != 0) return false;
            questionInParade = 1;
            return true;
        }

        int NextQuestionKind()
        {
            int kind = Random.Range(0, 4);
            if (questionInParade == 1 && firstQuestionKind >= 0) while (kind == firstQuestionKind) kind = Random.Range(0, 4);
            if (questionInParade == 0) firstQuestionKind = kind;
            return kind;
        }

        string LookName(ParadeItem p) => $"{farmerTypes[p.Farmer].Name}\n{HeldTypes[p.Held].Name}";

        void MakeMissingQuestion()
        {
            int n = Mathf.Max(2, Mathf.Min(4, choiceImages.Count));
            var missing = fullParade[missingIndex];
            var options = new List<ParadeItem> { missing };
            var order = new List<int>(); for (int i = 0; i < fullParade.Count; i++) order.Add(i);
            Shuffle(order);
            foreach (int i in order) { if (options.Count >= n) break; if (!options.Exists(o => SameLook(o, fullParade[i]))) options.Add(fullParade[i]); }
            for (int guard = 0; options.Count < n && guard < 200; guard++)
            {
                var extra = new ParadeItem { Farmer = Random.Range(0, farmerTypes.Length), Held = Random.Range(0, HeldTypes.Length) };
                if (!options.Exists(o => SameLook(o, extra))) options.Add(extra);
            }
            Shuffle(options);
            var choices = new string[options.Count];
            for (int i = 0; i < options.Count; i++) choices[i] = LookName(options[i]);
            question = new QuestionState { Line = MemoryFarmText.AskMissing(QuestionPrefix()), Choices = choices, AnswerIndex = options.FindIndex(o => SameLook(o, missing)), Type = "missing_farmer",
                SizingWords = EveryLookName() };
        }

        // Every "<colour>\n<thing>" a missing-farmer card can read.
        string[] EveryLookName()
        {
            var names = new List<string>();
            for (int f = 0; f < farmerTypes.Length; f++)
                for (int h = 0; h < HeldTypes.Length; h++)
                    names.Add(LookName(new ParadeItem { Farmer = f, Held = h }));
            return names.ToArray();
        }

        // On the question board itself: which of the two (DOUBLE QUESTION). The final set's x2 is told by its rule card instead.
        string QuestionPrefix() => DoubleSet ? $"Q{questionInParade + 1}/2 · " : "";
        string QuestionLabel() => MemoryFarmText.QuestionOf(currentSection, sectionsPerSet) + (DoubleSet ? $" · {questionInParade + 1}/2" : "") + (FinalSet ? $" · ×{ScoreMultiplier}" : "");

        // ------------------------------------------------------------------ rule card UI
        RectTransform ruleWall, ruleFloor;
        UiThemeKit.Plate ruleRibbon;
        TMP_Text ruleTitle, ruleLine, ruleKicker, ruleFloorTitle;
        float ruleAge;

        RectTransform OptionCWallParent => WallUi != null ? WallUi : cutsceneArea;

        void ShowRuleUi(bool show)
        {
            if (!show) { if (ruleWall != null) ruleWall.gameObject.SetActive(false); if (ruleFloor != null) ruleFloor.gameObject.SetActive(false); return; }
            var wallParent = OptionCWallParent;
            if (wallParent == null || playArea == null) return;
            float h = Mathf.Max(1, cutsceneArea.rect.height), u = h / 2160f;
            if (ruleWall == null)
            {
                ruleWall = UiThemeKit.Child(wallParent, "Panel == Rule Card");
                UiThemeKit.Stretch(ruleWall, 0);
                UiThemeKit.Paint(ruleWall, MemoryFarmTheme.Shade);
                var poster = MemoryFarmTheme.Sign(ruleWall, "Rule poster", MemoryFarmTheme.Cream, u, true, false, 60, 20);
                UiThemeKit.Place(poster.rect, .27f, .24f, .73f, .66f);
                ruleRibbon = MemoryFarmTheme.Sign(ruleWall, "Rule ribbon", MemoryFarmTheme.BarnRed, u, true, true, 46, 16);
                UiThemeKit.Place(ruleRibbon.rect, .31f, .60f, .69f, .75f);
                // 2026-12-01 Memory Farm UI mock-up: white title on the dark pill with the scarecrow on its left end.
                ruleTitle = UiThemeKit.Text(ruleRibbon.rect, "Rule title", MemoryFarmTheme.Black);
                Style(ruleTitle, ruleRibbon.rect, .2f, .1f, .96f, .9f, h * .07f);
                MemoryFarmTheme.StyleText(ruleTitle, true, Color.white, 0, default, 3);
                GameUiArt.Picture(ruleRibbon.rect, "Rule scarecrow", "Scarecrow", -.1f, -.15f, .2f, 1.25f, true);
                ruleKicker = UiThemeKit.Text(ruleWall, "Rule set", MemoryFarmTheme.Bold);
                Style(ruleKicker, ruleWall, .33f, .52f, .67f, .58f, h * .045f);
                MemoryFarmTheme.StyleText(ruleKicker, true, MemoryFarmTheme.InkSoft, 0, default, 4);
                ruleLine = UiThemeKit.Text(ruleWall, "Rule line", MemoryFarmTheme.Bold);
                Style(ruleLine, ruleWall, .30f, .29f, .70f, .50f, h * .055f);
                MemoryFarmTheme.StyleText(ruleLine, false, MemoryFarmTheme.Ink, 0, default, 1);
                ruleLine.textWrappingMode = TextWrappingModes.Normal;

                ruleFloor = UiThemeKit.Child(playArea, "Panel == Rule Card Floor");
                UiThemeKit.Stretch(ruleFloor, 0);
                float fu = Mathf.Max(1, playArea.rect.height) / (float)FloorDisplaySettings.Height;
                var plank = MemoryFarmTheme.Sign(ruleFloor, "Rule floor sign", MemoryFarmTheme.Wood, fu, true, false, 40, 14);
                UiThemeKit.Place(plank.rect, .26f, .40f, .74f, .62f);
                ruleFloorTitle = UiThemeKit.Text(ruleFloor, "Rule floor title", MemoryFarmTheme.Black);
                UiThemeKit.PlaceText(ruleFloorTitle, ruleFloor, .28f, .42f, .72f, .60f, 130 * fu);
                MemoryFarmTheme.StyleText(ruleFloorTitle, true, MemoryFarmTheme.Straw, .24f, MemoryFarmTheme.WoodDark, 8);
                wallSkin.DressPlate(poster.rect, h);
                wallSkin.DressPlate(ruleRibbon.rect, h);
                wallSkin.DressFloorSign(plank.rect, fu);
            }
            bool final = currentSet == finalSet;
            // A drawn ribbon is already red, so only the final set tints it.
            if (ruleRibbon.fill != null && !ruleRibbon.fill.enabled) ruleRibbon.frame.color = Color.white;   // the dark pill stays dark; the title says FINAL
            else UiThemeKit.Recolor(ruleRibbon, MemoryFarmTheme.WoodDark, final ? MemoryFarmTheme.StrawDeep : MemoryFarmTheme.BarnRed);
            WriteRuleTexts();
            ruleWall.gameObject.SetActive(true); ruleWall.SetAsLastSibling();
            // 2026-12-01 "เอาตรงพื้นออกไปด้วย": the floor shows no rule sign; the card is on the wall only.
            ruleFloor.gameObject.SetActive(false);
            AnimateRuleUi();
        }

        void WriteRuleTexts()
        {
            ruleTitle.text = RuleTitle(currentSet).Current;
            ruleFloorTitle.text = RuleTitle(currentSet).Current;
            ruleKicker.text = MemoryFarmText.SetOf(currentSet, (int)setCount);
            ruleLine.text = RuleLine(currentSet);
        }

        void AnimateRuleUi()
        {
            if (ruleRibbon == null) return;
            float s = UiThemeKit.Punch(ruleAge, .28f, .5f);
            ruleRibbon.rect.localScale = Vector3.one * s;
            if (ruleRibbon.glow != null) ruleRibbon.glow.color = UiThemeKit.Alpha(MemoryFarmTheme.Straw, .25f + .35f * (.5f + .5f * Mathf.Sin(ruleAge * 6f)));
            if (ruleFloorTitle != null) ruleFloorTitle.transform.localScale = Vector3.one * s;
        }

        // ------------------------------------------------------------------ floor minigames
        enum MiniKind { ChickenChase, EggHunt }
        sealed class MiniThing { public Vector2 p, v; public bool gold; public float age, life, wander, away; public Transform model; }
        MiniKind miniKind;
        float miniTime;
        bool miniOver, miniWasPlaying;
        float miniSpawn;
        readonly List<MiniThing> miniThings = new();
        readonly int[] miniScore = new int[MaxPlayers];
        readonly float[] miniPunch = NewPunchAges();

        static float[] NewPunchAges()
        {
            var ages = new float[MaxPlayers];
            for (int i = 0; i < ages.Length; i++) ages[i] = 9;
            return ages;
        }
        MemoryFarmFloorStage floorStage;

        // The replay log's minigame name, English whatever the players see.
        string MiniLogName => miniKind == MiniKind.ChickenChase ? "CHICKEN CHASE" : "EGG HUNT";
        string MiniTitle => miniKind == MiniKind.ChickenChase ? MemoryFarmText.ChickenChase : MemoryFarmText.EggHunt;
        string MiniRule => miniKind == MiniKind.ChickenChase ? MemoryFarmText.ChickenChaseRule : MemoryFarmText.EggHuntRule;
        bool MiniPlaying => state == GameState.Minigame && miniTime >= miniIntroSeconds && miniTime < miniIntroSeconds + miniPlaySeconds;
        Vector2 FloorMeters => new Vector2(Mathf.Max(.1f, arenaWidthMeters), Mathf.Max(.1f, arenaDepthMeters));

        Vector2 ToMeters(Vector2 local) { var r = FloorRect; return new Vector2(Mathf.InverseLerp(r.xMin, r.xMax, local.x) * FloorMeters.x, Mathf.InverseLerp(r.yMin, r.yMax, local.y) * FloorMeters.y); }
        Vector2 ToLocal(Vector2 m) { var r = FloorRect; return new Vector2(Mathf.Lerp(r.xMin, r.xMax, m.x / FloorMeters.x), Mathf.Lerp(r.yMin, r.yMax, m.y / FloorMeters.y)); }

        bool InMinigame(PlayerState p) => !sitsOutMinigame[p.Index] && p.Cursor != null && p.Cursor.gameObject.activeSelf && (p.Index >= participant.Length || participant[p.Index]);

        // After set `finishedSet` (1-based) ends: true = a minigame took the set break's place.
        bool StartMinigameAfterSet(int finishedSet)
        {
            int slot = minigameAfterSets == null ? -1 : System.Array.IndexOf(minigameAfterSets, finishedSet);
            if (slot < 0 || miniPlaySeconds <= 0) return false;
            StartMinigame(slot % 2 == 0 ? MiniKind.ChickenChase : MiniKind.EggHunt);
            return true;
        }

        void StartMinigame(MiniKind kind)
        {
            sceneJuice?.Clear();
            if (farmVfx != null) farmVfx.Clear();
            state = GameState.Minigame;
            miniKind = kind; miniTime = 0; miniOver = false; miniWasPlaying = false; miniSpawn = 0; miniCountHeard = -1; miniTickHeard = -1;
            System.Array.Clear(miniScore, 0, miniScore.Length);
            System.Array.Clear(sitsOutMinigame, 0, sitsOutMinigame.Length);
            for (int i = 0; i < miniPunch.Length; i++) miniPunch[i] = 9;
            ClearParadeViews();
            HideQuestion();
            SetStagePauseVisible(false);
            SetSetAndSectionVisible(false);
            ClearMiniThings();
            if (playArea != null)
            {
                if (floorStage == null && !TryGetComponent(out floorStage)) floorStage = gameObject.AddComponent<MemoryFarmFloorStage>();
                floorStage.Open(playArea, FloorMeters);
            }
            ShowMiniUi(true);
            if (sfx != null) sfx.Play(MemoryFarmSound.Rule);
            VoiceOnMinigame(kind == MiniKind.ChickenChase);
            ReplayLog.Event("minigame_start", 0, 0, null, ReplayLog.Data().Add("minigame", MiniLogName).Add("afterSet", currentSet - 1).Add("scores", ReplayScores()));
        }

        void EndMinigame()
        {
            HideMiniCount();
            ClearMiniThings();
            timeOutBanner?.Hide();
            if (floorStage != null) floorStage.Close();
            ShowMiniUi(false);
        }

        void ClearMiniThings()
        {
            foreach (var t in miniThings) if (t.model != null) Destroy(t.model.gameObject);
            miniThings.Clear();
        }

        // A chicken's place is the middle of its body, so catching, fleeing and the +points all happen where the player sees it.
        // The picture's feet stand ChickenBodyLift below that place, and the fence keeps the whole picture on the floor.
        const float ChickenHeight = .8f, ChickenBodyLift = ChickenHeight * .45f;
        const float ChickenSideRoom = .45f, ChickenBottomRoom = ChickenBodyLift + .1f, ChickenTopRoom = ChickenHeight - ChickenBodyLift + .12f;
        Vector2 ChickenAreaMin => new Vector2(ChickenSideRoom, ChickenBottomRoom);
        Vector2 ChickenAreaMax => FloorMeters - new Vector2(ChickenSideRoom, ChickenTopRoom);

        // A chicken picture is about as wide as it is tall, so two chickens this far apart do not cover each other.
        const float ChickenSpacing = ChickenHeight * 1.05f;
        const int ChickenCount = 7, ChickenSpotTries = 20, ChickenApartPasses = 3;

        // A place along the fence with no chicken on it. A crowded fence gets the last place tried, and KeepChickensApart then spreads them.
        Vector2 FreeChickenSpot()
        {
            Vector2 spot = EdgeChickenSpot();
            for (int tries = 1; tries < ChickenSpotTries && ChickenStandsNear(spot); tries++) spot = EdgeChickenSpot();
            return spot;
        }

        Vector2 EdgeChickenSpot()
        {
            Vector2 min = ChickenAreaMin, max = ChickenAreaMax;
            int edge = Random.Range(0, 4);
            if (edge == 0) return new Vector2(min.x, Random.Range(min.y, max.y));
            if (edge == 1) return new Vector2(max.x, Random.Range(min.y, max.y));
            return new Vector2(Random.Range(min.x, max.x), edge == 2 ? min.y : max.y);
        }

        bool ChickenStandsNear(Vector2 spot)
        {
            foreach (var chicken in miniThings)
                if (chicken.away <= 0 && (chicken.p - spot).sqrMagnitude < ChickenSpacing * ChickenSpacing) return true;
            return false;
        }

        // Moves any two chickens that came too close apart, half each. A few passes settle a group, such as one crowded in a corner.
        void KeepChickensApart()
        {
            if (miniKind != MiniKind.ChickenChase) return;
            for (int pass = 0; pass < ChickenApartPasses; pass++)
            {
                for (int i = 0; i < miniThings.Count; i++)
                {
                    for (int j = i + 1; j < miniThings.Count; j++) PushChickensApart(miniThings[i], miniThings[j]);
                }
            }
        }

        void PushChickensApart(MiniThing a, MiniThing b)
        {
            if (a.away > 0 || b.away > 0) return;
            Vector2 between = b.p - a.p;
            float distance = between.magnitude;
            if (distance >= ChickenSpacing) return;

            // Two on the very same spot have no direction between them, so they part sideways.
            Vector2 direction = distance > .001f ? between / distance : Vector2.right;
            Vector2 push = direction * ((ChickenSpacing - distance) * .5f);
            a.p = ClampToChickenArea(a.p - push);
            b.p = ClampToChickenArea(b.p + push);
        }

        Vector2 ClampToChickenArea(Vector2 place)
        {
            Vector2 min = ChickenAreaMin, max = ChickenAreaMax;
            return new Vector2(Mathf.Clamp(place.x, min.x, max.x), Mathf.Clamp(place.y, min.y, max.y));
        }

        void ReleaseChickens()
        {
            for (int i = 0; i < ChickenCount; i++) miniThings.Add(NewChicken());
        }

        MiniThing NewChicken()
        {
            var c = new MiniThing
            {
                p = FreeChickenSpot(),
                gold = Random.value < .12f,
            };
            c.model = floorStage != null ? floorStage.Spawn("Chicken", ChickenHeight, c.gold ? new Color(1f, .80f, .22f) : (Color?)null) : null;
            return c;
        }

        void UpdateMinigame(float dt)
        {
            // 2026-12-08: the intro's 3-2-1 does not start while Thomas is still introducing the minigame
            float countAt = miniIntroSeconds - countdownSeconds;
            if (!(VoiceBusy && miniTime < countAt && miniTime + dt >= countAt)) miniTime += dt;
            for (int i = 0; i < miniPunch.Length; i++) miniPunch[i] += dt;
            bool playing = MiniPlaying;
            UpdateMiniCount(playing);
            if (playing && !miniWasPlaying)
            {
                if (cutsceneArea != null) sceneJuice?.Reward(cutsceneArea.rect.center, MemoryFarmText.Go, MemoryFarmTheme.Straw, true);
                // 2026-12-03: no GO sound after the minigame's 3-2-1.
                // 2026-12-01: no particle burst on the floor at GO.
                // 2026-12-03: the floor stays empty through the 3-2-1, and the chickens come out at GO.
                if (miniKind == MiniKind.ChickenChase)
                {
                    ReleaseChickens();
                    if (sfx != null) sfx.Play(MemoryFarmSound.ChickensOut);
                }
            }
            miniWasPlaying = playing;
            if (playing) { StepMiniThings(dt); KeepChickensApart(); TickMiniEnd(); }
            else if (!miniOver && miniTime >= miniIntroSeconds + miniPlaySeconds) FinishMinigamePlay();
            PlaceMiniModels();
            UpdateMiniUi();
            if (!miniOver) return;
            timeOutBanner?.Step(dt);
            if (timeOutBanner != null && !timeOutBanner.Finished) return;
            EndMinigame();
            StartWatch();
        }

        // 2026-12-01 "ตอนเปลี่ยนมามินิเกม มันค้างไปก่อนเริ่ม": the last countdownSeconds of the intro count 3-2-1 with the game's
        // dropping number and beeps, so the wait before GO never looks frozen. 2026-12-03: the number drops on the floor
        // display, where the players are looking, and the wall keeps only the rule card.
        void UpdateMiniCount(bool playing)
        {
            float left = miniIntroSeconds - miniTime;
            if (playing || left <= 0f || left > countdownSeconds)
            {
                HideMiniCount();
                return;
            }
            if (miniFloorCount == null) miniFloorCount = MakeFloorCount();
            if (miniFloorCount != null) miniFloorCount.Show(left);
            int second = Mathf.CeilToInt(left);
            if (second >= 1 && second != miniCountHeard && sfx != null) sfx.Play(MemoryFarmSound.Count, CountdownLandSeconds - CountSoundLead);
            miniCountHeard = second;
        }

        // The last seconds tick like a question's, each two semitones above the one before.
        void TickMiniEnd()
        {
            int second = Mathf.CeilToInt(miniIntroSeconds + miniPlaySeconds - miniTime);
            VoiceOnMinigameSecondsLeft(second);
            if (second > MiniTickSeconds || second == miniTickHeard) return;
            miniTickHeard = second;
            if (second >= 1 && sfx != null) sfx.Play(MemoryFarmSound.Tick, 0f, Mathf.Pow(2f, (MiniTickSeconds - second) * 2f / 12f));
        }

        void HideMiniCount()
        {
            miniCountHeard = -1;
            if (miniFloorCount != null) miniFloorCount.Hide();
        }

        // A copy of the wall's countdown number in the middle of the floor, as big on the floor as the first is on the wall.
        CountdownNumber MakeFloorCount()
        {
            if (countdownNumber == null || playArea == null || cutsceneArea == null) return null;
            var copy = Instantiate(countdownNumber, playArea, false);
            copy.name = "Minigame floor countdown";
            copy.gameObject.layer = playArea.gameObject.layer;
            UiThemeKit.Stretch((RectTransform)copy.transform, 0);
            copy.GetComponent<TMP_Text>().fontSize *= playArea.rect.height / Mathf.Max(1f, cutsceneArea.rect.height);
            copy.Hide();
            return copy;
        }

        void FinishMinigamePlay()
        {
            miniOver = true;
            ClearMiniThings();
            int best = -1, top = 0;
            foreach (var p in players) if (miniScore[p.Index] > top) { top = miniScore[p.Index]; best = p.Index; }
            // บาส 2026-11-02 bug hunt: 10/10/4 logged P1 alone as winner with margin 6. A tie now lists every top player
            // with margin 0 (+ tie flag), and the celebration uses the neutral straw instead of P1's colour (wall says TIME'S UP).
            var winners = new System.Collections.Generic.List<int>();
            if (top > 0) foreach (var p in players) if (miniScore[p.Index] == top) winners.Add(p.Index);
            bool tie = winners.Count > 1;
            sceneJuice?.Celebrate(best >= 0 && !tie ? PlayerColor(best) : MemoryFarmTheme.Straw);
            if (sfx != null) sfx.Play(MemoryFarmSound.TimeUp);
            VoiceOnTimeUp();
            if (music != null) music.Duck(1.5f);
            UpdateScorePanels(false);
            timeOutBanner?.Open(miniTimeOutSeconds);
            var mini = new int[players.Count]; for (int i = 0; i < players.Count; i++) mini[i] = miniScore[players[i].Index];
            int second = 0; foreach (int v in mini) if (v != top && v > second) second = v;
            ReplayLog.Event("minigame_end", 5, 4, winners.Count > 0 ? winners.ToArray() : null, ReplayLog.Data().Add("minigame", MiniLogName).Add("miniScores", mini)
                .Add("margin", tie ? 0 : top - second).Add("tie", tie).Add("scores", ReplayScores()));
        }

        void StepMiniThings(float dt)
        {
            var m = FloorMeters;
            if (miniKind == MiniKind.EggHunt)
            {
                miniSpawn -= dt;
                if (miniSpawn <= 0 && miniThings.Count < 6)
                {
                    miniSpawn = .7f;
                    for (int tries = 0; tries < 20; tries++)
                    {
                        var p = new Vector2(Random.Range(.6f, m.x - .6f), Random.Range(.6f, m.y - .6f));
                        bool clear = true;
                        foreach (var pl in players) if (InMinigame(pl) && (ToMeters(pl.Cursor.anchoredPosition) - p).magnitude < 1f) clear = false;
                        foreach (var o in miniThings) if ((o.p - p).magnitude < .9f) clear = false;
                        if (!clear) continue;
                        bool gold = Random.value < .1f;
                        miniThings.Add(new MiniThing { p = p, life = 3.5f, gold = gold, model = floorStage != null ? floorStage.Spawn("Egg", .55f, gold ? new Color(1f, .80f, .22f) : (Color?)null) : null });
                        break;
                    }
                }
            }
            for (int k = miniThings.Count - 1; k >= 0; k--)
            {
                var t = miniThings[k];
                t.age += dt;
                if (t.away > 0) { t.away -= dt; if (t.away <= 0) { var fresh = NewChicken(); t.p = fresh.p; t.gold = fresh.gold; t.v = Vector2.zero; if (t.model != null) Destroy(t.model.gameObject); t.model = fresh.model; } continue; }
                if (miniKind == MiniKind.ChickenChase)
                {
                    // Flee whoever is closest; otherwise peck around. Walls bounce, so a chicken can be cornered.
                    PlayerState near = null; float nd = 99;
                    foreach (var pl in players) { if (!InMinigame(pl)) continue; float d = (ToMeters(pl.Cursor.anchoredPosition) - t.p).magnitude; if (d < nd) { nd = d; near = pl; } }
                    if (near != null && nd < 1.3f) { var from = t.p - ToMeters(near.Cursor.anchoredPosition); t.v = from.normalized * (t.gold ? 1.1f : .9f); }   // a bit slower than a walking player (~1.2 m/s): chase it into a corner or cut it off
                    else { t.wander -= dt; if (t.wander <= 0) { float a = Random.Range(0, Mathf.PI * 2); t.v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .4f; t.wander = Random.Range(.8f, 2f); } }
                    t.p += t.v * dt;
                    Vector2 min = ChickenAreaMin, max = ChickenAreaMax;
                    if (t.p.x < min.x || t.p.x > max.x) { t.v.x = -t.v.x; t.p.x = Mathf.Clamp(t.p.x, min.x, max.x); }
                    if (t.p.y < min.y || t.p.y > max.y) { t.v.y = -t.v.y; t.p.y = Mathf.Clamp(t.p.y, min.y, max.y); }
                }
                else if (t.age >= t.life)
                {
                    sceneJuice?.Burst(ToLocal(t.p), MemoryFarmTheme.Cream, 90, SpaceJuice.Respawn);
                    if (sfx != null) sfx.Play(MemoryFarmSound.EggGone);
                    if (t.model != null) Destroy(t.model.gameObject);
                    miniThings.RemoveAt(k);
                    continue;
                }
                float reach = miniKind == MiniKind.ChickenChase ? .45f : .5f;
                foreach (var pl in players)
                {
                    if (!InMinigame(pl) || (ToMeters(pl.Cursor.anchoredPosition) - t.p).magnitude > reach) continue;
                    CatchMiniThing(pl, t);
                    if (miniKind == MiniKind.ChickenChase) { t.away = .6f; if (t.model != null) t.model.gameObject.SetActive(false); }
                    else { if (t.model != null) Destroy(t.model.gameObject); miniThings.RemoveAt(k); }
                    break;
                }
            }
        }

        void CatchMiniThing(PlayerState p, MiniThing t)
        {
            int pts = t.gold ? miniGoldPoints : miniCatchPoints;
            if (t.gold) VoiceOnGold();
            p.Score += pts; miniScore[p.Index] += pts; miniPunch[p.Index] = 0;
            var at = ToLocal(t.p);
            sceneJuice?.Burst(at, t.gold ? MemoryFarmTheme.Straw : PlayerColor(p.Index), t.gold ? 220 : 140, SpaceJuice.Pickup);
            sceneJuice?.Reward(at, "+" + pts, t.gold ? new Color(1f, .87f, .35f) : MemoryFarmTheme.Cream);
            if (sfx != null) sfx.Play(t.gold ? MemoryFarmSound.CatchGold : miniKind == MiniKind.ChickenChase ? MemoryFarmSound.Catch : MemoryFarmSound.EggCatch);
            farmVfx?.Answer(p.Cursor, true, p.Index, players.Count, t.gold ? 3 : 1);
            UpdateScorePanels(false);
            ReplayLog.Event("minigame_catch", 2, 2, p.Index, ReplayLog.Data().Add("minigame", MiniLogName).Add("gold", t.gold).Add("points", pts)
                .Add("miniScore", miniScore[p.Index]).Add("timeLeft", Mathf.Max(0, miniIntroSeconds + miniPlaySeconds - miniTime)));
            LogReplayLeadChange(MiniTitle);   // บาส 2026-11-02 bug hunt: minigame points can change the leader too
        }

        void PlaceMiniModels()
        {
            if (floorStage == null) return;
            foreach (var t in miniThings)
            {
                if (t.model == null || t.away > 0) continue;
                if (!t.model.gameObject.activeSelf) t.model.gameObject.SetActive(true);
                if (miniKind == MiniKind.ChickenChase)
                {
                    float speed = t.v.magnitude, hop = speed > .6f ? Mathf.Abs(Mathf.Sin(t.age * 16f)) * .08f : 0;
                    float waddle = speed > .6f ? Mathf.Sin(t.age * 16f) * 6f : 0;
                    // The picture faces right; straight up or down keeps the way it last faced.
                    if (Mathf.Abs(t.v.x) > .05f) MemoryFarmFloorStage.FaceLeft(t.model, t.v.x < 0);
                    floorStage.Place(t.model, t.p - new Vector2(0, ChickenBodyLift), hop, waddle);
                }
                else
                {
                    float k = t.age / Mathf.Max(.1f, t.life), shake = k > .7f ? Mathf.Sin(t.age * 40f) * 12f * (k - .7f) / .3f : 0;
                    floorStage.Place(t.model, t.p, 0, shake);
                }
            }
        }

        // ------------------------------------------------------------------ minigame UI (wall poster + floor sign)
        RectTransform miniWall, miniFloor;
        UiThemeKit.Plate miniRibbon;
        Image miniRail;
        // Everything on the wall but the TIME'S UP sign, which takes its place.
        RectTransform miniCard;
        CanvasGroup miniCardGroup;
        WallNotice timeOutBanner;
        // The whole second last heard on the minigame's 3-2-1, so each count sounds once.
        int miniCountHeard = -1;
        // The same for the ticks of its last MiniTickSeconds.
        const int MiniTickSeconds = 5;
        int miniTickHeard = -1;
        // The floor's own 3-2-1 number, made at the first minigame.
        CountdownNumber miniFloorCount;
        TMP_Text miniTitleText, miniKicker, miniRuleText, miniFloorText;
        Image miniRailFill;
        readonly List<(RectTransform root, UiThemeKit.Plate bar, TMP_Text score, TMP_Text tag)> miniBars = new();

        void ShowMiniUi(bool show)
        {
            if (!show) { if (miniWall != null) miniWall.gameObject.SetActive(false); if (miniFloor != null) miniFloor.gameObject.SetActive(false); return; }
            var wallParent = OptionCWallParent;
            if (wallParent == null || playArea == null) return;
            if (miniWall == null) BuildMiniUi(wallParent);
            WriteMiniTexts();
            miniWall.gameObject.SetActive(true); miniWall.SetAsLastSibling();
            miniFloor.gameObject.SetActive(true);
            // over the picture stage, under the cursors
            if (characterPanel != null && characterPanel.parent == playArea) miniFloor.SetSiblingIndex(characterPanel.GetSiblingIndex());
            else miniFloor.SetAsLastSibling();
            UpdateMiniUi();
        }

        void WriteMiniTexts()
        {
            miniKicker.text = MemoryFarmText.MinigameKicker;
            miniTitleText.text = MiniTitle;
            miniRuleText.text = MiniRule;
            timeOutBanner.Write(MemoryFarmText.TimeOut);
        }

        void BuildMiniUi(RectTransform wallParent)
        {
            float h = Mathf.Max(1, cutsceneArea.rect.height), u = h / 2160f;
            miniWall = UiThemeKit.Child(wallParent, "Panel == Minigame");
            UiThemeKit.Stretch(miniWall, 0);
            miniCard = UiThemeKit.Child(miniWall, "Minigame card");
            UiThemeKit.Stretch(miniCard, 0);
            // The card's own middle, so it shrinks in place.
            miniCard.pivot = new Vector2(.504f, .45f);
            miniCardGroup = miniCard.gameObject.AddComponent<CanvasGroup>();
            timeOutBanner = WallNotice.TimeUp(miniWall, h);
            var poster = MemoryFarmTheme.Sign(miniCard, "Minigame poster", MemoryFarmTheme.Cream, u, true, false, 60, 20);
            // 2026-12-01 "Minigame UI ต้องมีแค่นี้": only the title pill and the rule card, placed as in the mock-up GamePlay5.
            UiThemeKit.Place(poster.rect, .364f, .138f, .644f, .661f);
            miniRibbon = MemoryFarmTheme.Sign(miniCard, "Minigame ribbon", MemoryFarmTheme.BarnRed, u, true, true, 46, 16);
            UiThemeKit.Place(miniRibbon.rect, .37f, .667f, .621f, .82f);
            if (miniRibbon.glow != null) miniRibbon.glow.enabled = false;
            // 2026-12-01 Memory Farm UI mock-up (GamePlay5): white title on the dark pill, the chicken on its left end, and
            // the small "FARM MINIGAME" sitting on the pill's top edge.
            miniTitleText = UiThemeKit.Text(miniRibbon.rect, "Minigame title", MemoryFarmTheme.Black);
            Style(miniTitleText, miniRibbon.rect, .247f, .1f, .845f, .85f, h * .075f);
            MemoryFarmTheme.StyleText(miniTitleText, true, Color.white, 0, default, 2);
            GameUiArt.Picture(miniRibbon.rect, "Minigame chicken", "Chicken", -.012f, 0f, .19f, 1.36f, true);
            miniKicker = UiThemeKit.Text(miniRibbon.rect, "Minigame kicker", MemoryFarmTheme.Black);
            Style(miniKicker, miniRibbon.rect, .526f, .82f, .924f, 1.2f, h * .036f);
            // White with a thin black outline, as in the mock-up.
            MemoryFarmTheme.StyleText(miniKicker, true, Color.white, .25f, Color.black, 1);
            miniRuleText = UiThemeKit.Text(miniCard, "Minigame rule", MemoryFarmTheme.Bold);
            Style(miniRuleText, miniCard, .385f, .28f, .625f, .6f, h * .042f);
            MemoryFarmTheme.StyleText(miniRuleText, false, MemoryFarmTheme.Ink, 0, default, 1);
            miniRuleText.textWrappingMode = TextWrappingModes.Normal;
            // The time bar along the card's bottom, in the question's timer art.
            float railH = .03f * h;
            var railRect = UiThemeKit.Child(miniCard, "Minigame rail");
            UiThemeKit.Place(railRect, .404f, .207f, .604f, .237f);
            miniRail = railRect.gameObject.AddComponent<Image>();
            miniRail.raycastTarget = false;
            UiThemeKit.Skin(miniRail, UiThemeKit.Shape.Rounded, MemoryFarmTheme.WoodDark, railH * .5f);
            var fillRect = UiThemeKit.Child(railRect, "Fill bar");
            miniRailFill = fillRect.gameObject.AddComponent<Image>();
            miniRailFill.raycastTarget = false;
            UiThemeKit.Skin(miniRailFill, UiThemeKit.Shape.Rounded, MemoryFarmTheme.Grass, railH * .5f);
            wallSkin.DressTimer(miniRail, miniRailFill, h);
            // one column per player: a player-colour bar on a wooden base, ear-tag label underneath
            for (int i = 0; i < MaxPlayers; i++)
            {
                var col = UiThemeKit.Child(miniWall, "Minigame player " + (i + 1));
                var bar = UiThemeKit.MakePlate(col, "Bar", MemoryFarmTheme.WoodDark, PlayerColor(i), 24 * u, 8 * u, true, MemoryFarmTheme.Straw);
                var score = UiThemeKit.Text(col, "Score", MemoryFarmTheme.Black);
                MemoryFarmTheme.StyleText(score, true, MemoryFarmTheme.Ink, 0, default, 2);
                score.alignment = TextAlignmentOptions.Center; UiThemeKit.Size(score, h * .055f, .5f);
                var tagPlate = UiThemeKit.MakePlate(col, "Tag", MemoryFarmTheme.WoodDark, PlayerColor(i), 20 * u, 6 * u);
                UiThemeKit.Place(tagPlate.rect, .1f, 0, .9f, .16f);
                var tag = UiThemeKit.Text(tagPlate.rect, "Tag text", MemoryFarmTheme.Black);
                UiThemeKit.Stretch(tag.rectTransform, 6 * u); tag.alignment = TextAlignmentOptions.Center; UiThemeKit.Size(tag, h * .038f, .5f);
                MemoryFarmTheme.StyleText(tag, true, MemoryFarmTheme.InkOn(PlayerColor(i)), 0, default, 2);
                tag.text = "P" + (i + 1);
                miniBars.Add((col, bar, score, tag));
            }
            miniFloor = UiThemeKit.Child(playArea, "Panel == Minigame Floor");
            UiThemeKit.Stretch(miniFloor, 0);
            float fu = Mathf.Max(1, playArea.rect.height) / (float)FloorDisplaySettings.Height;
            var plank = MemoryFarmTheme.Sign(miniFloor, "Minigame floor sign", MemoryFarmTheme.Wood, fu, true, false, 40, 14);
            UiThemeKit.Place(plank.rect, .28f, .40f, .72f, .60f);
            miniFloorText = UiThemeKit.Text(miniFloor, "Minigame floor text", MemoryFarmTheme.Black);
            UiThemeKit.PlaceText(miniFloorText, miniFloor, .30f, .42f, .70f, .58f, 130 * fu);
            MemoryFarmTheme.StyleText(miniFloorText, true, MemoryFarmTheme.Straw, .24f, MemoryFarmTheme.WoodDark, 8);
            wallSkin.DressPlate(poster.rect, h);
            wallSkin.DressPlate(miniRibbon.rect, h);
            wallSkin.DressFloorSign(plank.rect, fu);
        }

        void UpdateMiniUi()
        {
            if (miniWall == null || !miniWall.gameObject.activeSelf) return;
            bool intro = miniTime < miniIntroSeconds;
            // 2026-12-01: the wall shows only the title pill and the card for the whole minigame - no score bars - and the
            // floor shows no sign. 2026-12-03: the card also has the time bar, and gives way to the TIME'S UP sign at the end.
            ShowMiniTime();
            foreach (var b in miniBars) b.root.gameObject.SetActive(false);
            if (miniFloor != null) miniFloor.gameObject.SetActive(false);
            miniRibbon.rect.localScale = Vector3.one * (intro ? UiThemeKit.Punch(miniTime, .28f, .5f) : 1f);
            float gone = Mathf.SmoothStep(0f, 1f, (miniTime - miniIntroSeconds - miniPlaySeconds) / MiniCardLeaveSeconds);
            miniCardGroup.alpha = 1f - gone;
            miniCard.localScale = Vector3.one * Mathf.Lerp(1f, .85f, gone);
        }

        const float MiniCardLeaveSeconds = .25f;

        // Full while the rule is read, then runs down to zero while playing.
        void ShowMiniTime()
        {
            float left = Mathf.Clamp(miniIntroSeconds + miniPlaySeconds - miniTime, 0f, miniPlaySeconds);
            float ratio = left / Mathf.Max(.1f, miniPlaySeconds);
            UiThemeKit.Place(miniRailFill.rectTransform, 0f, 0f, ratio, 1f);
            miniRailFill.color = TimerColor(ratio);
        }
    }
}
