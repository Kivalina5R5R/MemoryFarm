using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepspace
{
    // Thomas, the farm's host (Voice_Guide_MemoryFarm_Thomas.md, 2026-12-08): one spoken line at a time, as flat 2D
    // sound over the music and the effects. The files live in Resources/MemoryFarmVoice/Thai|English as <key>_th / <key>_en
    // (31 clips in each language); the language is read when a line starts.
    //   * Lines never overlap. A new line waits its turn (Queue), is dropped when he is busy (Skip), or takes over (Cut).
    //   * The music steps back for as long as he speaks.
    //   * The game asks Busy to hold its own pace: the 3-2-1 and the farmers wait until he has finished, so nothing is
    //     ever said while the players are memorising the parade.
    public sealed class MemoryFarmVoice : MonoBehaviour
    {
        public enum When { Queue, Skip, Cut }

        const string Folder = "MemoryFarmVoice/";
        // A breath after each line before the next may start (and before the game moves on).
        const float Tail = .25f;
        // Lines waiting at most; a line that would wait behind more is dropped, late advice is worse than none.
        const int MostWaiting = 3;

        struct Line { public string Key; public float ReadyAt; }

        /// <summary>Level of the voice: 1 = the file as it is; above 1 the samples are made louder (MemoryFarmVoiceGain).</summary>
        public Func<float> Level;
        public MemoryFarmMusic Music;

        AudioSource source;
        MemoryFarmVoiceGain gain;
        readonly List<Line> waiting = new();
        readonly Dictionary<string, AudioClip> clips = new();
        float speakingUntil;

        /// <summary>The key being spoken now, or null.</summary>
        public string Speaking { get; private set; }
        /// <summary>True while he speaks or has a line waiting.</summary>
        public bool Busy => Speaking != null || waiting.Count > 0;
        /// <summary>His own AudioSource (tests).</summary>
        public AudioSource Source => source;
        /// <summary>The clip that started last (tests).</summary>
        public AudioClip LastClip { get; private set; }

        /// <summary>True while this line is being spoken or is still waiting.</summary>
        public bool Has(string key)
        {
            if (Speaking == key) return true;
            foreach (var line in waiting) if (line.Key == key) return true;
            return false;
        }

        void Awake()
        {
            // An object of his own: the game manager's object also carries the music's and the effects' AudioSources, and
            // a filter (MemoryFarmVoiceGain) works on every AudioSource of the object it sits on.
            var speaker = new GameObject("Thomas Voice");
            speaker.transform.SetParent(transform, false);
            source = speaker.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            gain = speaker.AddComponent<MemoryFarmVoiceGain>();
        }

        /// <summary>Says a line, delay seconds from now at the earliest.</summary>
        public void Say(string key, When when = When.Queue, float delay = 0f)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (when == When.Skip && Busy) return;
            if (when == When.Cut) StopAll();
            if (waiting.Count >= MostWaiting) return;
            waiting.Add(new Line { Key = key, ReadyAt = Time.unscaledTime + Mathf.Max(0f, delay) });
        }

        /// <summary>Silence now, and nothing waiting (menu, new game, a line that must be heard at once).</summary>
        public void StopAll()
        {
            waiting.Clear();
            if (source != null) source.Stop();
            Speaking = null;
            speakingUntil = 0f;
        }

        public AudioClip Clip(string key, bool thai)
        {
            string path = Folder + (thai ? "Thai/" : "English/") + key + (thai ? "_th" : "_en");
            if (clips.TryGetValue(path, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[MemoryFarm] No voice line at Resources/{path}.", this);
            clips[path] = clip;
            return clip;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            if (Speaking != null)
            {
                ApplyLevel();
                if (Music != null) Music.Duck(.3f);
                if (now < speakingUntil) return;
                Speaking = null;
            }
            if (waiting.Count == 0 || now < waiting[0].ReadyAt) return;

            var line = waiting[0];
            waiting.RemoveAt(0);
            var clip = Clip(line.Key, TutorialLanguage.Thai);
            if (clip == null) return;
            Speaking = line.Key;
            LastClip = clip;
            speakingUntil = now + clip.length + Tail;
            source.clip = clip;
            ApplyLevel();
            source.Play();
            if (Music != null) Music.Duck(.3f);
        }

        // The AudioSource carries up to 1, the gain filter the rest.
        void ApplyLevel()
        {
            float level = Mathf.Max(0f, Level != null ? Level() : 1f);
            source.volume = Mathf.Min(1f, level);
            gain.Gain = Mathf.Max(1f, level);
        }
    }

    // Makes the voice louder than its file: an AudioSource's volume stops at 1. Sits beside the voice's AudioSource and
    // multiplies its samples; above about 70% of full scale the peaks are rounded off instead of cut, so they do not crackle.
    public sealed class MemoryFarmVoiceGain : MonoBehaviour
    {
        public volatile float Gain = 1f;
        const float Knee = .7f;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = Gain;
            if (gain <= 1.001f) return;
            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i] * gain, a = v < 0f ? -v : v;
                if (a > Knee) { a = Knee + (1f - Knee) * (float)Math.Tanh((a - Knee) / (1f - Knee)); v = v < 0f ? -a : a; }
                data[i] = v;
            }
        }
    }
}
