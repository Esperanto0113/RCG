using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CleaningLoading;

// Integration check for this game's real GameStart -> SampleScene flow.
[InitializeOnLoad]
public static class CleaningLoadingIntegrationCheck
{
    const string Key="RCG.CheckLoadingIntegration";
    static int phase;
    static double start,phaseStart;
    static CleaningSceneLoader loader;
    static StartScreenMotion motion;
    static bool sawFade,sawComplete,sawOverlay;
    static float last;
    static string selectedTip;
    static bool previousBackground;
    static readonly List<string> errors=new List<string>();
    static string ResultPath=>Path.GetFullPath("Library/CleaningLoadingIntegration.json");
    static CleaningLoadingIntegrationCheck()
    {
        if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
    }
    [MenuItem("RCG/Validate Loading Integration")]
    public static void Run()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode first.");return;}
        if(SceneManager.GetActiveScene().name!="GameStart"){Debug.LogWarning("Open GameStart first. No scene will be changed by this command.");return;}
        phase=0;start=0;sawFade=sawComplete=sawOverlay=false;last=0;errors.Clear();
        SessionState.SetBool(Key,true);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
        EditorApplication.isPlaying=true;
    }
    [MenuItem("RCG/Preview Random Loading Tip (Play Mode)")]
    static void PreviewTip()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
        var previous = CleaningSceneLoader.Active;
        if (previous != null) { Debug.LogWarning("A loader is already active. Wait for it to close."); return; }
        var preview = CleaningSceneLoader.BeginExternal();
        if (preview == null) return;
        preview.ReportProgress(.5f);
        EditorApplication.delayCall += () => ClosePreviewAfterDelay(preview, EditorApplication.timeSinceStartup + 12);
    }
    static void ClosePreviewAfterDelay(CleaningSceneLoader preview, double until)
    {
        if (preview == null) return;
        if (EditorApplication.timeSinceStartup >= until) { preview.CompleteExternal(); return; }
        EditorApplication.delayCall += () => ClosePreviewAfterDelay(preview, until);
    }
    static void Log(string message,string stack,LogType type)
    {
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);
    }
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        if(start==0)
        {
            start=phaseStart=EditorApplication.timeSinceStartup;
            previousBackground=Application.runInBackground;
            Application.runInBackground=true; // Keep runtime frames advancing while inspecting the editor from another app.
        }
        try
        {
            Require(EditorApplication.timeSinceStartup-start<35,"Integration check timed out");
            if(phase==0)
            {
                if(EditorApplication.timeSinceStartup-phaseStart<1)return;
                motion=UnityEngine.Object.FindAnyObjectByType<StartScreenMotion>();
                Require(motion!=null&&motion.touchPrompt!=null,"Start motion/prompt not found");
                Button startButton=null;
                foreach(var button in UnityEngine.Object.FindObjectsByType<Button>())
                    for(int i=0;i<button.onClick.GetPersistentEventCount();i++)
                        if(button.onClick.GetPersistentMethodName(i)=="ChangeScene")startButton=button;
                Require(startButton!=null,"Existing start button binding lost");
                startButton.onClick.Invoke();loader=CleaningSceneLoader.Active;
                Require(loader!=null,"Button did not start loading");
                selectedTip=loader.View.Tip;
                Require(!string.IsNullOrWhiteSpace(selectedTip),"Loading TIP is empty");
                startButton.onClick.Invoke();Require(CleaningSceneLoader.Active==loader,"Repeated button created another loader");
                phase=1;phaseStart=EditorApplication.timeSinceStartup;return;
            }
            if(loader!=null)
            {
                Require(loader.View.Tip==selectedTip,"TIP changed during the same load");
                if(motion!=null&&motion.touchPrompt.color.a<.05f)sawFade=true;
                if(loader.View.Group.alpha>.9f)sawOverlay=true;
                Require(loader.View.Progress+.0001f>=last,"Progress regressed");last=loader.View.Progress;
                Require(loader.View.Progress<=loader.ActualProgress+.0001f,"Display overtook actual progress");
                if(loader.HasCompleted)
                {
                    sawComplete=true;
                    Require(SceneManager.GetActiveScene().name=="SampleScene","100% before SampleScene activated");
                    Require(UnityEngine.Object.FindAnyObjectByType<PlayerStats>()!=null,"Gameplay player missing");
                    Require(UnityEngine.Object.FindAnyObjectByType<StageManager>()!=null,"Gameplay stage manager missing");
                }
            }
            if(CleaningSceneLoader.Active!=null)return;
            Require(sawFade&&sawOverlay&&sawComplete,"Transition phases missing");
            Require(SceneManager.GetActiveScene().name=="SampleScene","Wrong final scene");
            Require(errors.Count==0,"Runtime errors: "+string.Join(" | ",errors));
            Finish(true,"Existing Button -> prompt fade -> cleaning loader -> 100% -> actual SampleScene. Player and StageManager present. Duplicate click blocked. Random TIP present and stable. No runtime errors.");
        }
        catch(Exception e){Finish(false,e.Message);}
    }
    [Serializable] class Result{public bool passed;public string message;public string unityVersion;public string scene;public string[] runtimeErrors;}
    static void Finish(bool ok,string message)
    {
        Application.runInBackground=previousBackground;
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        File.WriteAllText(ResultPath,JsonUtility.ToJson(new Result{passed=ok,message=message,unityVersion=Application.unityVersion,scene=SceneManager.GetActiveScene().name,runtimeErrors=errors.ToArray()},true));
        if(ok)Debug.Log("RCG_LOADING_INTEGRATION_PASS: "+message);else Debug.LogError("RCG_LOADING_INTEGRATION_FAIL: "+message);
        // Stay in play for visual inspection; stopping Play restores the user's original scene.
    }
}
