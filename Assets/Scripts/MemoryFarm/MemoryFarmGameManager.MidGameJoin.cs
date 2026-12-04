using Fortal.Players;
using FortalReplay;
using UnityEngine;

namespace Deepspace
{
    // Players who join while the game runs (2026-12-03, ADD_PLAYER_MID_GAME.md). UWBPlayerSpawner decides who may join and
    // FloorPlayerInput gives them the next slot; here they become a player of the game, with no player pads.
    //   * A newcomer starts at 0 and nobody else's number or score changes. Their name comes from the launcher by tag.
    //   * They start out like a dropped player who is coming back: they count once they have stood on the floor for
    //     dropoutGraceSeconds (UpdateDropouts), so a customer still walking in never pauses the game for the others.
    //   * Someone who joins during a minigame sits that one out.
    //   * With every number used, a newcomer takes over the slot of a customer taken off the launcher's list, from 0.
    public sealed partial class MemoryFarmGameManager
    {
        readonly bool[] sitsOutMinigame = new bool[FloorPlayerInput.MaxSlots];

        void OnDestroy()
        {
            if (playerSpawner != null) playerSpawner.SlotTakenOver -= ClearLeavingPlayer;
        }

        void UpdateMidGameJoins()
        {
            // The Ready state belongs to the player pads (UpdateLateJoiners), and the result rows are already laid out.
            if (floorPlayers == null || state == GameState.Ready || state == GameState.Result) return;
            int count = Mathf.Min(floorPlayers.SlotCount, FloorPlayerInput.MaxSlots);
            if (count <= players.Count) return;

            while (players.Count < count)
            {
                int index = players.Count;
                StartFromZero(AddPlayer(index));
                participant[index] = false;
                droppedOut[index] = true;
                missingFor[index] = rejoinFor[index] = 0f;
                ReplayLog.Event("player_joined", 0f, 0f, index, ReplayLog.Data().Add("set", currentSet).Add("question", currentSection));
                Debug.Log($"[MemoryFarm] Player {index + 1} joins mid-game", this);
            }
            UpdateScorePanels(false);
        }

        // A new customer takes this player's slot: nothing the earlier one earned stays with it.
        void ClearLeavingPlayer(UWBPlayerController leaving)
        {
            int slot = floorPlayers.SlotOf(leaving);
            if (!gameStarted || slot < 0 || slot >= players.Count) return;

            StartFromZero(players[slot]);
            miniScore[slot] = 0;
            UpdateScorePanels(false);
            Debug.Log($"[MemoryFarm] Player {slot + 1} is a new customer: score back to 0", this);
        }

        void StartFromZero(PlayerState player)
        {
            player.Reset(PlayerStartLocal(player.Index));
            player.AnswerSince = float.MaxValue;
            player.LastRealZone = -1;
            // Has not been seen during this question yet, so a reveal on screen does not call them wrong.
            player.Absent = true;
            sitsOutMinigame[player.Index] = state == GameState.Minigame;
        }
    }
}
