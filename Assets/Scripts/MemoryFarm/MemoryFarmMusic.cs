using UnityEngine;

namespace Deepspace
{
    // The background music, as flat 2D sound: one track on the menu, another during a session's rounds.
    // Two voices take turns, so each pass fades into the start of the next instead of hitting the track's hard ending,
    // and moving between the menu and the rounds fades one track into the other.
    public sealed class MemoryFarmMusic : MonoBehaviour
    {
        // This asset points at the tracks, so the tracks themselves can stay in Assets/Sound/Music.
        const string CatalogPath = "MemoryFarm/FarmerArt";
        // Both tracks measure about -15 LUFS while the effects' loudest moments sit near -27 LUFS (median), so at .2 the
        // music sits near -29 LUFS, a little under the effects, and the big cues still duck it.
        const float Volume = .2f;
        // Each recording plays at full level until here and then stops. Measured from these files, so a new file needs a new value.
        const float MenuTrackEndSeconds = 84.2f;
        const float GameplayTrackEndSeconds = 125f;
        const float LoopCrossfadeSeconds = 4f;
        // Moving between the menu and the rounds swaps tracks faster than a loop does, so the change is heard at once.
        const float SwitchCrossfadeSeconds = 1.5f;
        // Under a big cue (result, rule card, time's up) the music steps back this far, so the two do not fight.
        const float DuckGain = .6f;
        const float DuckFadeSeconds = .25f;

        AudioClip menuTrack, gameplayTrack;
        AudioSource playing, next;
        float duckUntil, duck = 1f;
        // How far into the current crossfade, and its length. A negative elapsed time means no crossfade is running.
        float fadeElapsed = -1f, fadeSeconds;

        // Lowers the music for the next seconds, fading down and back up.
        public void Duck(float seconds)
        {
            duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + seconds);
        }

        // Fades to the menu track, or to the gameplay track when menu is false. Asking for the track already playing does nothing.
        public void ShowMenu(bool menu)
        {
            var track = menu ? menuTrack : gameplayTrack;
            if (track == null) return;
            if (fadeElapsed >= 0f ? next.clip == track : playing.clip == track) return;
            CrossfadeTo(track, SwitchCrossfadeSeconds);
        }

        // Starts the menu music on host and returns it. Without the files the game stays silent, logs a warning and gets null.
        // A missing track falls back to the other one, so the game still has music.
        public static MemoryFarmMusic Play(GameObject host)
        {
            var catalog = Resources.Load<ArtCatalog>(CatalogPath);
            var menu = catalog != null ? catalog.MenuMusic : null;
            var gameplay = catalog != null ? catalog.GameplayMusic : null;
            if (menu == null && gameplay == null)
            {
                Debug.LogWarning($"[MemoryFarm] No music set on Resources/{CatalogPath}.", host);
                return null;
            }

            var music = host.AddComponent<MemoryFarmMusic>();
            music.Begin(menu != null ? menu : gameplay, gameplay != null ? gameplay : menu);
            return music;
        }

        void Begin(AudioClip menu, AudioClip gameplay)
        {
            menuTrack = menu;
            gameplayTrack = gameplay;
            playing = AddVoice();
            next = AddVoice();
            playing.clip = menuTrack;
            playing.volume = Volume;
            playing.Play();
        }

        AudioSource AddVoice()
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            return voice;
        }

        // Starts track from its beginning on the free voice and fades it in over seconds while the current one fades out.
        void CrossfadeTo(AudioClip track, float seconds)
        {
            // A crossfade already running ends here, so only two voices are ever heard.
            if (fadeElapsed >= 0f) FinishCrossfade();
            next.clip = track;
            next.time = 0f;
            next.volume = 0f;
            next.Play();
            fadeElapsed = 0f;
            fadeSeconds = seconds;
        }

        void FinishCrossfade()
        {
            playing.Stop();
            (playing, next) = (next, playing);
            fadeElapsed = -1f;
        }

        // Where this track's loop crossfade must be over. A shorter file ends before its measured end, so its real end is used.
        float TrackEnd(AudioClip track)
        {
            float end = track == menuTrack ? MenuTrackEndSeconds : GameplayTrackEndSeconds;
            return Mathf.Min(end, track.length);
        }

        void Update()
        {
            float duckTarget = Time.unscaledTime < duckUntil ? DuckGain : 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * (1f - DuckGain) / DuckFadeSeconds);
            // The web launcher's music level (FortalArenaRemote kit, ADMIN > game settings), every frame so a change is heard at once.
            float level = Volume * duck * Fortal.Arena.FortalArenaSettings.Music;

            if (fadeElapsed < 0f && playing.time >= TrackEnd(playing.clip) - LoopCrossfadeSeconds)
                CrossfadeTo(playing.clip, LoopCrossfadeSeconds);
            if (fadeElapsed < 0f) { playing.volume = level; return; }

            fadeElapsed += Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01(fadeElapsed / fadeSeconds);
            // Equal-power curves keep the loudness steady while the two passes overlap.
            float angle = fade * Mathf.PI * .5f;
            playing.volume = level * Mathf.Cos(angle);
            next.volume = level * Mathf.Sin(angle);
            if (fade >= 1f) FinishCrossfade();
        }
    }
}
