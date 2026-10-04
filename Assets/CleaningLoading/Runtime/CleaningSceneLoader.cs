using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CleaningLoading
{
    /// Persistent overlay; scene progress is engine-reported, never a timer.
    public sealed class CleaningSceneLoader : MonoBehaviour
    {
        public static CleaningSceneLoader Active { get; private set; }
        public CleaningLoadingView View { get; private set; }
        public float ActualProgress { get; private set; }
        public bool HasCompleted { get; private set; }
        public string Failure { get; private set; }
        public bool IsExternal { get; private set; }
        public float CompletionHold = .5f;
        public float ProgressUnitsPerSecond = 1.5f;
        AsyncOperation operation;
        string requestedScene;
        float shown;
        bool finishRequested, running;
        CanvasGroup title;
        Graphic prompt;
        float oldTitleAlpha;
        Color oldPromptColor;
        Action<string> errorCallback;

        public static bool Load(string sceneName, CanvasGroup title = null, Graphic prompt = null, Action<string> onError = null)
        {
            if (Active != null) return false;
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                string error = "씬을 찾을 수 없습니다. Build Profiles의 Scene List에 등록하세요: " + sceneName;
                Debug.LogWarning(error); onError?.Invoke(error); return false;
            }
            var loader = Create();
            if (loader == null) { onError?.Invoke("로딩 리소스를 확인하세요."); return false; }
            loader.requestedScene = sceneName;
            loader.title = title; loader.prompt = prompt; loader.errorCallback = onError;
            loader.oldTitleAlpha = title != null ? title.alpha : 1;
            loader.oldPromptColor = prompt != null ? prompt.color : Color.white;
            loader.StartCoroutine(loader.LoadRoutine(sceneName));
            return true;
        }
        /// For an existing Addressables/network pipeline: caller reports actual progress and completion.
        public static CleaningSceneLoader BeginExternal()
        {
            if (Active != null) return null;
            var loader = Create();
            if (loader == null) return null;
            loader.EnsureInput();
            loader.IsExternal = true;
            loader.StartCoroutine(loader.ExternalRoutine());
            return loader;
        }
        static CleaningSceneLoader Create()
        {
            var go = new GameObject("Cleaning Loading Overlay", typeof(RectTransform));
            var loader = go.AddComponent<CleaningSceneLoader>();
            Active = loader;
            DontDestroyOnLoad(go);
            try
            {
                loader.View = go.AddComponent<CleaningLoadingView>();
                loader.View.Build(); loader.View.Group.alpha = 0;
                loader.running = true;
                return loader;
            }
            catch (Exception e)
            {
                Debug.LogException(e); Active = null; Destroy(go); return null;
            }
        }
        public void ReportProgress(float progress)
        {
            if (!IsExternal || finishRequested || !string.IsNullOrEmpty(Failure)) return;
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;
            // Reporting 1 is not completion; explicit CompleteExternal is required after real work.
            ActualProgress = Mathf.Max(ActualProgress, Mathf.Clamp(progress, 0, .99f));
        }
        public void CompleteExternal()
        {
            if (!IsExternal || !string.IsNullOrEmpty(Failure)) return;
            finishRequested = true;
        }
        public void FailExternal(string message)
        {
            if (!IsExternal || HasCompleted) return;
            SetFailure(string.IsNullOrEmpty(message) ? "로딩에 실패했습니다." : message);
        }
        public void DismissFailure()
        {
            if (string.IsNullOrEmpty(Failure)) return;
            Destroy(gameObject);
        }
        IEnumerator LoadRoutine(string sceneName)
        {
            // Show touch feedback using the actual title UI, then enable the loading overlay.
            if (prompt != null)
            {
                float alpha = prompt.color.a;
                for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
                {
                    var c = prompt.color; c.a = Mathf.Lerp(alpha, 0, Smooth(t / .3f)); prompt.color = c;
                    yield return null;
                }
                var clear = prompt.color; clear.a = 0; prompt.color = clear;
            }
            if (title != null)
                yield return Fade(title, oldTitleAlpha, 0, .2f);
            // Render overlay at least once before starting engine scene loading.
            yield return Fade(View.Group, 0, 1, .2f);
            yield return null;
            Exception startError = null;
            try { operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single); }
            catch (Exception e) { startError = e; }
            if (startError != null || operation == null)
            {
                RestoreTitle();
                errorCallback?.Invoke(startError != null ? startError.Message : "씬 로딩을 시작하지 못했습니다.");
                Destroy(gameObject); yield break;
            }
            operation.allowSceneActivation = false;
            while (operation.progress < .9f)
            {
                // Reserve 5% for activation/startup: never announce 100 before isDone and readiness.
                ActualProgress = Mathf.Max(ActualProgress, Mathf.Clamp01(operation.progress / .9f) * .95f);
                yield return null;
            }
            ActualProgress = .95f;
            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            // Give Start() initializers one frame before checking optional readiness gates.
            yield return null;
            EnsureInput();
            var ready = new List<ICleaningSceneReady>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(false))
                    if (behaviour != null && behaviour.isActiveAndEnabled && behaviour is ICleaningSceneReady gate)
                        ready.Add(gate);
            while (true)
            {
                bool all = true;
                float total = 0;
                foreach (var gate in ready)
                {
                    bool done; float progress; string error;
                    try
                    {
                        if (gate is UnityEngine.Object obj && obj == null) throw new InvalidOperationException("초기화 컴포넌트가 완료 전에 제거되었습니다.");
                        done = gate.IsReady; progress = gate.Progress; error = gate.Error;
                    }
                    catch (Exception e) { SetFailure(e.Message); yield break; }
                    if (!string.IsNullOrEmpty(error)) { SetFailure(error); yield break; }
                    all &= done;
                    total += done ? 1 : (float.IsNaN(progress) || float.IsInfinity(progress) ? 0 : Mathf.Clamp01(progress));
                }
                if (all) break;
                ActualProgress = Mathf.Max(ActualProgress, .95f + .04f * total / Mathf.Max(1, ready.Count));
                yield return null;
            }
            yield return Finish();
        }
        IEnumerator ExternalRoutine()
        {
            yield return Fade(View.Group, 0, 1, .2f);
            while (!finishRequested && string.IsNullOrEmpty(Failure)) yield return null;
            if (!string.IsNullOrEmpty(Failure)) yield break;
            yield return Finish();
        }
        IEnumerator Finish()
        {
            ActualProgress = 1;
            while (shown < .99999f) yield return null;
            HasCompleted = true;
            View.SetProgress(1, true);
            yield return new WaitForSecondsRealtime(Mathf.Max(0, CompletionHold));
            yield return Fade(View.Group, 1, 0, .25f);
            running = false;
            Destroy(gameObject);
        }
        void Update()
        {
            if (!running || View == null || HasCompleted || !string.IsNullOrEmpty(Failure)) return;
            shown = Mathf.MoveTowards(shown, ActualProgress, Mathf.Max(.01f, ProgressUnitsPerSecond) * Time.unscaledDeltaTime);
            View.SetProgress(shown, false);
        }
        void SetFailure(string message)
        {
            Failure = message;
            View.ShowFailure(message, IsExternal ? (Action)null : Retry);
            Debug.LogWarning("Cleaning loading: " + message);
            // Keep the overlay visible; the game must not be exposed as ready on an initialization error.
            errorCallback?.Invoke(message);
        }
        void EnsureInput()
        {
            if (EventSystem.current != null) return;
            var input = new GameObject("Loading EventSystem", typeof(EventSystem));
            input.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
            input.AddComponent<InputSystemUIInputModule>();
#else
            input.AddComponent<StandaloneInputModule>();
#endif
        }
        public void Retry()
        {
            if (IsExternal || string.IsNullOrEmpty(Failure) || string.IsNullOrEmpty(requestedScene)) return;
            var scene=requestedScene;
            if (Active==this) Active=null;
            Destroy(gameObject);
            Load(scene);
        }
        void RestoreTitle()
        {
            if (title != null) title.alpha = oldTitleAlpha;
            if (prompt != null) prompt.color = oldPromptColor;
        }
        static float Smooth(float t) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01(t)); }
        static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (group == null) yield break;
                group.alpha = Mathf.Lerp(from, to, Smooth(t / duration));
                yield return null;
            }
            if (group != null) group.alpha = to;
        }
        void OnDestroy()
        {
            // Never leave Unity's asynchronous-operation queue held at 0.9 if this overlay is destroyed.
            if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
            if (Active == this) Active = null;
        }
    }
}
