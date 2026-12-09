using Fortal.Arena;
using Fortal.Display;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-09 "ปรับหน้าจอให้เหมือน bounty hunter และ Foodisekai": the staff menu on the 1920x1080 startup screen
    // (Display 3 in the Editor), worked with the mouse, as in Bounty Hunter and FoodIsekaiZ. Every button does what one
    // of the game's keys already does (P, M, N, H, T), plus going back to the menu and quitting. The panel itself is
    // authored in the scene (Tools > Memory Farm > Create Admin Menu builds it); this only wires the buttons, routes the
    // canvas to the admin display and writes the live status. Console lines start with [AdminMenu].
    public sealed class AdminMenu : MonoBehaviour
    {
        private const float StatusSeconds = 0.25f;

        [SerializeField] private DisplayManager displayManager;
        [SerializeField] private MemoryFarmGameManager game;
        [SerializeField] private Canvas canvas;
        [SerializeField] private TMP_Text statusText;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button skipQuestionButton;
        [SerializeField] private Button skipSetButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button quitButton;

        // BACK TO MENU and QUIT ask for a second click within this time, so one stray click never ends a round.
        [SerializeField, Min(0.5f)] private float confirmSeconds = 3f;

        private float menuArmedUntil = float.NegativeInfinity;
        private float quitArmedUntil = float.NegativeInfinity;
        private string lastAction = "";
        private float nextStatusAt;

        private void Awake()
        {
            if (canvas == null)
            {
                Debug.LogError("[AdminMenu] Assign the admin canvas.", this);
                enabled = false;
                return;
            }

            Listen(startButton, OnStart);
            Listen(skipQuestionButton, OnSkipQuestion);
            Listen(skipSetButton, OnSkipSet);
            Listen(tutorialButton, OnTutorial);
            Listen(languageButton, OnLanguage);
            Listen(menuButton, OnBackToMenu);
            Listen(quitButton, OnQuit);
            RouteCanvas();
        }

        private static void Listen(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        // The admin display is decided only once the build has found its monitors, so it is followed here.
        private void LateUpdate()
        {
            RouteCanvas();
            if (Time.unscaledTime < nextStatusAt) return;
            nextStatusAt = Time.unscaledTime + StatusSeconds;
            WriteStatus();
        }

        private void RouteCanvas()
        {
            int display = displayManager != null ? displayManager.AdminDisplayIndex : DisplayOutput.RetiredKioskDisplayIndex;
            if (canvas.targetDisplay != display) canvas.targetDisplay = display;
        }

        // Same as the launcher's START (and P): only while the menu waits for it. No credit is taken.
        private void OnStart()
        {
            if (!FortalArenaButtons.Press("start", "START"))
            {
                Report("START works only while the menu waits for it");
                return;
            }

            FortalArenaRemote.ReportNow();
            Report("START pressed: the player pads are out");
        }

        // Same as M: the current question (or break, rule card, minigame) ends and whatever follows it starts.
        private void OnSkipQuestion()
        {
            if (game == null || !game.AdminSkip(false))
            {
                Report("SKIP QUESTION works only while a set is playing");
                return;
            }

            Report("Question skipped");
        }

        // Same as N: the rest of the set is skipped. Skipped questions score nothing.
        private void OnSkipSet()
        {
            if (game == null || !game.AdminSkip(true))
            {
                Report("SKIP SET works only while a set is playing");
                return;
            }

            Report("Set skipped");
        }

        // Same as H and the launcher's TUTORIAL: opens HOW TO PLAY at the menu, closes it when open.
        private void OnTutorial()
        {
            if (FortalArenaRemote.IsTutorialOpen == null)
            {
                Report("The scene has no HOW TO PLAY");
                return;
            }

            if (FortalArenaRemote.IsTutorialOpen())
            {
                FortalArenaRemote.CloseTutorial?.Invoke();
                Report("HOW TO PLAY closed");
            }
            else if (FortalArenaRemote.CanOpenTutorial != null && FortalArenaRemote.CanOpenTutorial())
            {
                FortalArenaRemote.OpenTutorial?.Invoke();
                Report("HOW TO PLAY opened");
            }
            else
            {
                Report("HOW TO PLAY opens only at the menu");
                return;
            }

            FortalArenaRemote.ReportNow();
        }

        // Same as T and the launcher's TH/EN.
        private void OnLanguage()
        {
            if (FortalArenaRemote.SetLanguage == null)
            {
                Report("The game is not listening for the language yet");
                return;
            }

            FortalArenaRemote.SetLanguage(TutorialLanguage.Thai ? TutorialLanguage.EnglishCode : TutorialLanguage.ThaiCode);
            FortalArenaRemote.ReportNow();
            Report($"Language: {TutorialLanguage.Code.ToUpperInvariant()}");
        }

        // Ends the round and goes back to the menu, the same as when everyone walks off. Needs a second click.
        private void OnBackToMenu()
        {
            if (game == null || game.AdminPhase.StartsWith("Menu"))
            {
                Report("The menu is already up");
                return;
            }
            if (!Confirmed(ref menuArmedUntil, "BACK TO MENU")) return;

            if (game.AdminBackToMenu()) Report("Back to the menu");
            else Report("The menu is already up");
        }

        // Closes the game. Needs a second click.
        private void OnQuit()
        {
            if (!Confirmed(ref quitArmedUntil, "QUIT GAME")) return;

            Report("Quit");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // True on the second click within confirmSeconds; the first click only arms the button.
        private bool Confirmed(ref float armedUntil, string label)
        {
            if (Time.unscaledTime <= armedUntil)
            {
                armedUntil = float.NegativeInfinity;
                return true;
            }

            armedUntil = Time.unscaledTime + confirmSeconds;
            Report($"Click {label} again to confirm");
            return false;
        }

        private void Report(string action)
        {
            lastAction = action;
            Debug.Log($"[AdminMenu] {action}", this);
            WriteStatus();
        }

        private void WriteStatus()
        {
            if (statusText == null) return;
            string phase = game != null ? game.AdminPhase : "No game manager";
            statusText.text = $"{phase}  ·  {TutorialLanguage.Code.ToUpperInvariant()}\n{lastAction}";
        }
    }
}
