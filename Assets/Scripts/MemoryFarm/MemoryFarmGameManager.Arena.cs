using System.Collections.Generic;
using System.Linq;
using Fortal.Arena;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepspace
{
    // 2026-11-27 "เอา Add_on ไปใส่ให้เหมือน BountyHunter BossSlayer": the Fortal launcher systems those two games use
    // (FortalArenaRemote kit 3.3, ARENA_FLOW_INTEGRATION_TH.md), here in Memory Farm:
    //  - START: the menu no longer opens the game by itself. The web launcher's START (which takes the players' credit
    //    first) brings the player pads out on the floor at once. P stands in for the launcher's START
    //    (testing in the Editor and Simulation, and the staff's own START). Back at the menu, the next group needs START again.
    //  - tutorial: the "how to play" slides open only from the launcher's TUTORIAL button, never by themselves
    //    (2026-12-01 "how to play ไม่ต้องขึ้นตอนเปิดเกม ให้ขึ้นตอนกดจาก launcher เท่านั้น").
    //  - seats and names: which UWB tag plays as Player 1, 2, ... goes to the launcher, and each paying customer's name
    //    replaces "Player N" on the wall HUD tags, the result rows and the winner line.
    //  - scores: when the result shows, each player's score goes to the launcher by tag, the best memory starred.
    // Tutorial and TH/EN are handed to the kit by MemoryFarmArenaRemote. Console lines start with [MemoryFarmArena].
    public sealed partial class MemoryFarmGameManager
    {
        [Header("Fortal launcher")]
        [Tooltip("Keep the menu until the web launcher's START (or P) is pressed, so a round is never played without paying.")]
        [SerializeField] bool waitForArenaStart = true;

        const float ArenaSeatCheckSeconds = .5f;
        bool arenaStartPressed;
        float nextArenaSeatCheck;
        int[] arenaSeats = new int[0];

        // The operator's TUTORIAL slides may only run at the menu, before the floor fades into the game.
        public bool TutorialAllowed => !gameStarted && !enteringGame;

        // The wall the round plays on (the world-space SideDisplay canvas); the how-to-play slides open on it too.
        public RectTransform Wall => cutsceneArea;

        // The how-to-play sign drops in.
        public void PlayHowToPlaySound()
        {
            if (sfx != null) sfx.Play(MemoryFarmSound.HowToPlay);
        }

        // The how-to-play sign is pulled back up.
        public void PlayHowToPlayCloseSound()
        {
            if (sfx != null) sfx.Play(MemoryFarmSound.HowToPlayClose);
        }

        bool IsWaitingForArenaStart => waitForArenaStart && !gameStarted && !enteringGame && !arenaStartPressed;

        void InstallArenaStart()
        {
            FortalArenaButtons.AddStart(PressArenaStart, () => IsWaitingForArenaStart);
        }

        void RemoveArenaStart() => FortalArenaButtons.Remove("start");

        // 2026-11-27 "ปุ่ม P แค่เป็นการเอาปุ่มเลือก player ออกมา": START only brings the player pads out on the floor, at
        // once - no fade, no waiting for someone to stand there first. The wall keeps its menu until everyone has picked
        // (BeginAfterReady hides it); players who step on later get a pad of their own (UpdateLateJoiners).
        void PressArenaStart()
        {
            if (!IsWaitingForArenaStart) return;
            arenaStartPressed = true;
            Debug.Log("[MemoryFarmArena] START (launcher or P): the player pads come out", this);
            // The wall's start page stays as it is (no hide and show), so its video and logo keep moving smoothly.
            ResetGame(true);
            if (!PadsActive) HideWallMenuAfterPads();
        }

        // The pads are done: the wall leaves its menu for the game.
        void HideWallMenuAfterPads() => SetPanelVisible(cutsceneMenuPanel, false);

        // Back at the menu: the next group pays again.
        void ResetArenaMenu()
        {
            arenaStartPressed = false;
        }

        // From UpdateAutoStart: true while the menu still waits for START. P presses it here.
        bool HoldMenuForArenaStart()
        {
            if (!IsWaitingForArenaStart) return false;
            // P opened the pads this frame: nothing else of the menu runs now.
            if (StaffStartPressed()) { PressArenaStart(); return true; }
            return true;
        }

        // P = the launcher's START button, the same as Boss Slayer's Simulation. This project reads input through the
        // Input System package only.
        static bool StaffStartPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.pKey.wasPressedThisFrame;
        }

        // Every frame, from Update: twice a second the seats and names.
        void TickArena()
        {
            if (Time.unscaledTime < nextArenaSeatCheck) return;
            nextArenaSeatCheck = Time.unscaledTime + ArenaSeatCheckSeconds;
            ReportArenaSeats();
        }

        void ReportArenaSeats()
        {
            var seats = new int[players.Count];
            for (int slot = 0; slot < seats.Length; slot++) seats[slot] = ArenaSeatTagForSlot(slot);
            if (seats.SequenceEqual(arenaSeats)) return;

            arenaSeats = seats;
            FortalArenaPlayers.SetSeats(seats);
            Debug.Log($"[MemoryFarmArena] Seats by player: {string.Join(", ", seats)}", this);
        }

        int ArenaTagForSlot(int slot) => floorPlayers != null ? floorPlayers.TagForSlot(slot) : 0;

        // The seats go to the launcher, which refuses START while a seated tag has no name: only a tag on the floor
        // now counts, so someone who walked off (or whose name was taken off) never blocks the next group.
        int ArenaSeatTagForSlot(int slot) =>
            floorPlayers != null && floorPlayers.TryGetPlayer(slot, out var player) && player.TagId > 0 ? player.TagId : 0;

        // A customer name longer than this keeps only its first word (2026-11-27 "ถ้าชื่อยาวตัดมาแค่ก่อนเว้นวรรค"); a first
        // word still longer is cut with "…", so the name stays inside the wall's player tags.
        const int ArenaNameMaxLength = 12;

        // The launcher's name for player slot index without emoji, "Playern" when the name was only emoji,
        // or "Player n" when the launcher sent no customer for this slot.
        string ArenaPlayerLabel(int index)
        {
            int tag = ArenaTagForSlot(index);
            string name = FortalArenaPlayers.NameForTag(tag).Trim();
            if (string.IsNullOrEmpty(name))
            {
                // A customer who stepped off the floor has no seat, so the kit cannot number an emoji-only name.
                bool isCustomer = FortalArenaPlayers.TryGetByTag(tag, out _);
                return isCustomer ? $"Player{index + 1}" : MemoryFarmText.Player(index + 1);
            }
            if (name.Length <= ArenaNameMaxLength) return name;

            int space = name.IndexOf(' ');
            if (space > 0) name = name.Substring(0, space);
            if (name.Length <= ArenaNameMaxLength) return name;

            int cut = ArenaNameMaxLength - 1;
            if (char.IsHighSurrogate(name[cut - 1])) cut--;   // never half of an emoji
            return name.Substring(0, cut) + "…";
        }

        // When the result shows (once per session): score by tag in player order, the top score(s) as winners.
        // Players without a tag (Simulation, mouse testing) are left out.
        void ReportArenaScores()
        {
            int top = players.Count > 0 ? players.Max(p => p.Score) : 0;
            var tags = new List<int>();
            var scores = new List<int>();
            var wins = new List<bool>();
            foreach (var player in players.OrderBy(p => p.Index))
            {
                int tag = ArenaTagForSlot(player.Index);
                if (tag <= 0) continue;
                tags.Add(tag);
                scores.Add(player.Score);
                wins.Add(top > 0 && player.Score == top);
            }

            if (tags.Count == 0)
            {
                Debug.Log("[MemoryFarmArena] No player has a UWB tag: no scores sent", this);
                return;
            }
            FortalArenaPlayers.ReportScoresByTag(tags.ToArray(), scores.ToArray(), wins.ToArray());
            Debug.Log($"[MemoryFarmArena] Scores sent for tags {string.Join(", ", tags)}", this);
        }
    }
}
