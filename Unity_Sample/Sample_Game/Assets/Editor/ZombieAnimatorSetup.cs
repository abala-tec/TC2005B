using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Wires zombie_sprite_animator.controller so the Animator (not code) picks the zombie animation:
//  - int   "Direccion":     0 = side, 1 = north (ZombieWalkNorth), 2 = south (ZombieWalkSouth)
//  - bool  "Persiguiendo":  side + chasing -> ZombieRun (zombie_sprite_run_1), side + patrolling -> ZombieWalk
//  - float "VelocidadAnim": speed multiplier of ZombieWalkNorth / ZombieWalkSouth (they have no run version,
//                           so they just play faster while chasing)
//  - Any State -> each state when its conditions match (no exit time, 0 duration, no self-transition)
// S9_EnemigoCilindro only sets these parameters.
//
// Editor:  Tools > Sprites > Setup zombie animator  (also runs automatically while not set up)
// CLI:     Unity.exe -batchmode -quit -projectPath <project> -executeMethod ZombieAnimatorSetup.Setup
[InitializeOnLoad]
public static class ZombieAnimatorSetup
{
    const string ControllerPath = "Assets/Animations/zombie_sprite_animator.controller";
    const string RunClipPath = "Assets/Animations/ZombieRun.anim";
    const string Direccion = "Direccion";
    const string Persiguiendo = "Persiguiendo";
    const string VelocidadAnim = "VelocidadAnim";

    const string Walk = "ZombieWalk", Run = "ZombieRun", North = "ZombieWalkNorth", South = "ZombieWalkSouth";
    static readonly string[] AllStates = { Walk, Run, North, South };
    static readonly string[] SpeedScaledStates = { North, South };

    static ZombieAnimatorSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode && NeedsSetup()) Setup();
        };
    }

    static bool NeedsSetup()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) return false;
        var sm = controller.layers[0].stateMachine;
        if (new[] { Walk, North, South }.Any(n => FindState(sm, n) == null)) return false;   // walk states not created yet
        if (FindState(sm, Run) == null) return true;
        if (new[] { Direccion, Persiguiendo, VelocidadAnim }.Any(p => controller.parameters.All(cp => cp.name != p))) return true;
        if (SpeedScaledStates.Any(n => !FindState(sm, n).speedParameterActive)) return true;
        return AllStates.Any(n => FindTransition(sm, n) == null);
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        return sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
    }

    static AnimatorStateTransition FindTransition(AnimatorStateMachine sm, string stateName)
    {
        return sm.anyStateTransitions.FirstOrDefault(t => t.destinationState != null && t.destinationState.name == stateName);
    }

    static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type, float defaultFloat = 0f)
    {
        if (controller.parameters.Any(p => p.name == name)) return;
        controller.AddParameter(new AnimatorControllerParameter { name = name, type = type, defaultFloat = defaultFloat });
    }

    [MenuItem("Tools/Sprites/Setup zombie animator")]
    public static void Setup()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[ZombieAnimatorSetup] Controller not found at {ControllerPath}");
            return;
        }

        EnsureParameter(controller, Direccion, AnimatorControllerParameterType.Int);
        EnsureParameter(controller, Persiguiendo, AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, VelocidadAnim, AnimatorControllerParameterType.Float, 1f);

        var sm = controller.layers[0].stateMachine;

        // run state (side view while chasing)
        if (FindState(sm, Run) == null)
        {
            var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunClipPath);
            if (runClip == null)
            {
                Debug.LogError($"[ZombieAnimatorSetup] Run clip not found at {RunClipPath}");
                return;
            }
            sm.AddState(Run, new Vector3(300, 320, 0)).motion = runClip;
        }

        foreach (var name in AllStates)
        {
            if (FindState(sm, name) == null)
            {
                Debug.LogError($"[ZombieAnimatorSetup] State '{name}' not found in {ControllerPath}");
                return;
            }
        }

        // north / south: same clips, faster while chasing
        foreach (var name in SpeedScaledStates)
        {
            var st = FindState(sm, name);
            st.speedParameterActive = true;
            st.speedParameter = VelocidadAnim;
        }

        SetTransition(sm, Walk, t =>
        {
            t.AddCondition(AnimatorConditionMode.Equals, 0, Direccion);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, Persiguiendo);
        });
        SetTransition(sm, Run, t =>
        {
            t.AddCondition(AnimatorConditionMode.Equals, 0, Direccion);
            t.AddCondition(AnimatorConditionMode.If, 0, Persiguiendo);
        });
        SetTransition(sm, North, t => t.AddCondition(AnimatorConditionMode.Equals, 1, Direccion));
        SetTransition(sm, South, t => t.AddCondition(AnimatorConditionMode.Equals, 2, Direccion));

        sm.defaultState = FindState(sm, Walk);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[ZombieAnimatorSetup] {ControllerPath}: parameters {Direccion}/{Persiguiendo}/{VelocidadAnim}; " +
                  $"Any State -> {Walk} (dir 0, !chasing), {Run} (dir 0, chasing), {North} (dir 1), {South} (dir 2); " +
                  $"{North}/{South} speed x {VelocidadAnim}.");
    }

    static void SetTransition(AnimatorStateMachine sm, string stateName, System.Action<AnimatorStateTransition> addConditions)
    {
        var t = FindTransition(sm, stateName) ?? sm.AddAnyStateTransition(FindState(sm, stateName));
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0f;
        t.offset = 0f;
        t.canTransitionToSelf = false;   // otherwise the clip restarts every frame
        foreach (var c in t.conditions.ToArray()) t.RemoveCondition(c);
        addConditions(t);
    }
}
