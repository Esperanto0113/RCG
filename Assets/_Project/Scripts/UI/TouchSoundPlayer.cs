using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// One persistent player covers scene-authored and dynamically created UI alike.
[DefaultExecutionOrder(-100)]
public sealed class TouchSoundPlayer : MonoBehaviour
{
    const int SampleRate = 44100;
    const int VoiceCount = 4;
    static TouchSoundPlayer instance;
    readonly AudioSource[] voices = new AudioSource[VoiceCount];
    readonly List<RaycastResult> hits = new List<RaycastResult>();
    AudioClip screenPop;
    AudioClip buttonPop;
    EventSystem pointerSystem;
    PointerEventData pointer;
    int nextVoice;
    int variation;
    int lastSoundFrame = -1;
    TouchFeedbackGraphic touchFeedback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance == null)
            new GameObject("Touch sounds").AddComponent<TouchSoundPlayer>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        var overlay = new GameObject("Touch feedback", typeof(RectTransform), typeof(Canvas));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        var visual = new GameObject("Pixel dust", typeof(RectTransform));
        visual.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)visual.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        touchFeedback = visual.AddComponent<TouchFeedbackGraphic>();
        touchFeedback.raycastTarget = false;
        screenPop = CreatePop("Screen — ppyok", false);
        buttonPop = CreatePop("Button — ppyong", true);
        for (int i = 0; i < voices.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = .32f;
            source.priority = 80;
            voices[i] = source;
        }
    }

    void Update()
    {
        if (!Application.isFocused) return;
#if ENABLE_INPUT_SYSTEM
        bool touching = false;
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                touching |= touch.press.isPressed || touch.press.wasReleasedThisFrame;
                if (touch.press.wasPressedThisFrame)
                {
                    PlayAt(touch.position.ReadValue());
                    touching = true;
                }
            }
        }
        if (!touching && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            PlayAt(Mouse.current.position.ReadValue());
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            foreach (var touch in Input.touches)
                if (touch.phase == TouchPhase.Began)
                {
                    PlayAt(touch.position);
                }
        }
        else if (Input.GetMouseButtonDown(0)) PlayAt(Input.mousePosition);
#endif
    }

    void PlayAt(Vector2 position)
    {
        touchFeedback.Show(position);
        // Every finger gets a dust puff, but simultaneous touches share one sound.
        if (lastSoundFrame == Time.frameCount) return;
        lastSoundFrame = Time.frameCount;
        bool control = false;
        var system = EventSystem.current;
        if (system != null)
        {
            if (pointerSystem != system || pointer == null)
            {
                pointerSystem = system;
                pointer = new PointerEventData(system);
            }
            pointer.Reset();
            pointer.position = position;
            hits.Clear();
            system.RaycastAll(pointer, hits);
            // Only consider the topmost surface, never controls behind a popup.
            if (hits.Count > 0)
            {
                var selectable = hits[0].gameObject.GetComponentInParent<Selectable>();
                if (selectable != null)
                {
                    if (!selectable.IsActive() || !selectable.IsInteractable()) return;
                    control = true;
                }
            }
            hits.Clear();
        }
        var source = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        source.Stop();
        source.clip = control ? buttonPop : screenPop;
        // Small deterministic changes keep repeated taps lively without using gameplay RNG.
        source.pitch = 1f + ((variation++ % 3) - 1) * .035f;
        source.Play();
    }

    static AudioClip CreatePop(string name, bool button)
    {
        float duration = button ? .115f : .075f;
        var samples = new float[Mathf.CeilToInt(SampleRate * duration)];
        double phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / SampleRate;
            float progress = time / duration;
            // A rounded falling bubble; buttons add a brief upward chirp at the start.
            float frequency = button
                ? 620f + 480f * Mathf.Exp(-time * 32f) + 340f * Mathf.Sin(Mathf.Min(1f, time / .028f) * Mathf.PI)
                : 380f + 680f * Mathf.Exp(-time * 65f);
            phase += 2.0 * System.Math.PI * frequency / SampleRate;
            float attack = Mathf.Min(1f, time / .003f);
            float release = Mathf.Clamp01((duration - time) / .014f);
            float envelope = attack * release * Mathf.Exp(-progress * 4.5f);
            float tone = (float)(System.Math.Sin(phase) + .16 * System.Math.Sin(phase * 2));
            samples[i] = tone * envelope * .7f;
        }
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        foreach (var source in voices)
            if (source != null) source.Stop();
        if (screenPop != null) Destroy(screenPop);
        if (buttonPop != null) Destroy(buttonPop);
    }
}
