using System.Collections.Generic;
using UnityEngine;

namespace Deepspace
{
    // Every sound effect the game plays. The file of each lives in Resources/MemoryFarmSfx under the name in its Cue entry.
    public enum MemoryFarmSound
    {
        PadClaim, PadLoad, PadDone, PadVanish,
        Whoosh, BarnRoad, Sparkle,
        Count, Go, FarmerIn, Question, Tick,
        Correct, Wrong, Streak,
        Rule, Break,
        Catch, CatchGold, EggCatch, EggGone, TimeUp,
        Result, SignalLost, SignalBack,
        ChickensOut, HowToPlay, HowToPlayClose,
        PadAppear, WhoIsMissing, NoAnswer, ScoreCount, LogoIn, LogoOut,
    }

    // Plays the game's sound effects as flat 2D sound over the music. The files were levelled against the music beforehand
    // (each one's loudest 100 ms sits a set amount over the music's level), so every cue plays at the same master volume.
    // To keep cues from piling up, each one has a shortest gap between plays and a cap on how many of it sound at once.
    public sealed class MemoryFarmSfx : MonoBehaviour
    {
        const string Folder = "MemoryFarmSfx/";
        const int VoiceCount = 12;

        // How long a choked voice takes to fade out.
        const float ChokeFadeSeconds = .08f;

        // One cue: its file, the shortest gap between two plays, how many of it may sound at once, a random pitch
        // spread (as a fraction) so a sound heard many times in a row does not sound copied, and the sounds it chokes:
        // when it starts, those still ringing fade out, so a run of notes is heard as one voice moving on.
        readonly struct Cue
        {
            public readonly string File;
            public readonly float MinGap;
            public readonly int MaxAtOnce;
            public readonly float PitchSpread;
            public readonly MemoryFarmSound[] Chokes;

            public Cue(string file, float minGap, int maxAtOnce, float pitchSpread = 0f, params MemoryFarmSound[] chokes)
            {
                File = file; MinGap = minGap; MaxAtOnce = maxAtOnce; PitchSpread = pitchSpread; Chokes = chokes;
            }
        }

        static readonly Dictionary<MemoryFarmSound, Cue> Cues = new()
        {
            // บาส 2026-11-10: players picking at once made the pad sounds clash, so the pads are one voice. A new step note
            // fades out the last one (pads ring at different pitches), and PadHoldChime skips it while the climb sounds.
            [MemoryFarmSound.PadClaim] = new("pad_claim", .05f, 1, 0f, MemoryFarmSound.PadClaim),
            // Bounty Hunter's marimba climb while a pad fills (PadHoldChime). It fades out the step note so the two never
            // clash. The pick note fades out the climb, whose next note would otherwise land just after it as a second hit.
            [MemoryFarmSound.PadLoad] = new("pad_load", .1f, 1, 0f, MemoryFarmSound.PadClaim),
            // Two pads taken in the same moment sound as one pick.
            [MemoryFarmSound.PadDone] = new("pad_done", .3f, 1, 0f, MemoryFarmSound.PadClaim, MemoryFarmSound.PadLoad),
            [MemoryFarmSound.PadVanish] = new("pad_vanish", .07f, 2, .06f),
            [MemoryFarmSound.Whoosh] = new("whoosh", .3f, 1),
            [MemoryFarmSound.BarnRoad] = new("barn_road", 1f, 1),
            [MemoryFarmSound.Sparkle] = new("sparkle", 1f, 1),
            [MemoryFarmSound.Count] = new("count", .3f, 1),
            [MemoryFarmSound.Go] = new("go", .5f, 1),
            [MemoryFarmSound.FarmerIn] = new("farmer_in", .2f, 1, .04f),
            [MemoryFarmSound.Question] = new("question", .5f, 1),
            [MemoryFarmSound.Tick] = new("tick", .3f, 1),
            [MemoryFarmSound.Correct] = new("correct", .5f, 1),
            [MemoryFarmSound.Wrong] = new("wrong", .5f, 1),
            [MemoryFarmSound.Streak] = new("streak", .5f, 1),
            [MemoryFarmSound.Rule] = new("rule", .5f, 1),
            [MemoryFarmSound.Break] = new("break", .5f, 1),
            [MemoryFarmSound.Catch] = new("catch", .06f, 3, .06f),
            [MemoryFarmSound.CatchGold] = new("catch_gold", .1f, 2),
            [MemoryFarmSound.EggCatch] = new("egg_catch", .06f, 3, .06f),
            [MemoryFarmSound.EggGone] = new("egg_gone", .15f, 1, .08f),
            [MemoryFarmSound.TimeUp] = new("time_up", .5f, 1),
            [MemoryFarmSound.Result] = new("result", 1f, 1),
            [MemoryFarmSound.SignalLost] = new("signal_lost", .5f, 1),
            [MemoryFarmSound.SignalBack] = new("signal_back", .5f, 1),
            // Real hens, CC0 on Freesound: 316921 (Rudmer_Rotteveel) and 406094 (Zajjman).
            [MemoryFarmSound.ChickensOut] = new("chickens_out", .5f, 1),
            // Marimba made in code, with a wood knock that is CC0 on Freesound: 679772 (ominouswhoosh).
            [MemoryFarmSound.HowToPlay] = new("how_to_play", .5f, 1),
            // 2026-12-03: these are made in code, and levelled to the older effects that do the same job.
            [MemoryFarmSound.HowToPlayClose] = new("sign_close", .5f, 1),
            // Up to eight pads pop out one after another, a note higher each, so all of them may ring together.
            [MemoryFarmSound.PadAppear] = new("pad_appear", .03f, FloorPlayerInput.MaxSlots),
            [MemoryFarmSound.WhoIsMissing] = new("who_missing", .5f, 1),
            [MemoryFarmSound.NoAnswer] = new("no_answer", .5f, 1),
            // Sits under the result melody.
            [MemoryFarmSound.ScoreCount] = new("score_count", 1f, 1),
            [MemoryFarmSound.LogoIn] = new("logo_in", .5f, 1),
            [MemoryFarmSound.LogoOut] = new("logo_out", .5f, 1),
        };

        [Tooltip("Master level of every sound effect. The files are already balanced against the music at 1.")]
        [SerializeField, Range(0f, 2f)] float volume = 1f;

        readonly Dictionary<MemoryFarmSound, AudioClip> clips = new();
        readonly Dictionary<MemoryFarmSound, float> lastPlayed = new();
        readonly AudioSource[] voices = new AudioSource[VoiceCount];
        readonly MemoryFarmSound[] voiceSound = new MemoryFarmSound[VoiceCount];
        // Seconds of fade left on each choked voice; 0 = not fading.
        readonly float[] fadeLeft = new float[VoiceCount];

        void Awake()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voices[i] = voice;
            }
        }

        // Plays a cue now, or after delay seconds. pitch scales its playback speed (1 = as recorded); startAt skips that
        // many seconds into the file. A cue played again inside its gap, or with all its allowed copies still sounding,
        // is skipped.
        public void Play(MemoryFarmSound sound, float delay = 0f, float pitch = 1f, float startAt = 0f)
        {
            if (!Cues.TryGetValue(sound, out var cue)) return;
            var clip = Clip(sound, cue);
            if (clip == null) return;

            float now = Time.unscaledTime + delay;
            if (lastPlayed.TryGetValue(sound, out float last) && Mathf.Abs(now - last) < cue.MinGap) return;
            Choke(cue.Chokes);
            if (Sounding(sound) >= cue.MaxAtOnce) return;

            var voice = FreeVoice();
            if (voice < 0) return;
            lastPlayed[sound] = now;
            voiceSound[voice] = sound;
            fadeLeft[voice] = 0f;

            var source = voices[voice];
            source.clip = clip;
            // The web launcher's effects level (FortalArenaRemote kit, ADMIN > game settings).
            source.volume = volume * Fortal.Arena.FortalArenaSettings.Sfx;
            source.pitch = pitch * (1f + Random.Range(-cue.PitchSpread, cue.PitchSpread));
            source.time = Mathf.Clamp(startAt, 0f, Mathf.Max(0f, clip.length - .01f));
            if (delay > 0f) source.PlayDelayed(delay);
            else source.Play();
        }

        // How long a cue's file is, in seconds (0 when it has none): a spoken line that follows it waits this long.
        public float Length(MemoryFarmSound sound)
        {
            if (!Cues.TryGetValue(sound, out var cue)) return 0f;
            var clip = Clip(sound, cue);
            return clip != null ? clip.length : 0f;
        }

        // Silences every effect, also the ones waiting to start (back at the menu).
        public void StopAll()
        {
            foreach (var voice in voices) voice.Stop();
            System.Array.Clear(fadeLeft, 0, fadeLeft.Length);
        }

        // Fades out the choked voices; a voice is stopped once its fade has run out.
        void Update()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                if (fadeLeft[i] <= 0f) continue;
                fadeLeft[i] -= Time.unscaledDeltaTime;
                if (fadeLeft[i] > 0f && voices[i].isPlaying) { voices[i].volume = volume * Fortal.Arena.FortalArenaSettings.Sfx * fadeLeft[i] / ChokeFadeSeconds; continue; }
                fadeLeft[i] = 0f;
                voices[i].Stop();
            }
        }

        // Fades out every voice still sounding this cue.
        public void FadeOut(MemoryFarmSound sound) => Choke(new[] { sound });

        // Starts fading out every voice still sounding one of the given cues.
        void Choke(MemoryFarmSound[] sounds)
        {
            if (sounds == null || sounds.Length == 0) return;
            for (int i = 0; i < VoiceCount; i++)
                if (voices[i].isPlaying && fadeLeft[i] <= 0f && System.Array.IndexOf(sounds, voiceSound[i]) >= 0)
                    fadeLeft[i] = ChokeFadeSeconds;
        }

        AudioClip Clip(MemoryFarmSound sound, Cue cue)
        {
            if (clips.TryGetValue(sound, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(Folder + cue.File);
            if (clip == null) Debug.LogWarning($"[MemoryFarm] No sound effect at Resources/{Folder}{cue.File}.", this);
            clips[sound] = clip;
            return clip;
        }

        int Sounding(MemoryFarmSound sound)
        {
            int count = 0;
            for (int i = 0; i < VoiceCount; i++)
                if (voices[i].isPlaying && voiceSound[i] == sound && fadeLeft[i] <= 0f) count++;
            return count;
        }

        // A voice that is not playing, or else the one closest to its end.
        int FreeVoice()
        {
            int best = -1;
            float bestLeft = float.MaxValue;
            for (int i = 0; i < VoiceCount; i++)
            {
                var voice = voices[i];
                if (!voice.isPlaying) return i;
                if (voice.clip == null) continue;
                float left = voice.clip.length - voice.time;
                if (left < bestLeft) { bestLeft = left; best = i; }
            }
            return best;
        }
    }
}
