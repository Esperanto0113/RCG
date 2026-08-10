#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 역할: 에디터에서 캡처 이미지를 장비 아이콘용 작은 PNG로 변환하는 제작 보조 도구입니다.
public class PixelIconConverterWindow : EditorWindow
{
    const string DefaultOutputFolder = "Assets/_Project/Art/Equipment/Icons/Generated";

    Texture2D sourceTexture;
    DefaultAsset outputFolder;
    string outputFileName = "icon_equipment_01";
    int outputSize = 64;
    bool centerCrop = true;
    bool removeBackground = true;
    float backgroundTolerance = 0.14f;
    bool posterize = true;
    int colorLevels = 8;
    bool addOutline = true;
    Color outlineColor = new Color(0.08f, 0.07f, 0.06f, 1f);

    [MenuItem("RCG/Tools/Pixel Icon Converter")]
    public static void Open()
    {
        GetWindow<PixelIconConverterWindow>("Pixel Icon Converter");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("캡쳐 이미지를 장비 아이콘용 도트 PNG로 변환", EditorStyles.boldLabel);
        EditorGUILayout.Space(6f);

        sourceTexture = (Texture2D)EditorGUILayout.ObjectField("Source Capture", sourceTexture, typeof(Texture2D), false);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Use Selected Texture"))
            {
                sourceTexture = Selection.activeObject as Texture2D;
            }

            if (GUILayout.Button("Open Output Folder"))
            {
                EnsureFolder(GetOutputFolderPath());
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(GetOutputFolderPath());
                EditorGUIUtility.PingObject(Selection.activeObject);
            }
        }

        EditorGUILayout.Space(8f);
        outputFolder = (DefaultAsset)EditorGUILayout.ObjectField("Output Folder", outputFolder, typeof(DefaultAsset), false);
        outputFileName = EditorGUILayout.TextField("Output File Name", outputFileName);
        outputSize = EditorGUILayout.IntPopup("Output Size", outputSize, new[] { "32", "64", "128" }, new[] { 32, 64, 128 });

        EditorGUILayout.Space(8f);
        centerCrop = EditorGUILayout.Toggle("Center Square Crop", centerCrop);
        removeBackground = EditorGUILayout.Toggle("Remove Corner Background", removeBackground);
        using (new EditorGUI.DisabledScope(!removeBackground))
        {
            backgroundTolerance = EditorGUILayout.Slider("Background Tolerance", backgroundTolerance, 0.01f, 0.45f);
        }

        posterize = EditorGUILayout.Toggle("Reduce Colors", posterize);
        using (new EditorGUI.DisabledScope(!posterize))
        {
            colorLevels = EditorGUILayout.IntSlider("Color Levels", colorLevels, 3, 12);
        }

        addOutline = EditorGUILayout.Toggle("Add Pixel Outline", addOutline);
        using (new EditorGUI.DisabledScope(!addOutline))
        {
            outlineColor = EditorGUILayout.ColorField("Outline Color", outlineColor);
        }

        EditorGUILayout.Space(12f);
        using (new EditorGUI.DisabledScope(sourceTexture == null))
        {
            if (GUILayout.Button("Convert To Pixel Icon", GUILayout.Height(32f)))
            {
                ConvertSelectedTexture();
            }
        }

        EditorGUILayout.HelpBox(
            "저작권 있는 이미지는 그대로 복제하지 말고 구도 참고용으로만 사용하세요. 변환 후에는 색, 형태, 디테일을 바꿔 우리 게임 장비로 리터치하는 것을 권장합니다.",
            MessageType.Info);
    }

    void ConvertSelectedTexture()
    {
        // 선택한 원본 텍스처를 가공한 뒤 프로젝트 폴더에 PNG 에셋으로 저장합니다.
        if (sourceTexture == null)
        {
            EditorUtility.DisplayDialog("Pixel Icon Converter", "변환할 텍스처를 선택해 주세요.", "OK");
            return;
        }

        EnsureTextureReadable(sourceTexture);

        Texture2D icon = BuildPixelIcon(sourceTexture);
        string folderPath = GetOutputFolderPath();
        EnsureFolder(folderPath);

        string safeName = SanitizeFileName(outputFileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = sourceTexture.name + "_icon";
        }

        string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{safeName}.png");
        File.WriteAllBytes(assetPath, icon.EncodeToPNG());
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Mathf.Max(128, outputSize);
            importer.spritePixelsPerUnit = outputSize;
            importer.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        Selection.activeObject = sprite;
        EditorGUIUtility.PingObject(sprite);
        EditorUtility.DisplayDialog("Pixel Icon Converter", $"아이콘을 생성했습니다.\n{assetPath}", "OK");
    }

    Texture2D BuildPixelIcon(Texture2D source)
    {
        // 자르기, 배경 제거, 색상 단순화, 외곽선 처리를 한 번에 수행합니다.
        int sourceWidth = source.width;
        int sourceHeight = source.height;
        int cropWidth = centerCrop ? Mathf.Min(sourceWidth, sourceHeight) : sourceWidth;
        int cropHeight = centerCrop ? Mathf.Min(sourceWidth, sourceHeight) : sourceHeight;
        int cropX = centerCrop ? (sourceWidth - cropWidth) / 2 : 0;
        int cropY = centerCrop ? (sourceHeight - cropHeight) / 2 : 0;
        Color background = source.GetPixel(cropX, cropY + cropHeight - 1);

        Texture2D result = new Texture2D(outputSize, outputSize, TextureFormat.RGBA32, false);
        result.filterMode = FilterMode.Point;

        for (int y = 0; y < outputSize; y++)
        {
            for (int x = 0; x < outputSize; x++)
            {
                int sourceX = cropX + Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) / outputSize * cropWidth), 0, cropWidth - 1);
                int sourceY = cropY + Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) / outputSize * cropHeight), 0, cropHeight - 1);
                Color color = source.GetPixel(sourceX, sourceY);

                if (removeBackground && ColorDistance(color, background) <= backgroundTolerance)
                {
                    color.a = 0f;
                }

                if (posterize && color.a > 0f)
                {
                    color = Posterize(color, colorLevels);
                }

                result.SetPixel(x, y, color);
            }
        }

        result.Apply();

        if (addOutline)
        {
            ApplyOutline(result, outlineColor);
        }

        return result;
    }

    static void ApplyOutline(Texture2D texture, Color color)
    {
        Color[] original = texture.GetPixels();
        Color[] outlined = (Color[])original.Clone();
        int width = texture.width;
        int height = texture.height;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (original[index].a > 0.05f)
                {
                    continue;
                }

                if (HasOpaqueNeighbor(original, width, height, x, y))
                {
                    outlined[index] = color;
                }
            }
        }

        texture.SetPixels(outlined);
        texture.Apply();
    }

    static bool HasOpaqueNeighbor(Color[] pixels, int width, int height, int x, int y)
    {
        for (int offsetY = -1; offsetY <= 1; offsetY++)
        {
            for (int offsetX = -1; offsetX <= 1; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0)
                {
                    continue;
                }

                int nx = x + offsetX;
                int ny = y + offsetY;
                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                {
                    continue;
                }

                if (pixels[ny * width + nx].a > 0.1f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    static Color Posterize(Color color, int levels)
    {
        float range = Mathf.Max(1, levels - 1);
        color.r = Mathf.Round(color.r * range) / range;
        color.g = Mathf.Round(color.g * range) / range;
        color.b = Mathf.Round(color.b * range) / range;
        return color;
    }

    static float ColorDistance(Color a, Color b)
    {
        float r = a.r - b.r;
        float g = a.g - b.g;
        float blue = a.b - b.b;
        return Mathf.Sqrt(r * r + g * g + blue * blue);
    }

    static void EnsureTextureReadable(Texture2D texture)
    {
        // 에디터에서 픽셀을 읽을 수 있도록 텍스처 Import 설정을 조정합니다.
        string assetPath = AssetDatabase.GetAssetPath(texture);
        if (string.IsNullOrEmpty(assetPath))
        {
            return;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null || importer.isReadable)
        {
            return;
        }

        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    string GetOutputFolderPath()
    {
        if (outputFolder == null)
        {
            return DefaultOutputFolder;
        }

        string assetPath = AssetDatabase.GetAssetPath(outputFolder);
        return AssetDatabase.IsValidFolder(assetPath) ? assetPath : DefaultOutputFolder;
    }

    static void EnsureFolder(string assetFolderPath)
    {
        if (AssetDatabase.IsValidFolder(assetFolderPath))
        {
            return;
        }

        string absolutePath = Path.Combine(Directory.GetCurrentDirectory(), assetFolderPath);
        Directory.CreateDirectory(absolutePath);
        AssetDatabase.Refresh();
    }

    static string SanitizeFileName(string fileName)
    {
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(invalidChar, '_');
        }

        return fileName.Trim();
    }
}
#endif
