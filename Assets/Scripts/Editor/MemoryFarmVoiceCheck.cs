using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Deepspace;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 2026-12-08: checks Thomas's voice (MemoryFarmVoice) in Play mode without anyone on the floor.
// Write an empty Library/MemoryFarmVoiceCheck.request -> Library/MemoryFarmVoiceCheck/report.txt (ends with PASS or FAIL).
// It enters Play mode in the open scene and leaves it again; it refuses to run when the scene has unsaved changes.
[InitializeOnLoad]
public static class MemoryFarmVoiceCheck
{
    const string Request = "Library/MemoryFarmVoiceCheck.request", Output = "Library/MemoryFarmVoiceCheck", Key = "MemoryFarmVoiceCheck";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly string[] Keys =
    {
        "mf_s00", "mf_s01", "mf_s02", "mf_s03", "mf_s04", "mf_q01a", "mf_q01b", "mf_q01c", "mf_n01", "mf_n02", "mf_n03",
        "mf_w01a", "mf_w01b", "mf_w02a", "mf_w02b", "mf_w03a", "mf_w03b", "mf_w04", "mf_w05", "mf_w06",
        "mf_g01", "mf_g02", "mf_g03", "mf_g04", "mf_g05", "mf_x01", "mf_x02", "mf_x03", "mf_r01", "mf_r02", "mf_r03",
    };

    static IEnumerator routine;
    static StringBuilder report;
    static bool failed;

    static MemoryFarmVoiceCheck() { EditorApplication.update += Poll; }

    static void Poll()
    {
        int stage = SessionState.GetInt(Key, 0);
        if (stage == 0)
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            Directory.CreateDirectory(Output);
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                File.WriteAllText(Output + "/report.txt", "The open scene has unsaved changes: save it first.\nFAIL\n");
                return;
            }
            File.WriteAllText(Output + "/report.txt", "RUNNING\n");
            SessionState.SetInt(Key, 1);
            EditorApplication.isPlaying = true;
            return;
        }
        if (stage == 1 && !EditorApplication.isPlayingOrWillChangePlaymode) { SessionState.SetInt(Key, 0); routine = null; return; }
        if (!EditorApplication.isPlaying) return;
        if (routine == null) { report = new StringBuilder(); failed = false; routine = Run(); }
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { report.AppendLine("  EXCEPTION " + e); failed = true; more = false; }
        if (more) return;
        report.AppendLine(failed ? "FAIL" : "PASS");
        File.WriteAllText(Output + "/report.txt", report.ToString());
        routine = null;
        SessionState.SetInt(Key, 0);
        EditorApplication.isPlaying = false;
    }

    static void Check(bool ok, string what) { report.AppendLine((ok ? "  ok   " : "  BAD  ") + what); if (!ok) failed = true; }
    static IEnumerable Wait(float seconds) { for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) yield return null; }
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Any).Invoke(o, a);
    static object Get(object o, string n) => o.GetType().GetField(n, Any).GetValue(o);

    static IEnumerator Run()
    {
        report.AppendLine("Memory Farm voice  " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        foreach (var _ in Wait(1f)) yield return null;
        var game = Object.FindFirstObjectByType<MemoryFarmGameManager>();
        Check(game != null, "the game manager is in the scene");
        if (game == null) yield break;
        var voice = game.Voice;
        Check(voice != null, "Thomas's voice is installed");
        if (voice == null) yield break;

        // every line has its two files
        int found = 0;
        foreach (string key in Keys)
            foreach (bool thai in new[] { true, false })
            {
                var clip = voice.Clip(key, thai);
                if (clip != null) found++;
                else Check(false, $"voice file {key} {(thai ? "th" : "en")} is missing");
            }
        Check(found == Keys.Length * 2, $"{found} of {Keys.Length * 2} voice files load");

        // the menu: the welcome, in the language in use, with the music stepped back
        for (float until = Time.realtimeSinceStartup + 8; voice.Speaking == null && Time.realtimeSinceStartup < until;) yield return null;
        string wanted = TutorialLanguage.Thai ? "mf_s00_th" : "mf_s00_en";
        Check(voice.Speaking == "mf_s00" && voice.LastClip != null && voice.LastClip.name == wanted, $"menu: the welcome is spoken ({voice.Speaking}, file {(voice.LastClip != null ? voice.LastClip.name : "none")})");
        var source = voice.Source;
        Check(source != null && source.isPlaying && source.gameObject != game.gameObject, "he speaks through an AudioSource on an object of his own");
        foreach (var _ in Wait(.6f)) yield return null;
        var music = (MemoryFarmMusic)Get(game, "music");
        float duck = music != null ? (float)Get(music, "duck") : -1f;
        Check(music == null || duck < .7f, $"music stepped back while he speaks (gain {duck:0.00})");

        // one line at a time: Skip is dropped, Queue waits, Cut takes over
        voice.StopAll();
        voice.Say("mf_w01a");
        yield return null; yield return null;
        voice.Say("mf_w05", MemoryFarmVoice.When.Skip);
        Check(voice.Speaking == "mf_w01a" && !voice.Has("mf_w05"), "busy: a Skip line is dropped");
        voice.Say("mf_w06");
        Check(voice.Speaking == "mf_w01a" && voice.Has("mf_w06"), "busy: a Queue line waits");
        for (float until = Time.realtimeSinceStartup + 6; voice.Speaking != "mf_w06" && Time.realtimeSinceStartup < until;) yield return null;
        Check(voice.Speaking == "mf_w06", $"the waiting line follows when the first has ended ({voice.Speaking})");
        voice.Say("mf_g05", MemoryFarmVoice.When.Cut);
        yield return null; yield return null;
        Check(voice.Speaking == "mf_g05", $"a Cut line takes over at once ({voice.Speaking})");

        // the reveal picks its line from the outcome
        voice.StopAll();
        Call(game, "VoiceOnNewGame");
        Call(game, "VoiceOnGrading", 3, 3, false);
        Check(voice.Has("mf_w01a") || voice.Has("mf_w01b"), "everyone right -> W-01");
        Call(game, "VoiceOnGrading", 3, 1, true);
        Check(voice.Has("mf_w02a") || voice.Has("mf_w02b"), "some right -> W-02");
        Call(game, "VoiceOnGrading", 3, 0, true);
        Check(voice.Has("mf_w03a") || voice.Has("mf_w03b"), "nobody right -> W-03");
        Call(game, "VoiceOnGrading", 3, 0, false);
        Check(voice.Has("mf_w04"), "nobody stood on an answer, first time -> W-04");
        Call(game, "VoiceOnGrading", 3, 0, false);
        Check(!voice.Has("mf_w04") && (voice.Has("mf_w03a") || voice.Has("mf_w03b")), "nobody stood on an answer again -> W-03, W-04 only once");

        // the first question explains how to answer, the later ones only announce
        Call(game, "VoiceOnQuestion");
        Check(voice.Has("mf_s04"), "first question -> S-04");
        Call(game, "VoiceOnQuestion");
        Check(voice.Has("mf_q01a") || voice.Has("mf_q01b") || voice.Has("mf_q01c"), "later questions -> Q-01");

        // back at the menu state: silence
        voice.StopAll();
        yield return null;
        Check(!voice.Busy && !source.isPlaying, "StopAll: silent, nothing waiting");
    }
}
