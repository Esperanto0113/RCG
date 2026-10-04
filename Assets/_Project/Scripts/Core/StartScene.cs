using UnityEngine;
using CleaningLoading;

// Keeps the existing full-screen Button binding while loading the gameplay scene asynchronously.
public class StartScene : MonoBehaviour
{
    [SerializeField] string nextScene = "SampleScene";
    bool loading;
    public void ChangeScene()
    {
        if (loading || CleaningSceneLoader.Active != null) return;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError(nextScene + " must be enabled in Build Profiles.", this);
            return;
        }
        var motion = FindAnyObjectByType<StartScreenMotion>();
        CanvasGroup titleGroup = null;
        if (motion != null && motion.artwork != null)
        {
            var canvas = motion.artwork.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var root = canvas.rootCanvas.gameObject;
                titleGroup = root.GetComponent<CanvasGroup>();
                if (titleGroup == null) titleGroup = root.AddComponent<CanvasGroup>();
            }
            // Let the loading transition own prompt alpha while artwork motion continues.
            motion.SetTransitioning(true);
        }
        loading = true;
        if (!CleaningSceneLoader.Load(nextScene, titleGroup, motion != null ? motion.touchPrompt : null,
            error =>
            {
                if (this == null) return;
                loading = false;
                if (motion != null) motion.SetTransitioning(false);
            }))
        {
            loading = false;
            if (motion != null) motion.SetTransitioning(false);
        }
    }
}
