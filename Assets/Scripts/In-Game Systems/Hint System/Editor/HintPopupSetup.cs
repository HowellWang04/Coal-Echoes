using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.UI;

// One-off builder for the level 1 hint popup: imports the sprites, makes the row prefab,
// builds the popup under In-game UI Root and adds Level1HintFlowManager under Managers.
// A second menu item bakes the key icons that hint text shows inline with <sprite name="Tab">.
internal static class HintPopupSetup
{
    private const string SpriteDir = "Assets/Art Resources/UI/Hint Popup/";
    private const string RowPrefabPath = "Assets/Prefabs/HintTaskRow.prefab";
    private const string HintJsonPath = "Assets/Narrative/level1-hints.json";
    private const string FontPath = "Assets/Art Resources/UI/Fonts/Imprima 400 SDF.asset";
    // Same look as the pickup notice: warm white with a coal black soft shadow.
    private const string UnderlayPath = "Assets/Art Resources/UI/Fonts/Imprima 400 SDF - Pickup Underlay.mat";
    private static readonly Color WarmWhite = new Color32(232, 223, 205, 255);
    private static readonly Color ShadowColor = new Color(0.161f, 0.153f, 0.141f, 0.6f);

    // The 128 px outline icons, so Tab can be scaled up to the letter keys' height and stay sharp.
    private const string KeyIconSourceDir = "Assets/Art Resources/UI/Inspect Icons/Double/";
    private const string KeyIconSheetPath = SpriteDir + "HintKeyIcons.png";
    private const string KeyIconAssetPath = SpriteDir + "HintKeyIcons.asset";
    // Sprite names, also what Docs/json-hints.md writes in brackets, e.g. [Tab].
    private static readonly string[] KeyIcons = { "1", "E", "F", "R", "Tab", "V" };
    private const int KeyHeight = 48;      // Key height in the sheet; every key is scaled to it.
    private const int KeyMargin = 8;       // Room around the key for the shadow.
    private const int KeyCellHeight = KeyHeight + KeyMargin * 2;
    private const float KeyHeightEm = 1f;  // Key as tall as the font size, centered halfway up the capitals.
    private const int KeyShadowOffset = 3; // Sheet pixels down, about 1 px on screen.
    private const int KeyShadowBlur = 3;
    private static readonly Color KeyShadowColor = new Color(0.161f, 0.153f, 0.141f, 0.85f);

    [MenuItem("Tools/Coal Echoes/Hint Popup/Build Level 1 Hint Popup")]
    private static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var uiRoot = FindInScene("In-game UI Root");
        var managers = FindInScene("Managers");
        if (uiRoot == null || managers == null)
        {
            Debug.LogError("[HintPopupSetup] Cannot find In-game UI Root or Managers in the active scene.");
            return;
        }
        if (uiRoot.Find("HintPopupUIRoot") != null)
        {
            Debug.LogError("[HintPopupSetup] HintPopupUIRoot already exists. Delete it first to rebuild.");
            return;
        }

        ImportSprite("HintBox_Unfinished.png");

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var rowPrefab = BuildRowPrefab(font);

        // UI root: full screen, holds the manager so it keeps running while the popup is hidden.
        var root = new GameObject("HintPopupUIRoot", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "Build Level 1 Hint Popup");
        var rootRect = (RectTransform)root.transform;
        rootRect.SetParent(uiRoot, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // Its own sort order, so the hints stay readable over the Player Panel (whose top layer is 10), and
        // still go under the backpack inspect view (25), which dims them, and the black-screen cutscene (50).
        // Photo capture turns off every canvas under In-game UI Root, this one included.
        var rootCanvas = root.AddComponent<Canvas>();
        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = 20;

        // Popup panel, top right, below the echo / diary popups. Text only, no background.
        var popup = new GameObject("HintPopup", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var popupRect = (RectTransform)popup.transform;
        popupRect.SetParent(rootRect, false);
        popupRect.anchorMin = popupRect.anchorMax = popupRect.pivot = Vector2.one;
        popupRect.anchoredPosition = new Vector2(-40f, -130f);
        popupRect.sizeDelta = new Vector2(460f, 0f);

        var popupLayout = popup.GetComponent<VerticalLayoutGroup>();
        popupLayout.padding = new RectOffset(22, 22, 18, 18);
        popupLayout.spacing = 10f;
        popupLayout.childControlWidth = true;
        popupLayout.childControlHeight = true;
        popupLayout.childForceExpandWidth = true;
        popupLayout.childForceExpandHeight = false;
        popup.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var heading = CreateText("Heading", popupRect, font, 21f, FontStyles.Bold);

        var rows = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var rowsRect = (RectTransform)rows.transform;
        rowsRect.SetParent(popupRect, false);
        var rowsLayout = rows.GetComponent<VerticalLayoutGroup>();
        rowsLayout.spacing = 8f;
        rowsLayout.childControlWidth = true;
        rowsLayout.childControlHeight = true;
        rowsLayout.childForceExpandWidth = true;
        rowsLayout.childForceExpandHeight = false;

        var manager = root.AddComponent<HintPopupUIManager>();
        var managerSo = new SerializedObject(manager);
        managerSo.FindProperty("hintJson").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(HintJsonPath);
        managerSo.FindProperty("popupRoot").objectReferenceValue = popup;
        managerSo.FindProperty("headingText").objectReferenceValue = heading;
        managerSo.FindProperty("rowsRoot").objectReferenceValue = rowsRect;
        managerSo.FindProperty("rowPrefab").objectReferenceValue = rowPrefab;
        managerSo.ApplyModifiedPropertiesWithoutUndo();

        var flow = new GameObject("Level1HintFlowManager");
        Undo.RegisterCreatedObjectUndo(flow, "Build Level 1 Hint Popup");
        flow.transform.SetParent(managers, false);
        var flowSo = new SerializedObject(flow.AddComponent<Level1HintFlowManager>());
        flowSo.FindProperty("hintPopup").objectReferenceValue = manager;
        flowSo.FindProperty("playerPanel").objectReferenceValue = Object.FindAnyObjectByType<PlayerPanelUIManager>(FindObjectsInactive.Include);
        flowSo.FindProperty("cameraSystemManager").objectReferenceValue = Object.FindAnyObjectByType<CameraSystemManager>(FindObjectsInactive.Include);
        flowSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("[HintPopupSetup] Built HintPopupUIRoot and Level1HintFlowManager. Save the scene to keep them.");
    }

    private static HintTaskRow BuildRowPrefab(TMP_FontAsset font)
    {
        var existing = AssetDatabase.LoadAssetAtPath<HintTaskRow>(RowPrefabPath);
        if (existing != null) return existing;

        var row = new GameObject("HintTaskRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        box.transform.SetParent(row.transform, false);
        var boxImage = box.GetComponent<Image>();
        boxImage.sprite = LoadSprite("HintBox_Unfinished.png");
        boxImage.color = WarmWhite;
        boxImage.preserveAspect = true;
        boxImage.raycastTarget = false;
        AddShadow(box);
        var boxLayout = box.GetComponent<LayoutElement>();
        boxLayout.minWidth = boxLayout.preferredWidth = 22f;
        boxLayout.minHeight = boxLayout.preferredHeight = 22f;

        // The pencil scribble, same canvas as the box; its material draws it in when the task is done.
        // HintBox_Scribble.png keeps its own import settings (no sRGB, mipmaps), so it is not imported here.
        var mark = new GameObject("Mark", typeof(RectTransform), typeof(Image));
        var markRect = (RectTransform)mark.transform;
        markRect.SetParent(box.transform, false);
        markRect.anchorMin = Vector2.zero;
        markRect.anchorMax = Vector2.one;
        markRect.offsetMin = Vector2.zero;
        markRect.offsetMax = Vector2.zero;
        var markImage = mark.GetComponent<Image>();
        markImage.sprite = LoadSprite("HintBox_Scribble.png");
        markImage.material = AssetDatabase.LoadAssetAtPath<Material>(SpriteDir + "HintMarkScribble.mat");
        markImage.color = WarmWhite;
        markImage.preserveAspect = true;
        markImage.raycastTarget = false;
        AddShadow(mark);

        var label = CreateText("Label", (RectTransform)row.transform, font, 19f, FontStyles.Normal);
        label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(KeyIconAssetPath);
        // Small preferred width so the label takes the space left by the box instead of its unwrapped length.
        var labelLayout = label.gameObject.AddComponent<LayoutElement>();
        labelLayout.preferredWidth = 1f;
        labelLayout.flexibleWidth = 1f;

        var rowComponent = row.AddComponent<HintTaskRow>();
        var so = new SerializedObject(rowComponent);
        so.FindProperty("mark").objectReferenceValue = markImage;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("layout").objectReferenceValue = layout;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(row, RowPrefabPath);
        Object.DestroyImmediate(row);
        return prefab.GetComponent<HintTaskRow>();
    }

    // TMP sprites have no underlay, so the shadow is baked into the sheet: warm white key over a
    // coal black copy moved down and blurred. Rebuilding keeps the asset's GUID, so the row label keeps it.
    [MenuItem("Tools/Coal Echoes/Hint Popup/Build Key Icon Sprite Asset")]
    private static void BuildKeyIcons()
    {
        // Cells sit side by side; Tab is wider than the letter keys.
        var cells = new Color[KeyIcons.Length][];
        var cellX = new int[KeyIcons.Length];
        var cellWidths = new int[KeyIcons.Length];
        int sheetWidth = 0;
        for (int i = 0; i < KeyIcons.Length; i++)
        {
            cells[i] = BakeKeyIcon(KeyIcons[i], out cellWidths[i]);
            cellX[i] = sheetWidth;
            sheetWidth += cellWidths[i];
        }

        var sheet = new Texture2D(sheetWidth, KeyCellHeight, TextureFormat.RGBA32, false);
        for (int i = 0; i < KeyIcons.Length; i++)
            sheet.SetPixels(cellX[i], 0, cellWidths[i], KeyCellHeight, cells[i]);
        File.WriteAllBytes(KeyIconSheetPath, sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);

        AssetDatabase.ImportAsset(KeyIconSheetPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(KeyIconSheetPath);
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None; // Glyph rects are in sheet pixels; scaling to a power of two shifts them.
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true; // Drawn at about a third of its size.
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var sheetTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(KeyIconSheetPath);

        var spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(KeyIconAssetPath);
        if (spriteAsset == null)
        {
            spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            AssetDatabase.CreateAsset(spriteAsset, KeyIconAssetPath);
            var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "HintKeyIcons Material" };
            AssetDatabase.AddObjectToAsset(material, spriteAsset);
            spriteAsset.material = material;
            spriteAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(spriteAsset.name);
            // The version is internal; without it TMP rebuilds the tables from the legacy sprite list on load.
            var assetSo = new SerializedObject(spriteAsset);
            assetSo.FindProperty("m_Version").stringValue = "1.1.0";
            assetSo.ApplyModifiedPropertiesWithoutUndo();
        }
        spriteAsset.spriteSheet = sheetTexture;
        spriteAsset.material.SetTexture(ShaderUtilities.ID_MainTex, sheetTexture);

        // With no face info of its own, TMP fits a sprite's height to the font's ascent line;
        // the glyph scale and bearing take it from there to the key size and height above.
        var face = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath).faceInfo;
        float fontUnitsPerPixel = face.pointSize * KeyHeightEm / KeyHeight;
        float glyphScale = fontUnitsPerPixel * KeyCellHeight / face.ascentLine;
        float bearingY = face.capLine * 0.5f / fontUnitsPerPixel + KeyCellHeight * 0.5f;
        float sideBearing = 2f;

        spriteAsset.spriteGlyphTable.Clear();
        spriteAsset.spriteCharacterTable.Clear();
        for (int i = 0; i < KeyIcons.Length; i++)
        {
            int keyWidth = cellWidths[i] - KeyMargin * 2;
            var metrics = new GlyphMetrics(cellWidths[i], KeyCellHeight, sideBearing - KeyMargin, bearingY, keyWidth + sideBearing * 2f);
            var rect = new GlyphRect(cellX[i], 0, cellWidths[i], KeyCellHeight);
            var glyph = new TMP_SpriteGlyph((uint)i, metrics, rect, glyphScale, 0);
            spriteAsset.spriteGlyphTable.Add(glyph);
            spriteAsset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, spriteAsset, glyph) { name = KeyIcons[i] });
        }
        spriteAsset.UpdateLookupTables();
        EditorUtility.SetDirty(spriteAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("[HintPopupSetup] Built " + KeyIconAssetPath + " with keys " + string.Join(", ", KeyIcons) + ".");
    }

    // Scales the key to KeyHeight with a 4x4 sample per sheet pixel, then lays it over its shadow.
    private static Color[] BakeKeyIcon(string key, out int width)
    {
        var source = new Texture2D(2, 2);
        source.LoadImage(File.ReadAllBytes(KeyIconSourceDir + "keyboard_" + key.ToLowerInvariant() + "_outline.png"));
        var bounds = AlphaBounds(source);
        float sourcePerPixel = (float)bounds.height / KeyHeight;
        int keyWidth = Mathf.RoundToInt(bounds.width / sourcePerPixel);
        width = keyWidth + KeyMargin * 2;

        var icon = new float[width * KeyCellHeight];
        for (int y = 0; y < KeyHeight; y++)
            for (int x = 0; x < keyWidth; x++)
            {
                float sum = 0f;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float u = bounds.x + (x + (sx + 0.5f) / 4f) * sourcePerPixel;
                        float v = bounds.y + (y + (sy + 0.5f) / 4f) * sourcePerPixel;
                        sum += source.GetPixelBilinear(u / source.width, v / source.height).a;
                    }
                icon[(y + KeyMargin) * width + x + KeyMargin] = sum / 16f;
            }
        Object.DestroyImmediate(source);

        // Rows run bottom to top, so moving the shadow down reads the icon a few rows higher.
        var shadow = new float[icon.Length];
        for (int y = 0; y + KeyShadowOffset < KeyCellHeight; y++)
            for (int x = 0; x < width; x++)
                shadow[y * width + x] = icon[(y + KeyShadowOffset) * width + x];
        shadow = BoxBlur(shadow, width, 1, 0);
        shadow = BoxBlur(shadow, width, 0, 1);

        var pixels = new Color[icon.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            float iconAlpha = icon[i];
            float shadowAlpha = shadow[i] * KeyShadowColor.a * (1f - iconAlpha);
            float alpha = iconAlpha + shadowAlpha;
            var color = alpha > 0f ? (WarmWhite * iconAlpha + KeyShadowColor * shadowAlpha) / alpha : KeyShadowColor;
            color.a = alpha;
            pixels[i] = color;
        }
        return pixels;
    }

    private static RectInt AlphaBounds(Texture2D texture)
    {
        var pixels = texture.GetPixels32();
        int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
        for (int y = 0; y < texture.height; y++)
            for (int x = 0; x < texture.width; x++)
            {
                if (pixels[y * texture.width + x].a == 0) continue;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
        return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static float[] BoxBlur(float[] source, int width, int stepX, int stepY)
    {
        int height = source.Length / width;
        var result = new float[source.Length];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float sum = 0f;
                for (int k = -KeyShadowBlur; k <= KeyShadowBlur; k++)
                {
                    int sx = x + k * stepX, sy = y + k * stepY;
                    if (sx >= 0 && sx < width && sy >= 0 && sy < height) sum += source[sy * width + sx];
                }
                result[y * width + x] = sum / (KeyShadowBlur * 2 + 1);
            }
        return result;
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, TMP_FontAsset font, float size, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        var underlay = AssetDatabase.LoadAssetAtPath<Material>(UnderlayPath);
        if (underlay != null) text.fontSharedMaterial = underlay;
        text.color = WarmWhite;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static void AddShadow(GameObject go)
    {
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = ShadowColor;
        shadow.effectDistance = new Vector2(0f, -2f);
    }

    private static void ImportSprite(string fileName)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(SpriteDir + fileName);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + fileName);
    }

    private static Transform FindInScene(string name)
    {
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            var found = FindRecursive(root.transform, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Transform FindRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            var found = FindRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
