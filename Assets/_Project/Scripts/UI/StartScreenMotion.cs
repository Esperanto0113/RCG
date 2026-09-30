using UnityEngine;
using UnityEngine.UI;

// Animates the supplied title artwork without changing the gameplay scene.
[DisallowMultipleComponent]
public sealed class StartScreenMotion : MonoBehaviour
{
    public RawImage artwork;
    public Text touchPrompt;
    [Range(0, 1.5f)] public float breathing = 1, hair = 1, creatures = 1, cleaning = 1, blinking = 1;
    [Range(.1f, 2f)] public float speed = 1;
    Material runtimeMaterial;
    Material originalMaterial;
    float elapsed;
    bool transitioning;

    public void SetTransitioning(bool value) => transitioning = value;
    static readonly int Phase = Shader.PropertyToID("_Phase");
    static readonly int Strength = Shader.PropertyToID("_Strength");
    static readonly int Mop = Shader.PropertyToID("_Mop");
    static readonly int Blink = Shader.PropertyToID("_Blink");

    void Awake()
    {
        if (!artwork || !touchPrompt || !artwork.material)
        {
            Debug.LogError("Start screen artwork, prompt or material is missing.", this);
            enabled = false;
            return;
        }
        originalMaterial = artwork.material;
        runtimeMaterial = new Material(originalMaterial);
        artwork.material = runtimeMaterial;
#if UNITY_ANDROID || UNITY_IOS
        Screen.orientation = ScreenOrientation.Portrait;
#endif
        ApplyTime(0);
    }
    void Update()
    {
        elapsed = (elapsed + Time.unscaledDeltaTime * speed) % 6f;
        ApplyTime(elapsed);
    }
    public void ApplyTime(float seconds)
    {
        if (!runtimeMaterial) return;
        float t = Mathf.Repeat(seconds, 6f), phase = t * Mathf.PI / 3f;
        runtimeMaterial.SetFloat(Phase, phase);
        runtimeMaterial.SetVector(Strength, new Vector4(breathing, hair, creatures, 0));
        runtimeMaterial.SetFloat(Mop, cleaning);
        runtimeMaterial.SetFloat(Blink, Mathf.Clamp01((Pulse(t, 1.8f) + Pulse(t, 4.6f)) * blinking));
        if (!transitioning)
        {
            Color color = touchPrompt.color;
            color.a = 1 - .55f * (.5f - .5f * Mathf.Cos(phase * 2));
            touchPrompt.color = color;
        }
    }
    static float Pulse(float time, float center) => Mathf.Exp(-Mathf.Pow((time - center) / .105f, 4));
    void OnDestroy()
    {
        if (artwork) artwork.material = originalMaterial;
        if (runtimeMaterial) Destroy(runtimeMaterial);
    }
}
