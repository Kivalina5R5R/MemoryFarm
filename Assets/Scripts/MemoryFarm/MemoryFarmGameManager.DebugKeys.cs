#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Fortal.Arena;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepspace
{
    // Keys for checking the game quickly, in the Editor and development builds only.
    //   M: skip the current question and go on to whatever follows it.
    //   N: skip the rest of the current set and go on to whatever follows it.
    // Between sets (set break, minigame) both keys end that part and start the next set. Skipped questions score nothing.
    // Keys that stand in for the launcher's buttons. They work at any time, the menu included:
    //   T: the launcher's TH/EN (switches between Thai and English).
    //   H: the launcher's TUTORIAL (opens or closes "how to play"). Like the launcher, it opens only at the menu.
    public sealed partial class MemoryFarmGameManager
    {
        void UpdateDebugKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.mKey.wasPressedThisFrame) DebugSkip(false);
            else if (keyboard.nKey.wasPressedThisFrame) DebugSkip(true);
        }

        // Goes through the same hooks the launcher's messages use, so these keys test the real path.
        void UpdateLauncherKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.tKey.wasPressedThisFrame) SimulateLauncherLanguage();
            if (keyboard.hKey.wasPressedThisFrame) SimulateLauncherTutorial();
        }

        static void SimulateLauncherLanguage()
        {
            if (FortalArenaRemote.SetLanguage == null) return;
            FortalArenaRemote.SetLanguage(TutorialLanguage.Thai ? TutorialLanguage.EnglishCode : TutorialLanguage.ThaiCode);
            Debug.Log($"[Debug keys] T: language is now {TutorialLanguage.Code}");
        }

        static void SimulateLauncherTutorial()
        {
            if (FortalArenaRemote.IsTutorialOpen == null) return;
            if (FortalArenaRemote.IsTutorialOpen())
            {
                FortalArenaRemote.CloseTutorial?.Invoke();
                Debug.Log("[Debug keys] H: how to play closed");
                return;
            }
            if (FortalArenaRemote.CanOpenTutorial == null || !FortalArenaRemote.CanOpenTutorial())
            {
                Debug.Log("[Debug keys] H: how to play opens only at the menu");
                return;
            }
            FortalArenaRemote.OpenTutorial?.Invoke();
            Debug.Log("[Debug keys] H: how to play opened");
        }

        void DebugSkip(bool wholeSet)
        {
            switch (state)
            {
                case GameState.Countdown:
                    if (countdownNumber != null) countdownNumber.Hide();
                    if (wholeSet) DebugSkipSet();
                    else StartWatch();
                    break;
                case GameState.Rule:
                    ShowRuleUi(false);
                    if (wholeSet) DebugSkipSet();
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
                    if (wholeSet) DebugSkipSet();
                    else AdvancePastQuestion();
                    break;
                default:
                    return;
            }
            Debug.Log($"[Debug keys] {(wholeSet ? "N" : "M")}: now set {currentSet}, question {currentSection}, {state}");
        }

        void DebugSkipSet()
        {
            currentSection = sectionsPerSet;
            AdvancePastQuestion();
        }
    }
}
#endif
