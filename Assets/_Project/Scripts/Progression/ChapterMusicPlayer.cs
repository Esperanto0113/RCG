using System.Collections;
using UnityEngine;

// Two streaming sources keep long chapter loops out of decompressed memory.
[DisallowMultipleComponent]
public sealed class ChapterMusicPlayer : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] float volume = .55f;
    [SerializeField, Min(.05f)] float transitionSeconds = 1.2f;
    readonly AudioSource[] sources = new AudioSource[2];
    readonly float[] gains = new float[2];
    int active;
    string requestedKey;
    Coroutine transition;

    public float Volume
    {
        get => volume;
        set { volume = Mathf.Clamp01(value); ApplyVolume(); }
    }

    public static string ResourceKey(int chapter, EncounterMode mode)
    {
        // Tutorial is outside the 45-track score and borrows the first field theme.
        if (chapter <= 0) return "ChapterMusic/ch01-normal";
        string role = mode == EncounterMode.ChapterBoss ? "boss" :
            mode == EncounterMode.Promotion ? "promotion" : "normal";
        return $"ChapterMusic/ch{Mathf.Clamp(chapter, 1, 15):00}-{role}";
    }

    void Awake()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].loop = true;
            sources[i].spatialBlend = 0;
            sources[i].volume = 0;
            sources[i].priority = 64;
        }
    }

    public void ApplyChapter(ChapterProgress progress)
    {
        string key = ResourceKey(progress.Chapter, progress.Mode);
        if (requestedKey == key) return;
        if (transition != null) StopCoroutine(transition);
        requestedKey = key;
        transition = StartCoroutine(ChangeTrack(key));
    }

    IEnumerator ChangeTrack(string key)
    {
        var request = Resources.LoadAsync<AudioClip>(key);
        yield return request;
        var clip = request.asset as AudioClip;
        if (clip == null)
        {
            Debug.LogWarning($"[ChapterMusic] Missing clip: {key}", this);
            requestedKey = null;
            transition = null;
            yield break;
        }
        // Preserve whichever source is louder if navigation interrupts a fade.
        int outgoing = gains[0] >= gains[1] ? 0 : 1;
        active = 1 - outgoing;
        Release(active);
        sources[active].clip = clip;
        sources[active].Play();
        float from = gains[outgoing];
        for (float elapsed = 0; elapsed < transitionSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.05f, transitionSeconds));
            gains[outgoing] = from * Mathf.Cos(t * Mathf.PI * .5f);
            gains[active] = Mathf.Sin(t * Mathf.PI * .5f);
            ApplyVolume();
            yield return null;
        }
        Release(outgoing);
        gains[active] = 1;
        ApplyVolume();
        transition = null;
    }

    void ApplyVolume()
    {
        for (int i = 0; i < sources.Length; i++)
            if (sources[i] != null) sources[i].volume = gains[i] * volume;
    }

    void Release(int index)
    {
        if (sources[index] == null) return;
        var clip = sources[index].clip;
        sources[index].Stop();
        sources[index].clip = null;
        gains[index] = 0;
        if (clip != null && sources[1-index].clip != clip) Resources.UnloadAsset(clip);
    }

    void OnDisable()
    {
        if (transition != null) StopCoroutine(transition);
        transition = null;
        requestedKey = null;
        Release(0);
        Release(1);
    }

    void OnEnable()
    {
        var stage = GetComponent<StageManager>();
        if (stage != null) ApplyChapter(stage.Progress);
    }
}
