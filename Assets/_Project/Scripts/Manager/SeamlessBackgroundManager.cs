using System.Collections.Generic;
using UnityEngine;

// 역할: 플레이어가 배경 절반을 지나기 전에 다음 배경 타일을 준비합니다.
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

    void Awake()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (hideLegacyBackground && legacyBackground != null)
            legacyBackground.SetActive(false);
    }

    void Start()
    {
        RegisterExistingTiles();
        PrepareTilesAroundTarget();
    }

    void Update()
    {
        PrepareTilesAroundTarget();
    }

    void RegisterExistingTiles()
    {
        tiles.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (!TryReadTileIndex(child.name, out int index)) continue;

            tiles[index] = child.gameObject;
            SetupTile(index, child.gameObject);
        }
    }

    void PrepareTilesAroundTarget()
    {
        if (target == null || tileWidth <= 0f) return;

        int currentIndex = GetTileIndex(target.position.x);
        EnsureTile(currentIndex);

        float tileStartX = GetTileCenterX(currentIndex) - tileWidth * 0.5f;
        float normalizedInTile = Mathf.Clamp01((target.position.x - tileStartX) / tileWidth);

        // 타일의 절반을 넘으면 진행 방향 쪽 타일을 미리 준비합니다.
        EnsureTile(normalizedInTile >= 0.5f ? currentIndex + 1 : currentIndex - 1);
        CleanupDistantTiles(currentIndex);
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

        tile.transform.localPosition = new Vector3(GetTileCenterX(index), centerY, z);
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

        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void CleanupDistantTiles(int currentIndex)
    {
        if (keepTileRadius < 1) return;

        List<int> removeTargets = new List<int>();
        foreach (KeyValuePair<int, GameObject> pair in tiles)
        {
            if (Mathf.Abs(pair.Key - currentIndex) > keepTileRadius)
                removeTargets.Add(pair.Key);
        }

        foreach (int index in removeTargets)
        {
            if (tiles.TryGetValue(index, out GameObject tile) && tile != null)
                Destroy(tile);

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
