using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices the zombie back-walk sprite sheets into animation frames using the
// Sprite Editor data provider API (same data the Sprite Editor window writes).
// Frames are detected from the alpha channel (like Sprite Editor "Automatic" slicing),
// with optional manual cuts where frames touch. All frames of a sheet share the same
// vertical bounds and a bottom-center pivot so the animation does not jitter.
//
// Editor:  Tools > Sprites > Slice zombie back walk sheets  (also runs automatically for unsliced sheets)
// CLI:     Unity.exe -batchmode -quit -projectPath <project> -executeMethod ZombieBackWalkSlicer.Slice
[InitializeOnLoad]
public static class ZombieBackWalkSlicer
{
    class Sheet
    {
        public string path;
        public int gapMaxOpaque;   // a column with <= this many opaque pixels counts as a gap
        public int minGap;         // gap columns needed to separate two frames
        public int[] manualCuts;   // extra cut columns where frames touch
    }

    static readonly Sheet[] Sheets =
    {
        new Sheet { path = "Assets/Images/zombie_back_walk1.png", gapMaxOpaque = 0, minGap = 10, manualCuts = new int[0] },
        new Sheet { path = "Assets/Images/zombie_back_walk2.png", gapMaxOpaque = 8, minGap = 1,  manualCuts = new[] { 394, 1680 } },
    };

    const byte AlphaThreshold = 20;
    const int Padding = 4;
    const int MinFrameWidth = 20;

    static ZombieBackWalkSlicer()
    {
        EditorApplication.delayCall += SliceUnsliced;
    }

    class Postprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Any(p => Sheets.Any(s => s.path == p)))
                EditorApplication.delayCall += SliceUnsliced;
        }
    }

    static void SliceUnsliced()
    {
        if (Application.isBatchMode) return;
        foreach (var sheet in Sheets)
            if (NeedsSlicing(sheet.path))
                SliceSheet(sheet);
    }

    static bool NeedsSlicing(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return false;
        if (importer.spriteImportMode != SpriteImportMode.Multiple) return true;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() <= 1;
    }

    [MenuItem("Tools/Sprites/Slice zombie back walk sheets")]
    public static void Slice()
    {
        foreach (var sheet in Sheets)
            SliceSheet(sheet);
    }

    static void SliceSheet(Sheet sheet)
    {
        string path = sheet.path;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[ZombieBackWalkSlicer] Texture not found at {path}");
            return;
        }

        // Read the source PNG at full resolution (independent of import max size).
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(path));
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
            Debug.LogError($"[ZombieBackWalkSlicer] {path} is fully transparent.");
            return;
        }

        var isGap = new bool[w];
        for (int x = 0; x < w; x++) isGap[x] = colCount[x] <= sheet.gapMaxOpaque;
        foreach (int c in sheet.manualCuts)
            if (c >= 0 && c < w) isGap[c] = true;

        // Group non-gap columns into frames.
        var frames = new List<(int start, int end)>();
        int s = -1, last = -1;
        for (int x = 0; x < w; x++)
        {
            if (isGap[x]) continue;
            if (s < 0) s = x;
            else if (x - last > sheet.minGap) { frames.Add((s, last)); s = x; }
            last = x;
        }
        if (s >= 0) frames.Add((s, last));
        frames.RemoveAll(f => f.end - f.start + 1 < MinFrameWidth);

        int rectY = Mathf.Max(0, minY - Padding);
        int rectH = Mathf.Min(h, maxY + 1 + Padding) - rectY;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        // Keep existing sprite IDs where names match so references don't break.
        var existing = dataProvider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        string baseName = Path.GetFileNameWithoutExtension(path);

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
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
                border = Vector4.zero,
                spriteID = existing.TryGetValue(name, out var id) ? id : GUID.Generate(),
            };
        }

        dataProvider.SetSpriteRects(rects);

        var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdProvider?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        dataProvider.Apply();
        importer.SaveAndReimport();

        Debug.Log($"[ZombieBackWalkSlicer] Sliced {path} into {rects.Length} sprites " +
                  $"(y={rectY}, h={rectH}): " + string.Join(", ", rects.Select(r => $"{r.rect.x}+{r.rect.width}")));
    }
}
