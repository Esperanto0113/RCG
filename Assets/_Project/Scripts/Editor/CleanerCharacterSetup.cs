#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 새 Cleaner 도트 세트를 씬의 플레이어와 정보창에 일관되게 적용합니다.
public static class CleanerCharacterSetup
{
    const string ScenePath = "Assets/_Project/Scenes/SampleScene.unity";
    const string CleanerResourceRoot = "Assets/_Project/Resources/Characters/Cleaner";
    const string IdleAssetPath = CleanerResourceRoot + "/east.png";

    [MenuItem("RCG/Character/Apply Cleaner Pixel Character")]
    public static void Apply()
    {
        AssetDatabase.ImportAsset(
            CleanerResourceRoot,
            ImportAssetOptions.ForceSynchronousImport |
            ImportAssetOptions.ForceUpdate |
            ImportAssetOptions.ImportRecursive
        );

        Sprite idleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IdleAssetPath);
        if (idleSprite == null)
        {
            throw new InvalidOperationException($"Cleaner east Sprite를 찾을 수 없습니다: {IdleAssetPath}");
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject player = GameObject.Find("Dongwhi");
        if (player == null || !player.CompareTag("Player"))
        {
            throw new InvalidOperationException("SampleScene에서 Player/Dongwhi 오브젝트를 찾을 수 없습니다.");
        }

        RemoveLegacyWorldVisual(player);
        ApplyCleanerWorldVisual(player, idleSprite);
        ApplyCleanerPortrait(scene, idleSprite);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[CleanerCharacterSetup] 새 Cleaner 도트와 패배 모션 연결을 완료했습니다.");
    }

    [MenuItem("RCG/Character/Validate Cleaner Pixel Character")]
    public static void Validate()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Sprite idleSprite = Resources.Load<Sprite>("Characters/Cleaner/east");
        Require(idleSprite != null, "east 스프라이트를 Resources에서 불러올 수 없습니다.");
        ValidateFrames("walking", 4);
        ValidateFrames("basicAttack", 9);
        ValidateFrames("lose", 9);

        GameObject player = GameObject.Find("Dongwhi");
        Require(player != null && player.CompareTag("Player"), "Player/Dongwhi 오브젝트가 없습니다.");
        Require(player.GetComponent<MeshRenderer>() == null, "이전 MeshRenderer가 아직 남아 있습니다.");
        Require(player.GetComponent<MeshFilter>() == null, "이전 Quad MeshFilter가 아직 남아 있습니다.");
        Require(player.GetComponent<CleanerSpriteAnimator>() != null, "CleanerSpriteAnimator가 연결되지 않았습니다.");

        Transform visual = player.transform.Find("CleanerVisual");
        SpriteRenderer spriteRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        Require(spriteRenderer != null, "CleanerVisual/SpriteRenderer가 없습니다.");
        Require(spriteRenderer.sprite == idleSprite, "CleanerVisual의 기본 east 스프라이트가 다릅니다.");

        Require(GameObject.Find("Player_image") == null, "구형 Player_image 초상화 오브젝트가 남아 있습니다.");

        bool portraitConnected = false;
        foreach (PlayerInfoWindowUI infoWindow in Resources.FindObjectsOfTypeAll<PlayerInfoWindowUI>())
        {
            if (infoWindow.gameObject.scene != scene)
            {
                continue;
            }

            portraitConnected = infoWindow.portraitTexture == idleSprite.texture;
            break;
        }

        Require(portraitConnected, "플레이어 정보창에 새 east 도트 초상화가 연결되지 않았습니다.");
        Require(
            AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Art/Characters/Player/CleanerPortrait_Transparent.png") == null,
            "이전 고해상도 초상화가 남아 있습니다."
        );
        Require(
            AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Art/Characters/Player/Materials/Player001.png") == null,
            "이전 임시 캐릭터 텍스처가 남아 있습니다."
        );

        Debug.Log("[CleanerCharacterSetup] 검증 완료: east 1, walking 4, basicAttack 9, lose 9, 구형 시각 자산 0.");
    }

    static void RemoveLegacyWorldVisual(GameObject player)
    {
        MeshRenderer meshRenderer = player.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            UnityEngine.Object.DestroyImmediate(meshRenderer);
        }

        MeshFilter meshFilter = player.GetComponent<MeshFilter>();
        if (meshFilter != null)
        {
            UnityEngine.Object.DestroyImmediate(meshFilter);
        }

        // Y 180도는 이전 Quad를 카메라 쪽으로 돌리기 위한 값이므로 새 Sprite에서는 제거합니다.
        player.transform.localRotation = Quaternion.identity;
        player.transform.localEulerAngles = Vector3.zero;
    }

    static void ApplyCleanerWorldVisual(GameObject player, Sprite idleSprite)
    {
        CleanerSpriteAnimator animator = player.GetComponent<CleanerSpriteAnimator>();
        if (animator == null)
        {
            animator = player.AddComponent<CleanerSpriteAnimator>();
        }

        Transform visual = player.transform.Find("CleanerVisual");
        if (visual == null)
        {
            GameObject visualObject = new GameObject("CleanerVisual");
            visual = visualObject.transform;
            visual.SetParent(player.transform, false);
        }

        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;

        SpriteRenderer spriteRenderer = visual.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite = idleSprite;
        spriteRenderer.color = Color.white;
        spriteRenderer.flipX = false;
        spriteRenderer.sortingOrder = 10;

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(spriteRenderer);
        EditorUtility.SetDirty(player.transform);
    }

    static void ApplyCleanerPortrait(Scene scene, Sprite idleSprite)
    {
        GameObject playerInfo = GameObject.Find("Player_Info");
        Transform legacyPortrait = playerInfo != null ? playerInfo.transform.Find("Player_image") : null;
        if (legacyPortrait != null)
        {
            UnityEngine.Object.DestroyImmediate(legacyPortrait.gameObject);
        }

        foreach (PlayerInfoWindowUI infoWindow in Resources.FindObjectsOfTypeAll<PlayerInfoWindowUI>())
        {
            if (infoWindow.gameObject.scene != scene)
            {
                continue;
            }

            infoWindow.portraitTexture = idleSprite.texture;
            EditorUtility.SetDirty(infoWindow);
        }
    }

    static void ValidateFrames(string folder, int expectedCount)
    {
        for (int i = 0; i < expectedCount; i++)
        {
            string resourcePath = $"Characters/Cleaner/{folder}/frame_{i:000}";
            Require(Resources.Load<Sprite>(resourcePath) != null, $"프레임을 불러올 수 없습니다: {resourcePath}");
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"[CleanerCharacterSetup] {message}");
        }
    }
}
#endif
