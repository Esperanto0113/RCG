using System.Collections.Generic;
using UnityEngine;

// 역할: 플레이어가 배경 절반을 지나기 전에 다음 배경 타일을 준비합니다.
[DefaultExecutionOrder(500)]
public class SeamlessBackgroundManager : MonoBehaviour
{
    [Header("참조")]
    public Transform target;
    public Material backgroundMaterial;
    public GameObject legacyBackground;

    [Header("타일 배치")]
    public string tileNamePrefix = "Stage1_BackgroundTile_";
    public float originX = 2.88f;
    public float centerY = 3.75f;
    public float z = 5f;
    public float tileWidth = 30f;
    public float tileHeight = 7.5f;
    public int keepTileRadius = 2;
    public bool hideLegacyBackground = true;

    readonly Dictionary<int, GameObject> tiles = new Dictionary<int, GameObject>();

    Material chapterMaterial;
    Texture2D chapterTexture;
    bool ownsChapterTexture;
    MaterialPropertyBlock originalTileProperties;
    int chapterKey = -1;
    float? normalOriginX;
    Camera viewCamera;
    Vector3 referenceCameraPosition;
    bool hasCameraReference;
    float scrollOffsetX;
    bool tilesRegistered;

    // The illustration includes the walkable floor. Match the actors' screen-space
    // scroll instead of treating that floor as a slower, distant parallax layer.
    void UpdateScrollOffset()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        scrollOffsetX = 0;
        if (viewCamera == null || target == null) return;
        if (!hasCameraReference)
        {
            referenceCameraPosition = viewCamera.transform.position;
            hasCameraReference = true;
        }
        if (viewCamera.orthographic) return;
        var cameraTransform = viewCamera.transform;
        float actorDepth = Vector3.Dot(target.position - cameraTransform.position, cameraTransform.forward);
        float artDepth = Vector3.Dot(transform.TransformPoint(new Vector3(0, 0, z)) - cameraTransform.position,
            cameraTransform.forward);
        if (actorDepth <= .01f || artDepth <= .01f) return;
        float travel = Vector3.Dot(cameraTransform.position - referenceCameraPosition, cameraTransform.right);
        Vector3 compensation = cameraTransform.right * (travel * (1 - artDepth / actorDepth));
        scrollOffsetX = transform.InverseTransformVector(compensation).x;
    }

    public void ApplyChapter(ChapterProgress progress)
    {
        int district = (progress.Stage - 1) / ChapterCatalog.MapInterval;
        int key = progress.Chapter * 100 + (int)progress.Mode * 10 + district;
        if (key == chapterKey || backgroundMaterial == null) return;
        chapterKey = key;
        if (!normalOriginX.HasValue) normalOriginX = originX;
        originX = normalOriginX.Value;
        var spawner = StageManager.Instance != null ? StageManager.Instance.enemySpawner : null;
        if (progress.Mode != EncounterMode.Normal && spawner != null && spawner.spawnStartPoint != null)
        {
            // Center the exam architecture on the actual final combat position.
            float bossX = spawner.spawnStartPoint.position.x;
            if (progress.Mode == EncounterMode.ChapterBoss) bossX += spawner.GetSpawnOffset(EnemySpawner.EnemiesPerStage - 1);
            originX = transform.InverseTransformPoint(new Vector3(bossX, 0, 0)).x;
        }
        if (chapterMaterial == null) chapterMaterial = new Material(backgroundMaterial);
        if (ownsChapterTexture && chapterTexture != null) Destroy(chapterTexture);
        chapterTexture = ChapterArtLibrary.Background(progress.Chapter, progress.Mode);
        ownsChapterTexture = chapterTexture == null;
        if (ownsChapterTexture) chapterTexture = ChapterBackdrop.Create(progress.Chapter, district, progress.Mode);
        else
        {
            // Preserve the painted image's proportions rather than stretching its architecture.
            tileWidth = tileHeight * chapterTexture.width / chapterTexture.height;
            if (spawner != null && spawner.spawnStartPoint != null)
            {
                Vector3 ground = spawner.spawnStartPoint.position + Vector3.down * .5f;
                var camera = Camera.main;
                if (camera != null)
                {
                    // Match the floor on screen even though the painted plane sits behind the actors.
                    Vector3 projected = camera.WorldToViewportPoint(ground);
                    projected.z = camera.WorldToViewportPoint(transform.TransformPoint(new Vector3(0, 0, z))).z;
                    ground = camera.ViewportToWorldPoint(projected);
                }
                centerY = transform.InverseTransformPoint(ground).y + tileHeight * (.5f - ChapterArtLibrary.GroundFromBottom(progress.Chapter, progress.Mode));
            }
        }
        // Each 50-stage district starts at a different section of its painted panorama.
        // Shift tile placement instead of wrapping UVs inside a painted panorama.
        // Internal texture wrapping would expose a hard edge in districts 2–4.
        if (!ownsChapterTexture && progress.Mode == EncounterMode.Normal)
            originX -= district * tileWidth * .25f;
        Vector2 districtOffset = Vector2.zero;
        chapterMaterial.mainTextureOffset = districtOffset;
        if (chapterMaterial.HasProperty("_BaseMap")) chapterMaterial.SetTextureOffset("_BaseMap", districtOffset);
        chapterMaterial.mainTexture = chapterTexture;
        if (chapterMaterial.HasProperty("_BaseMap")) chapterMaterial.SetTexture("_BaseMap", chapterTexture);
        backgroundMaterial = chapterMaterial;
        foreach (var tile in tiles) SetupTile(tile.Key, tile.Value);
    }

    void OnDestroy()
    {
        if (ownsChapterTexture && chapterTexture != null) Destroy(chapterTexture);
        if (chapterMaterial != null) Destroy(chapterMaterial);
    }

    void Awake()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        UpdateScrollOffset();

        if (hideLegacyBackground && legacyBackground != null)
            legacyBackground.SetActive(false);
    }

    void Start()
    {
        PrepareTilesAroundTarget();
    }

    void LateUpdate()
    {
        PrepareTilesAroundTarget();
    }

    void RegisterExistingTiles()
    {
        tilesRegistered = true;
        tiles.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (!TryReadTileIndex(child.name, out int index)) continue;

            tiles[index] = child.gameObject;
            SetupTile(index, child.gameObject);
        }
    }

    public void PrepareTilesAroundTarget()
    {
        // StageManager may request a backdrop before this component receives Start.
        // Adopt scene tiles first so startup never creates overlapping duplicate panoramas.
        if (!tilesRegistered) RegisterExistingTiles();
        if (target == null || tileWidth <= 0f) return;

        UpdateScrollOffset();
        float minimumX = transform.InverseTransformPoint(target.position).x - scrollOffsetX;
        float maximumX = minimumX;
        if (viewCamera != null)
        {
            // Cover the camera, including both sides of a seam, even when its follow
            // motion lags behind the player or the player teleports to another tile.
            var plane = new Plane(transform.forward, transform.TransformPoint(new Vector3(0, 0, z)));
            bool first = true;
            for (int x = 0; x <= 1; x++)
            for (int y = 0; y <= 1; y++)
            {
                var ray = viewCamera.ViewportPointToRay(new Vector3(x, y, 0));
                if (!plane.Raycast(ray, out float distance)) continue;
                float localX = transform.InverseTransformPoint(ray.GetPoint(distance)).x - scrollOffsetX;
                if (first) { minimumX = maximumX = localX; first = false; }
                else { minimumX = Mathf.Min(minimumX, localX); maximumX = Mathf.Max(maximumX, localX); }
            }
        }
        int firstVisible = GetTileIndex(minimumX), lastVisible = GetTileIndex(maximumX);
        for (int index = firstVisible - 1; index <= lastVisible + 1; index++) EnsureTile(index);
        CleanupDistantTiles(firstVisible, lastVisible);
        foreach (var tile in tiles)
            if (tile.Value != null)
                tile.Value.transform.localPosition = new Vector3(GetTileCenterX(tile.Key) + scrollOffsetX, centerY, z);
    }

    void EnsureTile(int index)
    {
        if (tiles.TryGetValue(index, out GameObject tile) && tile != null)
        {
            SetupTile(index, tile);
            return;
        }

        GameObject newTile = GameObject.CreatePrimitive(PrimitiveType.Plane);
        newTile.name = $"{tileNamePrefix}{index}";
        newTile.transform.SetParent(transform, false);

        Collider tileCollider = newTile.GetComponent<Collider>();
        if (tileCollider != null)
            Destroy(tileCollider);

        tiles[index] = newTile;
        SetupTile(index, newTile);
    }

    void SetupTile(int index, GameObject tile)
    {
        if (tile == null) return;

        tile.transform.localPosition = new Vector3(GetTileCenterX(index) + scrollOffsetX, centerY, z);
        tile.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
        tile.transform.localScale = new Vector3(tileWidth / 10f, 1f, tileHeight / 10f);

        MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
        if (renderer == null)
            renderer = tile.AddComponent<MeshRenderer>();

        MeshFilter filter = tile.GetComponent<MeshFilter>();
        if (filter == null)
            filter = tile.AddComponent<MeshFilter>();

        if (backgroundMaterial != null)
            renderer.sharedMaterial = backgroundMaterial;

        if (chapterTexture != null && !ownsChapterTexture)
        {
            // Alternate the panorama direction: neighboring edges sample the same painted column.
            // This removes hard looping seams without modifying any original pixels.
            if (originalTileProperties == null) originalTileProperties = new MaterialPropertyBlock();
            originalTileProperties.Clear();
            bool mirrored = (index & 1) != 0;
            float offset = backgroundMaterial.mainTextureOffset.x;
            Vector4 uv = new Vector4(mirrored ? -1 : 1, 1, offset + (mirrored ? 1 : 0), 0);
            originalTileProperties.SetVector("_BaseMap_ST", uv);
            originalTileProperties.SetVector("_MainTex_ST", uv);
            renderer.SetPropertyBlock(originalTileProperties);
        }
        else renderer.SetPropertyBlock(null);

        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void CleanupDistantTiles(int firstVisible, int lastVisible)
    {
        if (keepTileRadius < 1) return;

        List<int> removeTargets = new List<int>();
        foreach (KeyValuePair<int, GameObject> pair in tiles)
        {
            if (pair.Key < firstVisible - keepTileRadius || pair.Key > lastVisible + keepTileRadius)
                removeTargets.Add(pair.Key);
        }

        foreach (int index in removeTargets)
        {
            if (tiles.TryGetValue(index, out GameObject tile) && tile != null)
            {
                tile.SetActive(false);
                Destroy(tile);
            }

            tiles.Remove(index);
        }
    }

    int GetTileIndex(float x)
    {
        return Mathf.FloorToInt((x - originX + tileWidth * 0.5f) / tileWidth);
    }

    float GetTileCenterX(int index)
    {
        return originX + index * tileWidth;
    }

    bool TryReadTileIndex(string objectName, out int index)
    {
        index = 0;
        return objectName.StartsWith(tileNamePrefix)
            && int.TryParse(objectName.Substring(tileNamePrefix.Length), out index);
    }

    void OnValidate()
    {
        tileWidth = Mathf.Max(0.1f, tileWidth);
        tileHeight = Mathf.Max(0.1f, tileHeight);
        keepTileRadius = Mathf.Max(1, keepTileRadius);
    }
}
