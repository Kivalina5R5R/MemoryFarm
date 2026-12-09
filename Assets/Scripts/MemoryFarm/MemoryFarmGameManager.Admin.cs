using UnityEngine;

namespace Deepspace
{
    // 2026-12-09 "ปรับหน้าจอให้เหมือน bounty hunter และ Foodisekai": what the staff admin menu (AdminMenu, on the 1920x1080
    // startup screen) may do to a round. It goes through the same paths as the game's keys: M / N skip, a group that
    // walked off goes back to the menu.
    public sealed partial class MemoryFarmGameManager
    {
        // M / N, and the admin menu's SKIP QUESTION / SKIP SET. False when there is nothing to skip now (the menu,
        // the player pads, the results).
        public bool AdminSkip(bool wholeSet)
        {
            if (!gameStarted || PadsActive) return false;
            return SkipAhead(wholeSet);
        }

        // Ends the round (or the player pads) and goes back to the menu, the same as when everyone walks off.
        // False when the menu is already up.
        public bool AdminBackToMenu()
        {
            if (!gameStarted && !PadsActive) return false;
            ShowMenu();
            return true;
        }

        // One line for the admin menu: where the round is now.
        public string AdminPhase
        {
            get
            {
                if (PadsActive) return "Players picking pads";
                if (!gameStarted) return IsWaitingForArenaStart ? "Menu  ·  waiting for START" : "Menu";
                if (state == GameState.Result) return "Results";
                return $"Set {currentSet}/{(int)setCount}  ·  question {currentSection}/{sectionsPerSet}  ·  {state}  ·  {players.Count} players";
            }
        }

        bool SkipAhead(bool wholeSet)
        {
            switch (state)
            {
                case GameState.Countdown:
                    if (countdownNumber != null) countdownNumber.Hide();
                    if (wholeSet) SkipRestOfSet();
                    else StartWatch();
                    break;
                case GameState.Rule:
                    ShowRuleUi(false);
                    if (wholeSet) SkipRestOfSet();
                    else StartWatch();
                    break;
                case GameState.Break:
                    StartWatch();
                    break;
                case GameState.Minigame:
                    EndMinigame();
                    StartWatch();
                    break;
                case GameState.Watch:
                case GameState.Question:
                case GameState.Reveal:
                    ClearParadeViews();
                    if (wholeSet) SkipRestOfSet();
                    else AdvancePastQuestion();
                    break;
                default:
                    return false;
            }
            Debug.Log($"[Skip] {(wholeSet ? "set" : "question")}: now set {currentSet}, question {currentSection}, {state}");
            return true;
        }

        void SkipRestOfSet()
        {
            currentSection = sectionsPerSet;
            AdvancePastQuestion();
        }
    }
}
