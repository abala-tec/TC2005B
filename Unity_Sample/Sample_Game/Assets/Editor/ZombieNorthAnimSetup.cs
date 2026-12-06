using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Sets up the zombie "walking north" (back view) animation:
//  1. zombie_back_walk2.png: Pixels Per Unit + center pivot so it matches zombie_sprite_walk_1 (same size/position).
//  2. ZombieWalkNorth.anim: filled with the zombie_back_walk2_* sprites (12 fps, loop).
//  3. zombie_sprite_animator.controller: adds the "ZombieWalkNorth" state (S9_EnemigoCilindro plays it by name).
//
// Editor:  Tools > Sprites > Setup zombie north animation  (also runs automatically while not set up)
// CLI:     Unity.exe -batchmode -quit -projectPath <project> -executeMethod ZombieNorthAnimSetup.Setup
[InitializeOnLoad]
public static class ZombieNorthAnimSetup
{
    const string SheetPath = "Assets/Images/zombie_back_walk2.png";
    const string ClipPath = "Assets/Animations/ZombieWalkNorth.anim";
    const string ControllerPath = "Assets/Animations/zombie_sprite_animator.controller";
    const string StateName = "ZombieWalkNorth";
    const float FrameRate = 12f;           // same speed as ZombieWalk (7 frames in 0.5833 s)
    const float PixelsPerUnit = 350f;      // 543 px tall frames -> ~1.55 units, like zombie_sprite_walk_1 (155 px @ 100)

    static ZombieNorthAnimSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode && NeedsSetup()) Setup();
        };
    }

    static bool NeedsSetup()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (clip == null || controller == null || SheetSprites().Length == 0) return false;

        bool clipEmpty = AnimationUtility.GetObjectReferenceCurveBindings(clip).Length == 0;
        bool stateMissing = controller.layers[0].stateMachine.states.All(s => s.state.name != StateName);
        return clipEmpty || stateMissing;
    }

    static Sprite[] SheetSprites()
    {
        return AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>()
            .OrderBy(s => int.Parse(Regex.Match(s.name, @"(\d+)$").Value))
            .ToArray();
    }

    [MenuItem("Tools/Sprites/Setup zombie north animation")]
    public static void Setup()
    {
        FixSheetImport();

        var sprites = SheetSprites();
        if (sprites.Length == 0)
        {
            Debug.LogError($"[ZombieNorthAnimSetup] No sprites in {SheetPath}. Slice it first.");
            return;
        }

        // --- clip ---
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ClipPath);
        }
        clip.frameRate = FrameRate;

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / FrameRate, value = sprites[i] };
        // hold the last frame for its full duration before looping
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length / FrameRate, value = sprites[sprites.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.stopTime = sprites.Length / FrameRate;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        // --- controller state ---
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[ZombieNorthAnimSetup] Controller not found at {ControllerPath}");
            return;
        }
        var sm = controller.layers[0].stateMachine;
        var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == StateName)
                    ?? sm.AddState(StateName, new Vector3(300, 120, 0));
        state.motion = clip;
        EditorUtility.SetDirty(controller);

        AssetDatabase.SaveAssets();
        Debug.Log($"[ZombieNorthAnimSetup] {ClipPath}: {sprites.Length} frames ({string.Join(", ", sprites.Select(s => s.name))}); state '{StateName}' in {ControllerPath}.");
    }

    // Same size and pivot as zombie_sprite_walk_1 so the zombie doesn't jump when turning north.
    static void FixSheetImport()
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null) return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        var rects = dp.GetSpriteRects();
        foreach (var r in rects)
        {
            r.alignment = SpriteAlignment.Center;
            r.pivot = new Vector2(0.5f, 0.5f);
        }
        dp.SetSpriteRects(rects);
        dp.Apply();

        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.SaveAndReimport();
    }
}
