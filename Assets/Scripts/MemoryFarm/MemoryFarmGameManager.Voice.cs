using UnityEngine;

namespace Deepspace
{
    // 2026-12-08 (Voice_Guide_MemoryFarm_Thomas.md): when Thomas speaks. The player itself is MemoryFarmVoice.cs; the
    // lines are files named by their key (mf_s00 ... mf_r03). Thomas does not read the questions.
    // Hooks: Start, ShowMenu, ResetGame, Update (menu loop, the holds, the result), StartPlayerPads / BeginAfterReady,
    // WalkIntoBarn, StartQuestion, GradeAnswers / AwardCorrect, UpdateSetSceneChange, StartRuleCard, OpenMissingNotice /
    // MissingNoticeHolds, StartMinigame / UpdateMinigame / TickMiniEnd / CatchMiniThing / FinishMinigamePlay,
    // UpdateDropouts, ShowResult.
    // The game waits for him where the players must listen or must not be disturbed: the 3-2-1 before a walk does not
    // start, and the farmers do not walk, while he is still speaking (VoiceBusy).
    public sealed partial class MemoryFarmGameManager
    {
        [Header("Thomas's voice (2026-12-08)")]
        [Tooltip("Off: no spoken lines at all.")]
        [SerializeField] bool voiceLines = true;
        [Tooltip("Level of the voice (x the launcher's effects level). 1 = the file as it is, 2 = twice as loud (+6 dB).")]
        [SerializeField, Range(0f, 4f)] float voiceLevel = 1f;
        [Tooltip("Menu: seconds between two welcomes while the game waits for START.")]
        [SerializeField, Min(5f)] float voiceMenuEverySeconds = 40f;
        [Tooltip("Menu: seconds after the menu comes up before the first welcome.")]
        [SerializeField, Min(0f)] float voiceMenuFirstSeconds = 2f;
        [Tooltip("Result: the goodbye is said this many seconds before the game returns to the menu.")]
        [SerializeField, Min(0f)] float voiceGoodbyeSeconds = 5f;

        MemoryFarmVoice voice;
        public MemoryFarmVoice Voice => voice;
        bool VoiceBusy => voice != null && voice.Busy;

        // said once per game
        bool voiceFirstQuestionSaid, voiceNoAnswerSaid, voiceFastSaid, voiceStreakSaid, voiceGoldSaid;
        // this grading / this minigame / this pause / this result
        bool voiceFastNow, voiceStreakNow, voiceTenSaid, voiceGaveUp, voiceGoodbyeSaid, voiceWinnerHeld;
        float voiceNextMenuAt;
        float voiceWinnerHeldFor;

        void InstallVoice()
        {
            if (!voiceLines) return;
            voice = gameObject.AddComponent<MemoryFarmVoice>();
            voice.Music = music;
            voice.Level = () => voiceLevel * Fortal.Arena.FortalArenaSettings.Sfx;
        }

        void Say(string key, MemoryFarmVoice.When when = MemoryFarmVoice.When.Queue, float delay = 0f)
        {
            if (voice != null) voice.Say(key, when, delay);
        }

        static string OneOf(params string[] keys) => keys[Random.Range(0, keys.Length)];

        // A line that follows a sound effect starts when that effect has ended.
        float After(MemoryFarmSound sound) => sfx != null ? sfx.Length(sound) : .5f;

        // ---------------------------------------------------------------- menu
        // ShowMenu: he stops, and welcomes the next group after a moment.
        void VoiceOnMenu()
        {
            if (voice != null) voice.StopAll();
            voiceNextMenuAt = Time.unscaledTime + voiceMenuFirstSeconds;
            VoiceShowWinner();
        }

        // Update, while the game waits for START: S-00, again every voiceMenuEverySeconds. Not over the how-to-play slides.
        void VoiceMenuTick()
        {
            if (voice == null || enteringGame || Time.unscaledTime < voiceNextMenuAt) return;
            if (TutorialSlides.Active != null) { voiceNextMenuAt = Time.unscaledTime + 5f; return; }
            voiceNextMenuAt = Time.unscaledTime + voiceMenuEverySeconds;
            Say("mf_s00", MemoryFarmVoice.When.Skip);
        }

        // ResetGame: a new game; the once-per-game lines may be said again.
        void VoiceOnNewGame()
        {
            if (voice != null) voice.StopAll();
            voiceFirstQuestionSaid = voiceNoAnswerSaid = voiceFastSaid = voiceStreakSaid = voiceGoldSaid = false;
            voiceFastNow = voiceStreakNow = voiceTenSaid = voiceGaveUp = voiceGoodbyeSaid = false;
            VoiceShowWinner();
        }

        // ---------------------------------------------------------------- into the game
        void VoiceOnPadsUp() => Say("mf_s01", MemoryFarmVoice.When.Cut, .3f);
        void VoiceOnPadsDone() => Say("mf_s02", MemoryFarmVoice.When.Cut);
        // The road into the barn: said before the first 3-2-1, which waits for him.
        void VoiceOnBarn() => Say("mf_s03");

        // A question comes up (after the question sound): the first of the game explains how to answer.
        void VoiceOnQuestion()
        {
            if (!voiceFirstQuestionSaid) { voiceFirstQuestionSaid = true; Say("mf_s04", MemoryFarmVoice.When.Cut, .4f); }
            else Say(OneOf("mf_q01a", "mf_q01b", "mf_q01c"), MemoryFarmVoice.When.Cut, .4f);
        }

        // ---------------------------------------------------------------- the reveal
        // answering = players who could score this question (not absent, not dropped out).
        void VoiceOnGrading(int answering, int correct, bool anyWrong)
        {
            if (voice == null) return;
            bool nobodyStood = correct == 0 && !anyWrong;
            if (nobodyStood && !voiceNoAnswerSaid)
            {
                voiceNoAnswerSaid = true;
                Say("mf_w04", MemoryFarmVoice.When.Cut, After(MemoryFarmSound.NoAnswer));
            }
            else if (correct == 0) Say(OneOf("mf_w03a", "mf_w03b"), MemoryFarmVoice.When.Cut, .7f);
            else if (correct >= answering) Say(OneOf("mf_w01a", "mf_w01b"), MemoryFarmVoice.When.Cut, .7f);
            else Say(OneOf("mf_w02a", "mf_w02b"), MemoryFarmVoice.When.Cut, .7f);

            // the two bonuses are explained the first time each happens; the next 3-2-1 waits for him
            if (voiceStreakNow && !voiceStreakSaid) { voiceStreakSaid = true; Say("mf_w06"); }
            else if (voiceFastNow && !voiceFastSaid) { voiceFastSaid = true; Say("mf_w05"); }
            voiceFastNow = voiceStreakNow = false;
        }

        // ---------------------------------------------------------------- sets
        // A set's new place has just appeared. Set 2 is the vegetable garden.
        void VoiceOnPlace(int set)
        {
            if (set == 2 && setScenery != null && setScenery.PlaceName(set) == "Garden") Say("mf_n01");
        }

        void VoiceOnRuleCard(int set)
        {
            if (set == finalSet) Say("mf_n02", MemoryFarmVoice.When.Queue, .4f);
        }

        void VoiceOnMissingNotice() => Say("mf_n03", MemoryFarmVoice.When.Cut, After(MemoryFarmSound.WhoIsMissing));

        // ---------------------------------------------------------------- minigames
        void VoiceOnMinigame(bool chickens)
        {
            voiceTenSaid = false;
            Say(chickens ? "mf_g01" : "mf_g02", MemoryFarmVoice.When.Queue, .4f);
        }

        void VoiceOnGold()
        {
            if (voiceGoldSaid) return;
            voiceGoldSaid = true;
            Say("mf_g03", MemoryFarmVoice.When.Skip);
        }

        void VoiceOnMinigameSecondsLeft(int seconds)
        {
            if (seconds != 10 || voiceTenSaid || miniPlaySeconds < 15f) return;
            voiceTenSaid = true;
            Say("mf_g04", MemoryFarmVoice.When.Cut);
        }

        void VoiceOnTimeUp() => Say("mf_g05", MemoryFarmVoice.When.Cut, .4f);

        // ---------------------------------------------------------------- signal lost
        void VoiceOnSignalLost() { voiceGaveUp = false; Say("mf_x01", MemoryFarmVoice.When.Cut, .6f); }
        void VoiceOnGaveUp() { voiceGaveUp = true; Say("mf_x03", MemoryFarmVoice.When.Cut); }
        void VoiceOnSignalBack() { if (!voiceGaveUp) Say("mf_x02", MemoryFarmVoice.When.Cut, .3f); }

        // ---------------------------------------------------------------- result
        // "And the winner is..." comes before the winner's line shows: the line is held back until he has said it.
        const float WinnerHoldMostSeconds = 10f;

        void VoiceOnResult()
        {
            voiceGoodbyeSaid = false;
            if (voice == null) return;
            Say("mf_r01", MemoryFarmVoice.When.Cut, .6f);
            Say("mf_r02");
            if (winnerText != null)
            {
                winnerText.gameObject.SetActive(false);
                voiceWinnerHeld = true;
                voiceWinnerHeldFor = 0f;
            }
        }

        void VoiceShowWinner()
        {
            if (!voiceWinnerHeld) return;
            voiceWinnerHeld = false;
            if (winnerText != null) winnerText.gameObject.SetActive(true);
        }

        // Update, on the result screen (stateTimer = seconds until the menu).
        void VoiceResultTick(float dt)
        {
            if (voice == null) return;
            if (voiceWinnerHeld)
            {
                voiceWinnerHeldFor += dt;
                if ((!voice.Has("mf_r01") && !voice.Has("mf_r02")) || voiceWinnerHeldFor >= WinnerHoldMostSeconds) VoiceShowWinner();
            }
            if (!voiceGoodbyeSaid && stateTimer <= voiceGoodbyeSeconds)
            {
                voiceGoodbyeSaid = true;
                VoiceShowWinner();
                Say("mf_r03", MemoryFarmVoice.When.Cut);
            }
        }
    }
}
