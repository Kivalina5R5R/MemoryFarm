using Fortal.Arena;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepspace
{
    // 2026-11-27, like Boss Slayer's BossArenaRemoteHooks: hands the project's FortalArenaRemote kit Memory Farm's
    // "how to play" slides (TutorialSlides + TutorialShowcase) and the launcher's TH/EN (TutorialLanguage),
    // while a MemoryFarmGameManager is in the scene. The launcher's TUTORIAL opens the slides at the menu, BACK / NEXT
    // turn the pages, and the slides close themselves once the game starts. START, seats, names and scores go through
    // the game manager itself (MemoryFarmGameManager.Arena). It adds itself to the game manager as the scene loads, so
    // no scene set-up can be left out of a build; the name carries "ArenaRemote" so the kit's build check finds it.
    // Console lines start with [MemoryFarmArena].
    public sealed class MemoryFarmArenaRemote : MonoBehaviour
    {
        private MemoryFarmGameManager game;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToGame();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachToGame();

        private static void AttachToGame()
        {
            var manager = FindFirstObjectByType<MemoryFarmGameManager>();
            if (manager == null)
            {
                Debug.LogWarning("[MemoryFarmArena] No MemoryFarmGameManager in the scene: the launcher cannot open the tutorial");
                return;
            }
            if (manager.GetComponent<MemoryFarmArenaRemote>() != null) return;

            manager.gameObject.AddComponent<MemoryFarmArenaRemote>().game = manager;
            Debug.Log("[MemoryFarmArena] The launcher can open the tutorial at the menu and switch its TH/EN", manager);
        }

        private void OnEnable()
        {
            if (game == null) game = GetComponent<MemoryFarmGameManager>();
            FortalArenaRemote.IsTutorialOpen = () => TutorialSlides.Active != null;
            FortalArenaRemote.CanOpenTutorial = () => game != null && game.TutorialAllowed;
            FortalArenaRemote.OpenTutorial = OpenTutorial;
            FortalArenaRemote.CloseTutorial = CloseTutorial;
            FortalArenaRemote.GetTutorialPage = () => TutorialSlides.Active != null ? TutorialSlides.Active.Page + 1 : 0;
            FortalArenaRemote.GetTutorialPageCount = () => TutorialShowcase.PageCount;
            FortalArenaRemote.ShowTutorialPage = ShowTutorialPage;
            FortalArenaRemote.GetLanguage = () => TutorialLanguage.Code;
            FortalArenaRemote.SetLanguage = TutorialLanguage.Set;
            FortalArenaRemote.ReportNow();
        }

        private void OnDisable()
        {
            FortalArenaRemote.IsTutorialOpen = null;
            FortalArenaRemote.CanOpenTutorial = null;
            FortalArenaRemote.OpenTutorial = null;
            FortalArenaRemote.CloseTutorial = null;
            FortalArenaRemote.GetTutorialPage = null;
            FortalArenaRemote.GetTutorialPageCount = null;
            FortalArenaRemote.ShowTutorialPage = null;
            FortalArenaRemote.GetLanguage = null;
            FortalArenaRemote.SetLanguage = null;
        }

        private void OpenTutorial()
        {
            if (TutorialSlides.Active != null || game == null || game.Wall == null) return;
            var slides = TutorialSlides.Open(game.Wall, () => game != null && game.TutorialAllowed);
            slides.Closing += game.PlayHowToPlayCloseSound;
            game.PlayHowToPlaySound();
        }

        private static void CloseTutorial()
        {
            if (TutorialSlides.Active != null) TutorialSlides.Active.Close();
        }

        // The launcher's BACK / NEXT (pages start at 1); it opens the slides first if they are closed.
        private void ShowTutorialPage(int page)
        {
            if (TutorialSlides.Active == null)
            {
                if (game == null || !game.TutorialAllowed) return;
                OpenTutorial();
            }
            if (TutorialSlides.Active != null) TutorialSlides.Active.GoToPage(page);
        }
    }
}
