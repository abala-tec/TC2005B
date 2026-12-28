using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices Assets/Images/velma_sprite_death1.png into its animation frames using the
// Sprite Editor data provider API. Frames are detected from transparent column gaps.
// All frames share the same vertical bounds and the same custom pivot so the
// animation does not jitter. Pivot/PPU match the other Velma sprites (center pivot,
// ~1 unit tall) so the feet stay on the floor when switching to this animation.
//
// Editor:  Tools > Sprites > Slice velma death sheet  (also runs automatically if the sheet is unsliced)
// CLI:     Unity.exe -batchmode -quit -projectPath <project> -executeMethod VelmaDeathSlicer.Slice
[InitializeOnLoad]
public static class VelmaDeathSlicer
{
    const string SheetPath = "Assets/Images/velma_sprite_death1.png";
    const byte AlphaThreshold = 20;
    const int GapMaxOpaque = 3;    // a column with <= this many opaque pixels counts as a gap
    const int MinGap = 2;          // gap columns needed to separate two frames
    const int Padding = 4;
    const int MinFrameWidth = 20;
    const float PixelsPerUnit = 400f;
    static readonly Vector2 Pivot = new Vector2(0.5f, 0.45f);

    static VelmaDeathSlicer()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode && NeedsSlicing()) Slice();
        };
    }

    static bool NeedsSlicing()
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null) return false;
        if (importer.spriteImportMode != SpriteImportMode.Multiple) return true;
        return AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().Count() <= 1;
    }

    [MenuItem("Tools/Sprites/Slice velma death sheet")]
    public static void Slice()
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[VelmaDeathSlicer] Texture not found at {SheetPath}");
            return;
        }

        // Read the source PNG at full resolution (independent of import max size).
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(SheetPath));
        int w = tex.width, h = tex.height;
        Color32[] px = tex.GetPixels32();
        Object.DestroyImmediate(tex);

        // Opaque pixel count per column + global vertical bounds (row 0 = bottom in Unity).
        var colCount = new int[w];
        int minY = h, maxY = -1;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (px[y * w + x].a <= AlphaThreshold) continue;
            colCount[x]++;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        if (maxY < 0)
        {
            Debug.LogError($"[VelmaDeathSlicer] {SheetPath} is fully transparent.");
            return;
        }

        // Group non-gap columns into frames.
        var frames = new List<(int start, int end)>();
        int s = -1, last = -1;
        for (int x = 0; x < w; x++)
        {
            if (colCount[x] <= GapMaxOpaque) continue;
            if (s < 0) s = x;
            else if (x - last > MinGap) { frames.Add((s, last)); s = x; }
            last = x;
        }
        if (s >= 0) frames.Add((s, last));
        frames.RemoveAll(f => f.end - f.start + 1 < MinFrameWidth);

        int rectY = Mathf.Max(0, minY - Padding);
        int rectH = Mathf.Min(h, maxY + 1 + Padding) - rectY;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        // Keep existing sprite IDs where names match so references don't break.
        var existing = dataProvider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        string baseName = Path.GetFileNameWithoutExtension(SheetPath);

        var rects = new SpriteRect[frames.Count];
        for (int i = 0; i < frames.Count; i++)
        {
            // Pad, but never into the neighbouring frame.
            int lo = i > 0 ? frames[i - 1].end + 1 : 0;
            int hi = i < frames.Count - 1 ? frames[i + 1].start : w;
            int x0 = Mathf.Max(lo, frames[i].start - Padding);
            int x1 = Mathf.Min(hi, frames[i].end + 1 + Padding);
            string name = $"{baseName}_{i}";
            rects[i] = new SpriteRect
            {
                name = name,
                rect = new Rect(x0, rectY, x1 - x0, rectH),
                alignment = SpriteAlignment.Custom,
                pivot = Pivot,
                border = Vector4.zero,
                spriteID = existing.TryGetValue(name, out var id) ? id : GUID.Generate(),
            };
        }

        dataProvider.SetSpriteRects(rects);

        var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdProvider?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        dataProvider.Apply();
        importer.SaveAndReimport();

        Debug.Log($"[VelmaDeathSlicer] Sliced {SheetPath} into {rects.Length} sprites " +
                  $"(y={rectY}, h={rectH}): " + string.Join(", ", rects.Select(r => $"{r.rect.x}+{r.rect.width}")));
    }
}
