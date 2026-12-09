using System.Collections;
using FortalReplay;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // Who plays, and the dropped-player pause.
    //   * The web launcher's START (or P) brings the player pads straight out on the floor (MemoryFarmGameManager.Arena).
    //     With Wait For Arena Start off, the old way: the wall plays its menu video to the end, then once someone is on
    //     the floor the screens
    //     fade to the player pads. Players are counted at that moment, and anyone who connects while the pads are up gets
    //     a pad too, with the row re-centred. Once gameplay runs, newcomers join mid-game (MemoryFarmGameManager.MidGameJoin), and
    //     a player who has picked a pad can leave and come back as many times as they like, as the same player.
    //   * Signal lost: a participant with no position for dropoutGraceSeconds pauses the game (farmers stop walking, the
    //     answer timer stops). When every participant is back, 3-2-1 and play resumes where it stopped. If someone is
    //     still missing after dropoutGiveUpSeconds they are dropped from the session and the rest play on.
    public sealed partial class MemoryFarmGameManager
    {
        [Header("Ready / dropped players")]
        [Tooltip("A player with no position for this long pauses the game (tag blips shorter than this are ignored).")]
        [SerializeField, Min(.1f)] float dropoutGraceSeconds = 1.5f;
        [Tooltip("If a lost player is not back after this long, they leave the session and the others play on.")]
        [SerializeField, Min(1f)] float dropoutGiveUpSeconds = 20f;
        const float ResumeCountdownSeconds = 3f;

        readonly bool[] readyPresent = new bool[MaxPlayers], participant = new bool[MaxPlayers], droppedOut = new bool[MaxPlayers];
        readonly float[] missingFor = new float[MaxPlayers], rejoinFor = new float[MaxPlayers];
        bool signalPaused;
        float pausedFor, resumeTimer;
        MemoryFarmReadyPanel wallReady, floorReady;

        // With a live UWB receiver the player count is whoever stands on the floor, not the Inspector.
        bool CountFromFloor => floorPlayers != null && floorPlayers.IsLive;

        void ApplyPlayerCount(int count)
        {
            count = Mathf.Clamp(count, 1, MaxPlayers);
            if (count == players.Count) return;
            playerCount = count;
            ResolvePlayers();
            foreach (var player in players) player.Reset(PlayerStartLocal(player.Index));
            UpdateScorePanels(false);
        }

        bool PlayerPresent(int index)
        {
            // บาส 2026-10-05 bug fix: inclusive on every edge. Rect.Contains excludes xMax/yMax, and UWB clamps a tag at or
            // past the right/far edge to exactly that value, so a player standing there read as "dropped" and paused the game.
            if (!TryGetInputLocalPoint(index, out var local)) return false;
            var r = FloorRect;
            return local.x >= r.xMin && local.x <= r.xMax && local.y >= r.yMin && local.y <= r.yMax;
        }

        // A tag's UNCLAMPED position inside the floor rect (PlayerPresent clamps onto the floor, so it is true for someone
        // standing beside it). Without UWB (mouse / Inspector count) there is nothing to check.
        bool StandsOnFloor(int index)
        {
            if (floorPlayers == null || !floorPlayers.IsLive) return true;
            if (!floorPlayers.TryGetLocalUnclamped(index, InputArea, out var local)) return false;
            var r = FloorRect;
            return local.x >= r.xMin && local.x <= r.xMax && local.y >= r.yMin && local.y <= r.yMax;
        }

        void EnsureReadyPanels()
        {
            var font = questionText != null ? questionText.font : null;
            if (wallReady == null && cutsceneArea != null)
            {
                wallReady = MemoryFarmReadyPanel.Create(cutsceneArea, true, font);
                wallSkin.DressPlates(wallReady.transform, cutsceneArea.rect.height);
            }
            if (floorReady == null && InputArea != null) floorReady = MemoryFarmReadyPanel.Create(InputArea, false, font);
        }

        void ShowReadyPanels(string title, string status, string hint, bool[] present, bool[] gone, int chips = -1)
        {
            EnsureReadyPanels();
            int required = chips > 0 ? chips : players.Count;
            wallReady?.Show(title, status, hint, present, gone, required);
            floorReady?.Show(title, status, hint, present, gone, required);
        }

        void HideReadyPanels() { wallReady?.Hide(); floorReady?.Hide(); }

        // Long enough that one stray reading from a tag does not open the game.
        const float DetectSeconds = .5f;
        const float MenuFadeSeconds = .5f;
        // A video that cannot play must not hold the menu forever: this long past its length, the game moves on.
        const float VideoGraceSeconds = 2f;
        float detectedFor, menuShownAt;
        bool enteringGame;
        Image wallCurtain, floorCurtain;

        void UpdateAutoStart(float dt)
        {
            if (enteringGame || HoldMenuForArenaStart() || !CountFromFloor || !MenuVideoDone()) return;
            detectedFor = CountPlayersAtStart() > 0 ? detectedFor + dt : 0f;
            if (detectedFor < DetectSeconds) return;
            detectedFor = 0f;
            StartCoroutine(FadeIntoGame());
        }

        bool MenuVideoDone()
        {
            var video = cutsceneMenuPanel != null ? cutsceneMenuPanel.GetComponentInChildren<MenuIntroVideo>(true) : null;
            if (video == null || video.intro == null) return true;
            return video.IntroFinished || Time.unscaledTime - menuShownAt > (float)video.intro.length + VideoGraceSeconds;
        }

        IEnumerator FadeIntoGame()
        {
            enteringGame = true;
            yield return FadeCurtains(0f, 1f);
            ResetGame();
            yield return FadeCurtains(1f, 0f);
            enteringGame = false;
        }

        IEnumerator FadeCurtains(float from, float to)
        {
            for (float time = 0f; time < MenuFadeSeconds; time += Time.unscaledDeltaTime)
            {
                SetCurtains(Mathf.Lerp(from, to, time / MenuFadeSeconds));
                yield return null;
            }
            SetCurtains(to);
        }

        void SetCurtains(float alpha)
        {
            if (wallCurtain == null) wallCurtain = CreateCurtain(cutsceneArea);
            if (floorCurtain == null) floorCurtain = CreateCurtain(playArea);
            foreach (var curtain in new[] { wallCurtain, floorCurtain })
            {
                if (curtain == null) continue;
                curtain.color = new Color(0f, 0f, 0f, alpha);
                curtain.gameObject.SetActive(alpha > 0f);
                curtain.transform.SetAsLastSibling();   // whatever panel opened meanwhile went last too
            }
        }

        static Image CreateCurtain(RectTransform canvas)
        {
            if (canvas == null) return null;
            var rect = UiThemeKit.Child(canvas, "Fade Curtain");
            UiThemeKit.Stretch(rect, 0);
            if (!rect.TryGetComponent(out Image image)) image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        // Reads who is on the floor now; 0 means there is nobody to start a game for.
        int CountPlayersAtStart()
        {
            if (ShouldUseDirectEditorMouse(0)) return 1;
            if (!CountFromFloor) return players.Count;
            floorPlayers.ResetOrder();
            return floorPlayers.SlotCount;
        }

        void StartSession()
        {
            state = GameState.Ready;
            signalPaused = false;
            System.Array.Clear(participant, 0, participant.Length);
            System.Array.Clear(droppedOut, 0, droppedOut.Length);
            System.Array.Clear(missingFor, 0, missingFor.Length);
            System.Array.Clear(rejoinFor, 0, rejoinFor.Length);
            HideQuestion();
            SetStagePauseVisible(false);
            SetSetAndSectionVisible(false);
            ClearParadeViews();
            BeginAfterReady(CountPlayersAtStart());
        }

        // Someone connected while the pads are up, before the game goes into the stage: one more player and one more pad.
        void UpdateLateJoiners()
        {
            if (!PadsActive || pads.Finishing || UsesEditorMouse) return;
            int count = Mathf.Min(floorPlayers.SlotCount, MaxPlayers);
            if (count <= players.Count) return;

            int firstNew = players.Count;
            for (int i = firstNew; i < count; i++)
            {
                AddPlayer(i);
                participant[i] = true;
            }
            pads.SetCount(count);
            UpdateScorePanels(false);
            Debug.Log($"[MemoryFarm] {count} players now (joined on the player pads)", this);
        }

        PlayerState AddPlayer(int index)
        {
            var player = new PlayerState(index, FindDirectRectIn(characterPanel, $"Player {index + 1}") ?? CreatePlayerAnchor(index));
            player.Reset(PlayerStartLocal(index));
            players.Add(player);
            playerCount = players.Count;
            return player;
        }

        void BeginAfterReady(int count)
        {
            ApplyPlayerCount(count);
            System.Array.Clear(participant, 0, participant.Length);
            for (int i = 0; i < count && i < participant.Length; i++) participant[i] = true;
            HideReadyPanels();
            // บาส 2026-10-22: right after Start (once READY has the count) each player picks their number on a floor pad
            // (shared PlayerPadSelect); when the pads and their particles are done the countdown runs and then the first parade.
            StartPlayerPads(count, () =>
            {
                if (padsShown) VoiceOnPadsDone();
                floorPlayers?.LockRoster(players.Count);   // into the stage: nobody new joins until the countdown
                // Anyone who walked off before the stage starts plays on their return; the others need not wait for them.
                for (int i = 0; i < players.Count && i < participant.Length; i++)
                    if (!PlayerPresent(i)) { participant[i] = false; droppedOut[i] = true; }
                BeginPlaySession();
                ReplayLog.Event("ready", 0f, 0f, null, ReplayLog.Data().Add("players", players.Count));
                if (music != null) music.ShowMenu(false);   // the gameplay track starts with the scene change, then 3-2-1
                EnterBarn(() =>
                {
                    StartCountdown();
                    floorPlayers?.OpenMidGameJoins();
                    // No pads (no UWB): the usual 3-2-1.
                    if (padsShown) stateTimer = Mathf.Max(stateTimer, afterPadsCountdownSeconds);
                });
            });
        }

        // The barn's way in: an airy riser climbs with the camera's zoom, and the sparkle peaks as the white covers the wall
        // (MemoryFarmBarnInterior: 3.2 s of road, the white rising over its last 0.8 s).
        const float BarnSparkleDelay = 2.4f;

        [Tooltip("Countdown after the player pads, before the first parade.")]
        [SerializeField, Min(0f)] float afterPadsCountdownSeconds = 3f;
        [Tooltip("Editor with the mouse as P1: show the player pads and let the mouse pick.")]
        [SerializeField] bool playerSelectInEditor = true;
        PlayerPadSelect pads;
        MemoryFarmBarnInterior barnInterior;
        MemoryFarmSetScenery setScenery;
        bool padsShown;
        bool PadsActive => pads != null && pads.Active;

        static readonly PlayerPadArt.Look FarmPadLook = new()
        {
            Folder = "MemoryFarm/PlayerSelect",
            // 2026-12-09 "ปุ่มใหญ่ไป ให้พอดีกับสนาม": smaller than the .175 default, so 1-4 players get the same pad size as 8.
            Size = .14f,
            NumberInk = new Color(.357f, .239f, .145f),
        };

        // The pad screen's style (shared by Play and the Editor bake).
        PlayerPadSelect InstallPads()
        {
            if (pads == null && playArea != null)
            {
                var style = new PlayerPadSelect.Style
                {
                    Title = "", Hint = "",   // no heading sign on the floor
                    TitleFont = MemoryFarmTheme.Black, BodyFont = MemoryFarmTheme.Bold, Players = floorPlayers,
                    Ground = Color.clear, WallGround = MemoryFarmTheme.Shade,
                    Plate = MemoryFarmTheme.Cream, Ink = MemoryFarmTheme.Cream, Accent = MemoryFarmTheme.Straw,
                    PadColor = PlayerColor,
                    // บาส 2026-11-10: a finished load is one beat, so the pad vanishes 0.55 s later with its burst but no pop.
                    PadVanished = (pad, k) => { if (farmVfx != null) farmVfx.PadBurst(pad, PlayerColor(k)); },
                    // 2026-12-03: the pads pop out one by one, climbing the same notes they play when stepped on.
                    PadAppeared = k => { if (sfx != null) sfx.Play(MemoryFarmSound.PadAppear, 0f, PadNotePitch(k)); },
                    // Step to pick: the pad's note when a player steps onto it, Bounty Hunter's marimba climb while they
                    // hold (PadHoldChime), and one marimba hit, the climb's top note, when the ring fills and the pad is theirs.
                    // Someone else's climb is already playing: a second voice on top would clash, so this step is silent.
                    PadStepped = k => { if (sfx != null && (padHoldChime == null || !padHoldChime.Busy)) sfx.Play(MemoryFarmSound.PadClaim, 0f, PadNotePitch(k)); },
                    PadClaimed = k => { if (sfx != null) sfx.Play(MemoryFarmSound.PadDone); },
                    EffectPlaying = () => farmVfx != null && farmVfx.FloorPlaying,
                    StyleText = (t, heading, face) => MemoryFarmTheme.StyleText(t, heading, face == MemoryFarmTheme.Ink ? face : face, .22f, MemoryFarmTheme.WoodDark, heading ? 6 : 3),
                };
                // Square cream cards with the number in the middle and a hold bar above each (PlayerPadArt)
                PlayerPadArt.Apply(style, FarmPadLook, () => playArea);
                // "ลบออกทิ้งได้เลยตัว player ใช้แค่อันใหม่อย่างเดียวพอ": only the new ring marks a player on the pad screen too.
                style.HideCursors = true;
                pads = PlayerPadSelect.Install(this, null, playArea, style);   // floor only
            }
            return pads;
        }

        // Pad k's claim note climbs the G major scale (the music's key): G A B D E G, then A B for pads 7-8 (2026-12-08).
        static readonly int[] PadNoteSemitones = { 0, 2, 4, 7, 9, 12, 14, 16 };
        static float PadNotePitch(int pad) => Mathf.Pow(2f, PadNoteSemitones[pad % PadNoteSemitones.Length] / 12f);

        // A set's change of place: the sparkle peaks as its white (0.5 s rise) covers the wall.
        const float SceneSparkleDelay = .1f;

        void InstallBarnInterior()
        {
            var backdrop = WallUi != null ? WallUi.Find(BackdropName) : null;
            var farmPicture = backdrop != null ? backdrop.GetComponent<RawImage>() : null;
            var farmerPanel = centerDisplay != null ? centerDisplay.parent as RectTransform : null;
            barnInterior = MemoryFarmBarnInterior.Install(gameObject, cutsceneArea, farmPicture, setAndSectionPanel, farmerPanel);
            setScenery = MemoryFarmSetScenery.Install(gameObject, barnInterior, cutsceneArea, finalSet);
            floorScenery = new MemoryFarmFloorScenery(playArea);
        }

        MemoryFarmFloorScenery floorScenery;

        bool SetSceneDue() => currentSection == 1 && setScenery != null && setScenery.ChangeDue(currentSet);

        // Runs before the set's rule card, so the card already shows over the new place.
        void StartSetSceneChange()
        {
            sceneJuice?.Clear();
            if (farmVfx != null) farmVfx.Clear();
            state = GameState.SceneChange;
            ClearParadeViews();
            HideQuestion();
            SetStagePauseVisible(false);
            SetSetAndSectionVisible(false);
            if (sfx != null) { sfx.Play(MemoryFarmSound.Whoosh); sfx.Play(MemoryFarmSound.Sparkle, SceneSparkleDelay); }
            // The scenery only marks itself arrived; Update starts the watch, so a dropped tag still pauses the game here.
            sceneArrived = false;
            int set = currentSet;
            setScenery.Play(set, () => sceneArrived = true, () => floorScenery?.ShowPlace(setScenery.PlaceName(set)));
        }

        bool sceneArrived;

        void UpdateSetSceneChange()
        {
            if (!sceneArrived) return;
            sceneArrived = false;
            VoiceOnPlace(currentSet);
            StartWatch();
        }

        // The way into the barn, then arrived; straight to arrived when the barn could not be set up.
        void EnterBarn(System.Action arrived)
        {
            // Set 1 keeps the player-select meadow floor; the floor only changes from set 2's place on.
            floorScenery?.ShowMeadow();
            // 2026-12-01 "ให้ logo ขยายแล้วหด ค่อยเลื่อนกล้อง": the wall kept its menu while the pads were up; its logo swells and
            // shrinks away first, then the menu goes (the farm picture under it is the same view) and the camera walks the road in.
            var logo = cutsceneMenuPanel != null ? cutsceneMenuPanel.GetComponent<MenuLogo>() : null;
            if (logo != null) logo.PlayExit(() => WalkIntoBarn(arrived));
            else WalkIntoBarn(arrived);
        }

        void WalkIntoBarn(System.Action arrived)
        {
            HideWallMenuAfterPads();
            VoiceOnBarn();
            if (barnInterior == null) { arrived(); return; }
            if (sfx != null) { sfx.Play(MemoryFarmSound.BarnRoad); sfx.Play(MemoryFarmSound.Sparkle, BarnSparkleDelay); }
            barnInterior.PlayEntrance(arrived);
        }

        void ShowFarmOutside()
        {
            if (setScenery != null) setScenery.Cancel();
            if (barnInterior != null) barnInterior.ShowOutside();
            floorScenery?.ShowMeadow();
        }

        void StartPlayerPads(int count, System.Action done)
        {
            InstallPads();
            if (pads == null) { done(); return; }
            padsShown = false;                 // Begin calls back at once (false) when there is nothing to pick on
            pads.Begin(count, done, playerSelectInEditor && UsesEditorMouse);
            padsShown = pads.Active;
            if (padsShown) VoiceOnPadsUp();
        }

        // Called every frame of a running session (not READY / Result). True = paused, skip the game update.
        bool UpdateDropouts(float dt)
        {
            // A dropped player back on the floor for dropoutGraceSeconds is a full participant again, with their score and
            // number, however many times they left. "Present" alone is any heard tag (its position is clamped onto the
            // floor), so they must really stand on the floor, and the hold keeps a one-frame blip from re-admitting them.
            for (int i = 0; i < players.Count && i < droppedOut.Length; i++)
            {
                if (!droppedOut[i]) continue;
                rejoinFor[i] = PlayerPresent(i) && StandsOnFloor(i) ? rejoinFor[i] + dt : 0f;
                if (rejoinFor[i] < dropoutGraceSeconds) continue;
                droppedOut[i] = false; participant[i] = true; missingFor[i] = 0f; rejoinFor[i] = 0f;
                ReplayLog.Event("player_rejoined", 0f, 0f, i, ReplayLog.Data().Add("set", currentSet).Add("question", currentSection));
            }
            bool anyLost = false, allBack = true;
            for (int i = 0; i < players.Count && i < participant.Length; i++)
            {
                if (!participant[i]) continue;
                bool here = PlayerPresent(i);
                readyPresent[i] = here;
                missingFor[i] = here ? 0f : missingFor[i] + dt;
                if (missingFor[i] >= dropoutGraceSeconds) anyLost = true;
                if (!here) allBack = false;
            }
            for (int i = 0; i < readyPresent.Length; i++) if (i >= players.Count || !participant[i]) readyPresent[i] = !droppedOut[i] && i < players.Count && PlayerPresent(i);

            if (!signalPaused)
            {
                if (!anyLost) return false;
                signalPaused = true; pausedFor = 0f; resumeTimer = 0f;
                if (sfx != null) sfx.Play(MemoryFarmSound.SignalLost);
                VoiceOnSignalLost();
                ReplayLog.Event("signal_lost", 2f, 0f, Missing(), ReplayLog.Data().Add("state", state.ToString()).Add("set", currentSet).Add("question", currentSection));
            }

            pausedFor += dt;
            if (!allBack && pausedFor >= dropoutGiveUpSeconds)
            {
                // Give up on whoever has really been gone past the grace; the rest carry on. (Was everyone missing this
                // exact frame, so a one-frame blip at that moment dropped a player who never left.)
                var lost = new System.Collections.Generic.List<int>();
                for (int i = 0; i < participant.Length; i++) if (participant[i] && !readyPresent[i] && missingFor[i] >= dropoutGraceSeconds) lost.Add(i);
                var gone = lost.ToArray();
                foreach (int i in gone) { participant[i] = false; droppedOut[i] = true; }
                if (gone.Length > 0) ReplayLog.Event("player_dropped", 0f, 0f, gone, ReplayLog.Data().Add("seconds", pausedFor).Add("set", currentSet).Add("question", currentSection));
                // บาส 2026-10-05 bug fix: nobody left -> back to the menu, instead of "everyone's back" and playing the
                // remaining sets to an empty floor.
                bool anyoneLeft = false;
                for (int i = 0; i < participant.Length; i++) if (participant[i]) anyoneLeft = true;
                if (!anyoneLeft) { ShowMenu(); return true; }
                if (gone.Length > 0) VoiceOnGaveUp();
                allBack = true;
                for (int i = 0; i < participant.Length; i++) if (participant[i] && !readyPresent[i]) allBack = false;
            }

            resumeTimer = allBack ? resumeTimer + dt : 0f;
            if (resumeTimer >= ResumeCountdownSeconds)
            {
                signalPaused = false;
                HideReadyPanels();
                if (sfx != null) sfx.Play(MemoryFarmSound.SignalBack);
                VoiceOnSignalBack();
                ReplayLog.Event("signal_back", 0f, 2f, null, ReplayLog.Data().Add("pausedSeconds", pausedFor));
                return false;
            }

            int left = Mathf.CeilToInt(Mathf.Max(0f, dropoutGiveUpSeconds - pausedFor));
            string status = allBack ? Mathf.Clamp(Mathf.CeilToInt(ResumeCountdownSeconds - resumeTimer), 1, 3).ToString() : MissingNames();
            string hint = allBack ? MemoryFarmText.EveryoneBack : MemoryFarmText.GetBack(left);
            ShowReadyPanels(allBack ? MemoryFarmText.ReadyToResume : MemoryFarmText.PlayerLost, status, hint, readyPresent, droppedOut);
            return true;
        }

        int[] Missing()
        {
            var list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < participant.Length; i++) if (participant[i] && !readyPresent[i]) list.Add(i);
            return list.ToArray();
        }

        string MissingNames()
        {
            var text = "";
            foreach (int i in Missing()) text += (text.Length > 0 ? "  " : "") + "P" + (i + 1);
            return text.Length > 0 ? MemoryFarmText.NamesLost(text) : "";
        }
    }
}
