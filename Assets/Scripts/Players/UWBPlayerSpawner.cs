using System;
using System.Collections.Generic;
using Fortal.Arena;
using Fortal.UWB;
using UnityEngine;

namespace Fortal.Players
{
    // Spawns playerCount players, each with no UWB tag at first: a tag that connects goes to the
    // first player still without one, whatever its number, first come first served, and stays with
    // that player for the session. Once every player has a tag, any further tag is turned away.
    // With Only Launcher Players on, the Fortal launcher's list decides who plays, at any time, the
    // same as Another World Restaurant (FoodIsekaiZ) and MAIN_ARENA_PLAYERS_AND_TAGS.md (2026-12-01):
    //   a tag with no customer name never plays, even when it is on the floor;
    //   before the round locks, a player whose name is taken off the list gives its tag back;
    //   once the round is locked (LockRoster) its slots stay, and each slot follows the list:
    //     a customer moved to a spare hat keeps their player, slot and score under the new tag,
    //     a name taken off empties the slot at once (handled like a lost signal),
    //     a newly listed tag joins the round as soon as gameplay runs (OpenMidGameJoins), as the next
    //     player number; with every number used it takes over an emptied slot from a score of 0
    //     (SlotTakenOver), or waits for the next round when every slot is held.
    // Console lines start with [UWBPlayerSpawner].
    public sealed class UWBPlayerSpawner : MonoBehaviour
    {
        // 2026-12-08 "ทำให้เล่นได้8คน": up to eight players (was six).
        public const int MaximumPlayers = 8;

        [Header("Player Template")]
        [Tooltip("Player prefab with UWBPlayerController, Rigidbody and SphereCollider.")]
        [SerializeField] private UWBPlayerController playerPrefab;
        [SerializeField] private Transform playerParent;
        [SerializeField] private bool spawnOnStart = true;

        [Header("Player Size")]
        [Tooltip("Overall scale of every Player, including marker and collider.")]
        [SerializeField, Min(0.05f)] private float playerScale = 0.462f;

        [Header("Players")]
        [Tooltip("Players in the game (Player 1 up). Each takes the next UWB tag that connects; tags connecting after that many are turned away.")]
        [SerializeField, Range(1, MaximumPlayers)] private int playerCount = 4;
        [Tooltip("Floor X/Z of Player 1, 2, ... before the first UWB frame, and the spawn point in standalone Simulation (Vector2.y is world Z).")]
        [SerializeField] private Vector2[] startPositions =
        {
            new Vector2(-3.3f, -1.65f),
            new Vector2(-1.1f, -1.65f),
            new Vector2(1.1f, -1.65f),
            new Vector2(3.3f, -1.65f),
            new Vector2(-4.4f, -1.65f),
            new Vector2(4.4f, -1.65f),
            new Vector2(-2.2f, -1.65f),
            new Vector2(2.2f, -1.65f)
        };

        [Header("Simulation")]
        [Tooltip("Number of simulated players (1-8). Applies to standalone Simulation only.")]
        [SerializeField, Range(1, MaximumPlayers)] private int simulationPlayerCount = 4;

        [Header("Launcher Players")]
        [Tooltip("เปิด: เฉพาะ Tag ที่ลูกค้า login ผ่าน Launcher เท่านั้นที่ได้เล่น Tag อื่นต่อเข้ามาเกมก็ไม่ detect และตามรายชื่อตลอดเวลา (เอาชื่อออก = ช่องว่างทันที, เปลี่ยนหมวก = ช่องเดิม) / ปิด: Tag ไหนต่อก่อนได้เล่นก่อน (ไว้เทสโดยไม่มี Launcher)")]
        [SerializeField] private bool onlyLauncherPlayers = true;

        [Header("Serial Presence")]
        [Tooltip("In Serial mode, disable each Player until its UWB tag is receiving fresh data. The tag stays registered so the Player can come back.")]
        [SerializeField] private bool disableOfflinePlayersInSerial = true;

        private readonly List<UWBPlayerController> spawnedPlayers = new List<UWBPlayerController>();
        // Tags turned away (logged once each, again after the launcher's list changes).
        private readonly HashSet<int> refusedTags = new HashSet<int>();
        // Tags kept out because the launcher does not list them, logged once each.
        private readonly HashSet<int> ignoredTags = new HashSet<int>();
        // Listed tags that found no free slot in the locked round, logged once each.
        private readonly HashSet<int> waitingTags = new HashSet<int>();
        // The launcher customer each player belongs to (their Fortal ID, or their name when they have
        // none), so a customer handed a spare hat is found again under the new tag.
        private readonly Dictionary<UWBPlayerController, string> customerKeys = new Dictionary<UWBPlayerController, string>();
        // Once the round is locked, only these players may come online; null while anyone may join.
        private HashSet<int> roster;
        // True while gameplay runs: from the first countdown until the results.
        private bool midGameJoinsOpen;
        private UWBManager uwbManager;
        private bool standaloneSimulationMode;

        // Raised when a new customer takes over the slot of one who left, before the slot changes hands.
        public event Action<UWBPlayerController> SlotTakenOver;

        public IReadOnlyList<UWBPlayerController> SpawnedPlayers => spawnedPlayers;

        public int MaxPlayers => Mathf.Clamp(playerCount, 1, MaximumPlayers);

        // Simulation's "+ Add Player" button: before the round locks, and again while gameplay runs.
        public bool CanAddSimulatedPlayer => standaloneSimulationMode && playerPrefab != null &&
            (roster == null ? spawnedPlayers.Count < MaxPlayers : midGameJoinsOpen && roster.Count < MaxPlayers);

        // True when UWBManager is set to Simulation; players are then placed and dragged by hand.
        public bool IsStandaloneSimulationMode => standaloneSimulationMode;

        private bool FollowsLauncher => onlyLauncherPlayers && !standaloneSimulationMode;

        private void Awake()
        {
            UWBManager manager = FindAnyObjectByType<UWBManager>();
            standaloneSimulationMode = manager != null && manager.IsSimulationMode;
            if (!standaloneSimulationMode)
            {
                return;
            }

            // Simulation only selects the mode here, so the UWB simulation pipeline is
            // switched off to keep it from overwriting hand-placed players.
            manager.enabled = false;
        }

        private void Start()
        {
            uwbManager = standaloneSimulationMode ? null : FindAnyObjectByType<UWBManager>();
            if (uwbManager != null) uwbManager.TagDetected += OnTagDetected;
            if (spawnOnStart)
            {
                SpawnPlayers();
            }
        }

        private void OnEnable()
        {
            FortalArenaPlayers.Changed += OnLauncherListChanged;
        }

        private void OnDisable()
        {
            FortalArenaPlayers.Changed -= OnLauncherListChanged;
        }

        private void Update()
        {
            RefreshPlayerPresence();
        }

        // A tag may play only when a customer logged in with it on the launcher page.
        private bool IsLauncherPlayer(int tagId)
        {
            return !FollowsLauncher || FortalArenaPlayers.TryGetByTag(tagId, out _);
        }

        // The customer a listed tag belongs to: their Fortal ID, or their name for a guest without
        // one. Empty when the tag is not on the list.
        private static string CustomerKey(int tagId)
        {
            if (!FortalArenaPlayers.TryGetByTag(tagId, out FortalArenaPlayers.Player customer)) return "";
            return string.IsNullOrEmpty(customer.id) ? "name:" + customer.name : "id:" + customer.id;
        }

        private bool IsTagHeld(int tagId)
        {
            foreach (UWBPlayerController player in spawnedPlayers)
                if (player != null && player.TagId == tagId) return true;
            return false;
        }

        // True for the players of the locked round, newcomers included.
        public bool IsInRound(UWBPlayerController player)
        {
            return player != null && roster != null && roster.Contains(player.PlayerId);
        }

        // Gameplay has really started: listed tags may now join the locked round.
        public void OpenMidGameJoins()
        {
            if (roster == null) return;
            midGameJoinsOpen = true;
            refusedTags.Clear();
            waitingTags.Clear();
        }

        // The results are up: anyone new waits for the next round.
        public void CloseMidGameJoins()
        {
            midGameJoinsOpen = false;
        }

        // Before the lock the new player goes through the player pads like everyone else; during gameplay
        // they join at once. A simulated player left out of the round goes in before another is made.
        public void AddSimulatedPlayer()
        {
            if (!CanAddSimulatedPlayer) return;

            UWBPlayerController player = roster != null ? spawnedPlayers.Find(p => p != null && !IsInRound(p)) : null;
            if (player == null)
            {
                int index = spawnedPlayers.Count;
                player = SpawnPlayer(index + 1, StartPosition(index), PlayerParent);
                spawnedPlayers.Add(player);
            }

            if (roster != null) JoinRound(player);
        }

        private void JoinRound(UWBPlayerController player)
        {
            roster.Add(player.PlayerId);
            Debug.Log($"[UWBPlayerSpawner] {player.name} joins the round mid-game", this);
        }

        // The launcher sends the whole list again on every change. Each player with a tag is matched
        // to it: a still-listed tag keeps its player (whoever's name it now carries, so swapped hats
        // swap names), a customer on a new tag moves their player to that tag, and a name taken off
        // empties the slot in the locked round or gives the tag back otherwise.
        private void OnLauncherListChanged()
        {
            ignoredTags.Clear();
            refusedTags.Clear();
            waitingTags.Clear();
            if (!FollowsLauncher) return;

            foreach (UWBPlayerController player in spawnedPlayers)
            {
                if (player == null || player.TagId == UWBPlayerController.NoTag) continue;
                if (IsLauncherPlayer(player.TagId))
                {
                    if (midGameJoinsOpen && IsInRound(player) && HasNewCustomer(player))
                    {
                        Debug.Log($"[UWBPlayerSpawner] Tag {player.TagId} was handed to a new customer, who starts from 0", this);
                        SlotTakenOver?.Invoke(player);
                    }

                    customerKeys[player] = CustomerKey(player.TagId);
                    continue;
                }

                if (TryFindNewTagOfCustomer(player, out int newTag))
                {
                    MoveToTag(player, newTag, "the same customer now wears this tag");
                    continue;
                }

                // The slot stays in the round, empty, so the tag can come back if the name does.
                if (IsInRound(player))
                {
                    Debug.Log($"[UWBPlayerSpawner] Player {player.PlayerId} (tag {player.TagId}) is off the launcher's list: the slot is empty", this);
                    continue;
                }

                ReleaseTag(player);
            }
        }

        // The same tag now carries another Fortal ID, and the earlier customer is off the list altogether (two
        // customers who only swapped hats are both still on it). A guest without a Fortal ID is known by name
        // only, so a changed name may be a corrected spelling and the score stays.
        private bool HasNewCustomer(UWBPlayerController player)
        {
            if (!customerKeys.TryGetValue(player, out string before)) return false;

            string now = CustomerKey(player.TagId);
            if (before == now || !before.StartsWith("id:") || !now.StartsWith("id:")) return false;

            foreach (FortalArenaPlayers.Player customer in FortalArenaPlayers.Players)
                if (CustomerKey(customer.tag) == before) return false;
            return true;
        }

        // A player whose customer is still listed under a tag nobody holds yet.
        private bool TryFindNewTagOfCustomer(UWBPlayerController player, out int newTag)
        {
            newTag = 0;
            if (!customerKeys.TryGetValue(player, out string key) || key.Length == 0) return false;

            foreach (FortalArenaPlayers.Player customer in FortalArenaPlayers.Players)
            {
                if (IsTagHeld(customer.tag) || CustomerKey(customer.tag) != key) continue;
                newTag = customer.tag;
                return true;
            }

            return false;
        }

        // The player keeps its number, slot and score; only the tag it reads changes.
        private void MoveToTag(UWBPlayerController player, int newTag, string reason)
        {
            int oldTag = player.TagId;
            if (oldTag != UWBPlayerController.NoTag) uwbManager?.UnregisterTag(oldTag);
            player.SetTagId(newTag);
            uwbManager?.RegisterTag(newTag);
            customerKeys[player] = CustomerKey(newTag);
            Debug.Log($"[UWBPlayerSpawner] Player {player.PlayerId} moves from tag {oldTag} to tag {newTag}: {reason}", this);
        }

        // A player outside the locked round whose name is gone hands its tag back; the player waits
        // for the next tag that connects.
        private void ReleaseTag(UWBPlayerController player)
        {
            int tagId = player.TagId;
            uwbManager?.UnregisterTag(tagId);
            player.SetTagId(UWBPlayerController.NoTag);
            customerKeys.Remove(player);
            Debug.Log($"[UWBPlayerSpawner] Tag {tagId} left Player {player.PlayerId}: its name is off the launcher's list", this);
        }

        // During a locked round a newly listed tag takes the lowest round slot whose name was taken off.
        private bool TryFillEmptySlot(int tagId)
        {
            UWBPlayerController empty = null;
            foreach (UWBPlayerController player in spawnedPlayers)
            {
                if (player == null || !IsInRound(player)) continue;
                if (player.TagId != UWBPlayerController.NoTag && IsLauncherPlayer(player.TagId)) continue;
                if (empty == null || player.PlayerId < empty.PlayerId) empty = player;
            }

            if (empty == null) return false;
            SlotTakenOver?.Invoke(empty);
            MoveToTag(empty, tagId, "it fills an empty slot");
            return true;
        }

        // Says once per tag (again after the launcher's list changes) that a heard tag is kept out, with
        // the tags the launcher did list, so a tag number mismatch shows in the log.
        private void LogIgnoredTag(int tagId)
        {
            if (!ignoredTags.Add(tagId)) return;

            var listed = new List<int>();
            foreach (FortalArenaPlayers.Player customer in FortalArenaPlayers.Players) listed.Add(customer.tag);
            Debug.Log($"[UWBPlayerSpawner] Tag {tagId} is heard but kept out: the launcher lists tags " +
                $"{(listed.Count > 0 ? string.Join(", ", listed) : "none")}", this);
        }

        private void OnDestroy()
        {
            if (uwbManager == null)
            {
                return;
            }

            uwbManager.TagDetected -= OnTagDetected;
            for (int i = 0; i < spawnedPlayers.Count; i++)
            {
                if (spawnedPlayers[i] != null && spawnedPlayers[i].TagId != UWBPlayerController.NoTag)
                {
                    uwbManager.UnregisterTag(spawnedPlayers[i].TagId);
                }
            }
        }

        // A tag was heard. It goes to the first player still without a tag; in a locked round that player
        // joins while gameplay runs (RefreshPlayerPresence). With none left, a listed tag takes over a slot
        // whose name was taken off, or is turned away.
        private void OnTagDetected(int tagId)
        {
            if (tagId < 0 || refusedTags.Contains(tagId) || IsTagHeld(tagId)) return;

            // Not refused for good: the tag is heard every frame, so it joins once the launcher lists it.
            if (!IsLauncherPlayer(tagId))
            {
                LogIgnoredTag(tagId);
                return;
            }

            UWBPlayerController waiting = null;
            foreach (UWBPlayerController player in spawnedPlayers)
            {
                if (player != null && player.TagId == UWBPlayerController.NoTag) { waiting = player; break; }
            }

            if (waiting == null)
            {
                if (roster != null && FollowsLauncher)
                {
                    if (midGameJoinsOpen && TryFillEmptySlot(tagId)) return;

                    // A slot may still empty in this round, so the tag is not refused for good.
                    if (waitingTags.Add(tagId))
                        Debug.Log($"[UWBPlayerSpawner] Tag {tagId} waits for the next round: every slot in this one is held", this);
                    return;
                }

                refusedTags.Add(tagId);
                Debug.Log($"[UWBPlayerSpawner] Tag {tagId} turned away: all {spawnedPlayers.Count} players already have a tag", this);
                return;
            }

            waiting.SetTagId(tagId);
            uwbManager.RegisterTag(tagId);
            customerKeys[waiting] = CustomerKey(tagId);
            Debug.Log(roster == null || midGameJoinsOpen
                ? $"[UWBPlayerSpawner] Tag {tagId} joins as Player {waiting.PlayerId}"
                : $"[UWBPlayerSpawner] Tag {tagId} joins as Player {waiting.PlayerId} and waits until gameplay runs", this);
        }

        [ContextMenu("Spawn Players")]
        public void SpawnPlayers()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[UWBPlayerSpawner] Spawn Players works in Play Mode only.", this);
                return;
            }

            if (playerPrefab == null)
            {
                Debug.LogError("[UWBPlayerSpawner] Assign the player prefab before spawning.", this);
                return;
            }

            ClearSpawnedPlayers();
            roster = null;
            midGameJoinsOpen = false;
            int count = Mathf.Clamp(standaloneSimulationMode ? simulationPlayerCount : playerCount, 1, MaximumPlayers);
            for (int i = 0; i < count; i++)
            {
                spawnedPlayers.Add(SpawnPlayer(i + 1, StartPosition(i), PlayerParent));
            }
        }

        private Transform PlayerParent => playerParent != null ? playerParent : transform;

        // A player past the end of Start Positions (a scene saved when there were fewer players) gets a spot of its own
        // along the same row instead of the floor's centre, so two simulated players never land on top of each other.
        private Vector2 StartPosition(int index)
        {
            if (startPositions != null && index < startPositions.Length) return startPositions[index];
            float x = Mathf.Lerp(-4.4f, 4.4f, (index % MaximumPlayers + .5f) / MaximumPlayers);
            return new Vector2(x, -1.65f);
        }

        // Fixes who starts the round: from now on only these players show when their tag is online and
        // listed (they may still drop out and come back). Others stay hidden until OpenMidGameJoins.
        public void LockRoster(IEnumerable<int> playerIds)
        {
            roster = new HashSet<int>(playerIds);
            midGameJoinsOpen = false;
            waitingTags.Clear();
            Debug.Log($"[UWBPlayerSpawner] Players locked in: {string.Join(", ", roster)}", this);
        }

        // Back at the menu: anyone listed may join again, and players who waited get their turn.
        public void UnlockRoster()
        {
            roster = null;
            midGameJoinsOpen = false;
            waitingTags.Clear();
            refusedTags.Clear();
            ReleaseUnlistedTags();
            RemoveAddedSimulatedPlayers();
        }

        // A slot emptied during the round no longer keeps its old tag, so the next group can use the player.
        private void ReleaseUnlistedTags()
        {
            foreach (UWBPlayerController player in spawnedPlayers)
            {
                if (player == null || player.TagId == UWBPlayerController.NoTag || IsLauncherPlayer(player.TagId)) continue;
                ReleaseTag(player);
            }
        }

        // Simulation starts every round with Simulation Player Count players again.
        private void RemoveAddedSimulatedPlayers()
        {
            if (!standaloneSimulationMode) return;

            for (int i = spawnedPlayers.Count - 1; i >= simulationPlayerCount; i--)
            {
                if (spawnedPlayers[i] != null)
                {
                    spawnedPlayers[i].gameObject.SetActive(false);
                    Destroy(spawnedPlayers[i].gameObject);
                }

                spawnedPlayers.RemoveAt(i);
            }
        }

        public bool TryGetPlayer(int playerId, out UWBPlayerController player)
        {
            for (int i = 0; i < spawnedPlayers.Count; i++)
            {
                if (spawnedPlayers[i] != null && spawnedPlayers[i].PlayerId == playerId)
                {
                    player = spawnedPlayers[i];
                    return true;
                }
            }

            player = null;
            return false;
        }

        // A player starts with no tag; the spawner registers the tag it is given (OnTagDetected) and
        // keeps that registration, so a disabled offline player still receives frames.
        private UWBPlayerController SpawnPlayer(int playerId, Vector2 startPosition, Transform targetParent)
        {
            UWBPlayerController controller = Instantiate(playerPrefab, targetParent);
            controller.gameObject.SetActive(false);
            controller.SetUwbTrackingEnabled(!standaloneSimulationMode);
            controller.Configure(playerId, UWBPlayerController.NoTag);
            controller.SetStandaloneWorldPosition(startPosition);
            controller.SetPlayerScale(playerScale);
            controller.gameObject.SetActive(true);
            return controller;
        }

        private void ClearSpawnedPlayers()
        {
            for (int i = 0; i < spawnedPlayers.Count; i++)
            {
                if (spawnedPlayers[i] == null)
                {
                    continue;
                }

                if (spawnedPlayers[i].TagId != UWBPlayerController.NoTag) uwbManager?.UnregisterTag(spawnedPlayers[i].TagId);
                spawnedPlayers[i].gameObject.SetActive(false);
                Destroy(spawnedPlayers[i].gameObject);
            }

            spawnedPlayers.Clear();
            customerKeys.Clear();
            refusedTags.Clear();
            waitingTags.Clear();
        }

        // A player shows only while they are in the round (once it is locked), their tag is on the
        // launcher's list, and, in Serial mode, their tag is heard. An emptied slot therefore behaves
        // like a lost signal: the player object hides and nothing waits for it.
        private void RefreshPlayerPresence()
        {
            if (standaloneSimulationMode || uwbManager == null)
            {
                return;
            }

            bool hideOffline = disableOfflinePlayersInSerial && uwbManager.IsSerialMode;
            for (int i = 0; i < spawnedPlayers.Count; i++)
            {
                UWBPlayerController player = spawnedPlayers[i];
                if (player == null)
                {
                    continue;
                }

                bool allowed = roster == null || roster.Contains(player.PlayerId);
                bool listed = !FollowsLauncher || (player.TagId != UWBPlayerController.NoTag && IsLauncherPlayer(player.TagId));
                bool online = !hideOffline || uwbManager.IsTagOnline(player.TagId);
                if (!allowed && midGameJoinsOpen && player.TagId != UWBPlayerController.NoTag && listed && online)
                {
                    JoinRound(player);
                    allowed = true;
                }

                bool show = allowed && listed && online;
                if (player.gameObject.activeSelf != show)
                {
                    player.gameObject.SetActive(show);
                    if (show && roster == null) Debug.Log($"[UWBPlayerSpawner] Player {player.PlayerId} (tag {player.TagId}) connected", this);
                }
            }
        }
    }
}
