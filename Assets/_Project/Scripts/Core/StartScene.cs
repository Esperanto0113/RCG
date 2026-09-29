using UnityEngine;
using UnityEngine.SceneManagement;

// The start screen's full-screen touch target opens the existing gameplay scene.
public class StartScene : MonoBehaviour
{
    bool loading;
    public void ChangeScene()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded("SampleScene"))
        {
            Debug.LogError("SampleScene must be enabled in Build Profiles.", this);
            return;
        }
        loading = true;
        SceneManager.LoadScene("SampleScene");
    }
}
