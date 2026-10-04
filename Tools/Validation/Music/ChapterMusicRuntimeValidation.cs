// Copy into an isolated project's Assets/Editor. Uses the actual player/progress code.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChapterMusicRuntimeValidation
{
    const string Key = "RCG.MusicChecks";
    static bool started;
    static int checks;
    static double deadline;
    [InitializeOnLoadMethod] static void Resume()
    {
        if (!SessionState.GetBool(Key, false)) return;
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish("timeout"); return; }
        if (started || !EditorApplication.isPlaying) return;
        started = true;
        AudioListener.volume = 0; // Exercise playback silently on the user's machine.
        new GameObject("Listener").AddComponent<AudioListener>();
        var player = new GameObject("Music Validation").AddComponent<ChapterMusicPlayer>();
        typeof(ChapterMusicPlayer).GetField("transitionSeconds", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, .06f);
        player.StartCoroutine(Drive(Check(player)));
    }
    static IEnumerator Drive(IEnumerator body)
    {
        while (true)
        {
            bool next;
            try { next = body.MoveNext(); }
            catch (Exception error) { Finish(error.ToString()); yield break; }
            if (!next) { Finish(null); yield break; }
            yield return body.Current;
        }
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }
    static ChapterProgress Progress(int chapter, EncounterMode mode, int stage = 1)
    {
        var p = new ChapterProgress();
        typeof(ChapterProgress).GetProperty("Chapter").SetValue(p, chapter);
        typeof(ChapterProgress).GetProperty("Mode").SetValue(p, mode);
        typeof(ChapterProgress).GetProperty("Stage").SetValue(p, stage);
        return p;
    }
    static AudioSource Playing(ChapterMusicPlayer p) => p.GetComponents<AudioSource>().FirstOrDefault(s => s.isPlaying && s.volume > .54f);
    static IEnumerator Check(ChapterMusicPlayer p)
    {
        foreach (int chapter in Enumerable.Range(1,15))
        foreach (EncounterMode mode in Enum.GetValues(typeof(EncounterMode)))
        {
            string role = mode == EncounterMode.Normal ? "normal" : mode == EncounterMode.ChapterBoss ? "boss" : "promotion";
            string expected = $"ch{chapter:00}-{role}";
            Require(ChapterMusicPlayer.ResourceKey(chapter, mode) == "ChapterMusic/" + expected, expected + " mapping");
            p.ApplyChapter(Progress(chapter, mode));
            float until = Time.realtimeSinceStartup + 5;
            AudioSource source;
            while ((source = Playing(p)) == null || source.clip.name != expected)
            {
                Require(Time.realtimeSinceStartup < until, expected + " playback timeout");
                yield return null;
            }
            Require(source.loop && source.spatialBlend == 0 && source.clip.channels == 2, expected + " source settings");
            Require(source.clip.length > 40 && source.clip.loadType == AudioClipLoadType.Streaming, expected + " imported stream");
            int before = source.timeSamples;
            yield return new WaitForSecondsRealtime(.08f);
            Require(source.timeSamples > before, expected + " playhead advances");
            Require(p.GetComponents<AudioSource>().Count(s => s.isPlaying) == 1, expected + " fade releases old stream");
            if (mode == EncounterMode.Normal)
            {
                before = source.timeSamples;
                p.ApplyChapter(Progress(chapter, mode, 51));
                yield return new WaitForSecondsRealtime(.08f);
                Require(Playing(p) == source && source.timeSamples > before, "normal district transition keeps music");
            }
            Debug.Log("PASS music " + expected);
        }
        // Defeat/retreat selection and rapidly interrupted transitions must settle correctly.
        p.ApplyChapter(Progress(15, EncounterMode.ChapterBoss));
        p.ApplyChapter(Progress(15, EncounterMode.Promotion));
        p.ApplyChapter(Progress(15, EncounterMode.Normal));
        yield return new WaitForSecondsRealtime(.8f);
        Require(Playing(p)?.clip.name == "ch15-normal", "rapid transitions and return to normal");
        Time.timeScale = 0;
        p.ApplyChapter(Progress(1, EncounterMode.Promotion));
        yield return new WaitForSecondsRealtime(.8f);
        Require(Playing(p)?.clip.name == "ch01-promotion" && Playing(p).pitch == 1, "unscaled fade and pitch");
        Time.timeScale = 1;
        p.Volume = 0;
        Require(p.GetComponents<AudioSource>().All(s => s.volume == 0), "volume mute");
        p.enabled = false;
        Require(p.GetComponents<AudioSource>().All(s => !s.isPlaying && s.clip == null), "disable releases playback");
        Require(ChapterMusicPlayer.ResourceKey(0, EncounterMode.Promotion) == "ChapterMusic/ch01-normal", "tutorial fallback");
    }
    static void Finish(string error)
    {
        SessionState.SetBool(Key, false);
        EditorApplication.update -= Tick;
        string text = error == null ? $"PASS 45 clips imported and played; {checks} runtime assertions." : "FAIL " + error;
        System.IO.File.WriteAllText("music-runtime-result.txt", text);
        Debug.Log(text);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
