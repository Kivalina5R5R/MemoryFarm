using UnityEngine;

namespace Deepspace
{
    // The background music: one track for the whole session, menu and rounds alike, as flat 2D sound.
    // Two voices take turns so each pass fades into the start of the next instead of hitting the track's hard ending.
    public sealed class MemoryFarmMusic : MonoBehaviour
    {
        // This asset points at the track, so the track itself can stay in Assets/Sound/Music.
        const string CatalogPath = "MemoryFarm/FarmerArt";
        // The track measures -15 LUFS while the effects' loudest moments sit near -27 LUFS (median), so at .6 the music
        // played about 8 dB over them. At .2 it sits near -29 LUFS, a little under the effects, and the big cues still duck it.
        const float Volume = .2f;
        // The recording plays at full level until here and then stops dead. Measured from this track, so a new file needs a new value.
        const float TrackEndSeconds = 122f;
        const float CrossfadeSeconds = 4f;
        // Under a big cue (result, rule card, time's up) the music steps back this far, so the two do not fight.
        const float DuckGain = .6f;
        const float DuckFadeSeconds = .25f;

        AudioSource playing, next;
        float duckUntil, duck = 1f;

        // Lowers the music for the next seconds, fading down and back up.
        public void Duck(float seconds)
        {
            duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + seconds);
        }

        // Starts the music on host and returns it. Without the file the game stays silent, logs a warning and gets null.
        public static MemoryFarmMusic Play(GameObject host)
        {
            var catalog = Resources.Load<ArtCatalog>(CatalogPath);
            var track = catalog != null ? catalog.Music : null;
            if (track == null)
            {
                Debug.LogWarning($"[MemoryFarm] No music set on Resources/{CatalogPath}.", host);
                return null;
            }

            var music = host.AddComponent<MemoryFarmMusic>();
            music.Begin(track);
            return music;
        }

        void Begin(AudioClip track)
        {
            playing = AddVoice(track);
            next = AddVoice(track);
            playing.volume = Volume;
            playing.Play();
        }

        AudioSource AddVoice(AudioClip track)
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.clip = track;
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            return voice;
        }

        void Update()
        {
            float duckTarget = Time.unscaledTime < duckUntil ? DuckGain : 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * (1f - DuckGain) / DuckFadeSeconds);
            float level = Volume * duck;

            // A shorter track ends before TrackEndSeconds, so the crossfade starts from its real end instead and the music never stops.
            float trackEnd = playing.clip != null ? Mathf.Min(TrackEndSeconds, playing.clip.length) : TrackEndSeconds;
            float fade = 1f - (trackEnd - playing.time) / CrossfadeSeconds;
            if (fade <= 0f) { playing.volume = level; return; }
            if (!next.isPlaying) next.Play();

            // Equal-power curves keep the loudness steady while the two passes overlap.
            float angle = Mathf.Clamp01(fade) * Mathf.PI * .5f;
            playing.volume = level * Mathf.Cos(angle);
            next.volume = level * Mathf.Sin(angle);
            if (fade < 1f) return;

            playing.Stop();
            (playing, next) = (next, playing);
        }
    }
}
