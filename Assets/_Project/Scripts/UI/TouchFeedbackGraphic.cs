using UnityEngine;
using UnityEngine.UI;

// A single non-interactive mesh: no textures, coroutines or per-tap GameObjects.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TouchFeedbackGraphic : MaskableGraphic
{
    const int Capacity = 12;
    const float Lifetime = .7f;
    const int ParticleCount = 12;
    struct DustBurst
    {
        public Vector2 viewport;
        public float started;
        public bool active;
    }
    readonly DustBurst[] bursts = new DustBurst[Capacity];
    int next;
    bool animating;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        maskable = false;
    }

    public void Show(Vector2 screenPosition)
    {
        bursts[next] = new DustBurst
        {
            viewport = new Vector2(screenPosition.x / Mathf.Max(1, Screen.width),
                screenPosition.y / Mathf.Max(1, Screen.height)),
            started = Time.unscaledTime,
            active = true
        };
        next = (next + 1) % Capacity;
        animating = true;
        SetVerticesDirty();
    }

    void Update()
    {
        if (!animating) return;
        animating = false;
        for (int i = 0; i < Capacity; i++)
        {
            if (bursts[i].active && Time.unscaledTime - bursts[i].started >= Lifetime)
                bursts[i].active = false;
            animating |= bursts[i].active;
        }
        // Also rebuild on the final frame to clear the expired geometry.
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        float scale = Mathf.Min(bounds.width, bounds.height) / 720f;
        foreach (var burst in bursts)
        {
            if (!burst.active) continue;
            float age = Time.unscaledTime - burst.started;
            Vector2 center = bounds.min + Vector2.Scale(burst.viewport, bounds.size);
            float pixel = Mathf.Max(1f, Mathf.Round(2f * scale));
            // Keep the ring within the surrounding dust spread.
            float ringProgress = Mathf.Clamp01(age / .45f);
            if (ringProgress < 1f)
            {
                float spread = 1f - (1f - ringProgress) * (1f - ringProgress);
                float radius = Mathf.Lerp(3.75f, 24f, spread) * scale;
                float width = Mathf.Lerp(1.8f, .7f, ringProgress) * scale;
                float alpha = .7f * (1f - ringProgress);
                Ring(mesh, center, radius, width + 1f * scale,
                    new Color(.35f, .29f, .20f, alpha * .5f));
                Ring(mesh, center, radius, width,
                    new Color(1f, .95f, .79f, alpha));
            }
            for (int i = 0; i < ParticleCount; i++)
            {
                // Opposite particles share timing and radius for a centered circular puff.
                float delay = (i % 3) * .035f;
                float life = .48f + (i % 3) * .035f;
                float t = (age - delay) / life;
                if (t < 0f || t >= 1f) continue;
                float spread = 1f - Mathf.Pow(1f - t, 3f);
                float angle = (i * 360f / ParticleCount + 15f) * Mathf.Deg2Rad;
                float distance = (30f + (i % 3) * 3f) * spread;
                Vector2 offset = new Vector2(Mathf.Cos(angle) * distance,
                    Mathf.Sin(angle) * distance);
                // Quantized positions and square cells preserve the pixel-art silhouette.
                Vector2 point = center + offset * scale;
                point.x = Mathf.Round(point.x / pixel) * pixel;
                point.y = Mathf.Round(point.y / pixel) * pixel;
                float alpha = .9f * (1f - Mathf.SmoothStep(.25f, 1f, t));
                Color shade = new Color(.35f, .29f, .20f, alpha * .8f);
                Color dust = i % 3 == 0
                    ? new Color(.75f, .65f, .45f, alpha)
                    : new Color(.91f, .85f, .66f, alpha);
                if (i % 3 != 0 && t < .66f)
                {
                    // Stepped mini-cloud: offset shadow, cross-shaped puff, one lit cell.
                    PixelBox(mesh, point + new Vector2(0, -pixel), 3, 2, pixel, shade);
                    PixelBox(mesh, point + new Vector2(-pixel, 0), 3, 1, pixel, dust);
                    PixelBox(mesh, point + new Vector2(0, -pixel), 1, 3, pixel, dust);
                    PixelBox(mesh, point, 1, 1, pixel,
                        new Color(1f, .95f, .79f, alpha));
                }
                else
                {
                    // The puff breaks down into a few smaller drifting dust grains.
                    PixelBox(mesh, point + Vector2.down * pixel, 1, 1, pixel, shade);
                    PixelBox(mesh, point, 1, 1, pixel, dust);
                }
            }
        }
    }

    static void Ring(VertexHelper mesh, Vector2 center, float radius, float width, Color color)
    {
        const int segments = 48;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            float b = (i + 1) * Mathf.PI * 2f / segments;
            Vector2 from = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 to = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
            Quad(mesh, center + from * (radius - width * .5f),
                center + to * (radius - width * .5f),
                center + to * (radius + width * .5f),
                center + from * (radius + width * .5f), color);
        }
    }

    static void PixelBox(VertexHelper mesh, Vector2 origin, int width, int height,
        float pixel, Color color)
    {
        Quad(mesh, origin, origin + Vector2.up * (height * pixel),
            origin + new Vector2(width * pixel, height * pixel),
            origin + Vector2.right * (width * pixel), color);
    }

    static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
