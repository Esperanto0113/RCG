using UnityEditor;
using UnityEngine;

public static class TouchFeedbackValidation
{
    static Mesh probe;
    static double deadline;
    static double firstVisible;

    // Freeze an actual input-generated frame so the short effect can be inspected.
    [MenuItem("RCG/Validation/Capture Next Touch %&t")]
    static void CaptureNextTouch()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode before capturing touch feedback.");
            return;
        }
        Cleanup();
        deadline = EditorApplication.timeSinceStartup + 20;
        firstVisible = -1;
        EditorApplication.update += Inspect;
    }

    static void Inspect()
    {
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > deadline)
        {
            Cleanup();
            return;
        }
        var graphic = Object.FindAnyObjectByType<TouchFeedbackGraphic>();
        if (graphic == null) return;
        // GetComponent deliberately avoids the Graphic.canvasRenderer lazy getter:
        // validation must detect missing renderers instead of silently creating one.
        var renderer = graphic.GetComponent<CanvasRenderer>();
        if (renderer == null)
        {
            Debug.LogError("Touch feedback has no CanvasRenderer.");
            Cleanup();
            return;
        }
        probe = renderer.GetMesh();
        if (probe == null || probe.vertexCount == 0) return;
        if (firstVisible < 0) firstVisible = EditorApplication.timeSinceStartup;
        // Inspect the spread of the puff, not just its tightly packed first frame.
        if (EditorApplication.timeSinceStartup - firstVisible < .14) return;
        Debug.Assert(!graphic.raycastTarget, "Touch feedback must not block buttons.");
        Debug.Assert(!renderer.cull, "Touch feedback must be visible.");
        Debug.Log($"PASS touch feedback: {probe.vertexCount} rendered vertices, non-blocking overlay. Paused for visual inspection.");
        EditorApplication.isPaused = true;
        Cleanup();
    }

    static void Cleanup()
    {
        EditorApplication.update -= Inspect;
        probe = null;
    }
}
