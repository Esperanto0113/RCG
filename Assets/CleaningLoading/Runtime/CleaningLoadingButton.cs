using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CleaningLoading
{
    /// Assign BeginLoad to the existing start Button.onClick; remove the old direct LoadScene listener.
    public sealed class CleaningLoadingButton : MonoBehaviour
    {
        public string targetScene = "SampleScene";
        public CanvasGroup titleGroup;
        public Graphic touchPrompt;
        public UnityEvent<string> onFailure = new UnityEvent<string>();
        public void BeginLoad()
        {
            CleaningSceneLoader.Load(targetScene, titleGroup, touchPrompt, error => onFailure.Invoke(error));
        }
    }
}
