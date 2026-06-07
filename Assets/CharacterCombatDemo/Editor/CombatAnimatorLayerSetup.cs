using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CombatAnimatorLayerSetup
{
    private const string ControllerPath = "Assets/CharacterCombatDemo/Animators/HeroLocomotionBT.controller";
    private const string MaskPath = "Assets/CharacterCombatDemo/Animators/HeroUpperBody.mask";
    private const string UpperBodyLayerName = "UpperBody";
    private const string BaseLayerName = "Base Layer";
    private const string IdleClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroLocomotion/Clips/Idle.anim";
    private const string Attack1ClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips/LightAttack1.anim";
    private const string Attack2ClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips/LightAttack2.anim";
    private const string Attack3JumpClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips/JumpAttack.anim";
    private const string BlockIdleClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips/Block.anim";
    private const string DodgeRollClipPath = "Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips/DodgeRoll.anim";

    [MenuItem("Tools/Character/Setup UpperBody Attack Layer")]
    public static void SetupUpperBodyAttackLayer()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"AnimatorController not found: {ControllerPath}");
            return;
        }

        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, MaskPath);
        }

        ConfigureUpperBodyMask(mask);

        var layers = controller.layers;
        var layerIndex = -1;
        for (var i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == UpperBodyLayerName)
            {
                layerIndex = i;
                break;
            }
        }

        if (layerIndex < 0)
        {
            Debug.LogError($"Layer '{UpperBodyLayerName}' not found in {ControllerPath}");
            return;
        }

        var layer = layers[layerIndex];
        layer.avatarMask = mask;
        layer.defaultWeight = 1f;
        layer.blendingMode = AnimatorLayerBlendingMode.Override;
        layer.iKPass = false;
        layers[layerIndex] = layer;
        controller.layers = layers;

        RebuildUpperBodyStates(controller, layerIndex);
        RebuildBaseLayerStates(controller);

        EditorUtility.SetDirty(mask);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("UpperBody layer and combat states configured.");
    }

    private static void RebuildBaseLayerStates(AnimatorController controller)
    {
        var dodgeClip = LoadClip(DodgeRollClipPath);
        var attack3JumpClip = LoadClip(Attack3JumpClipPath);
        if (dodgeClip == null || attack3JumpClip == null)
        {
            Debug.LogError("Missing one or more clips for Base Layer setup.");
            return;
        }

        var layers = controller.layers;
        var baseLayerIndex = -1;
        for (var i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == BaseLayerName)
            {
                baseLayerIndex = i;
                break;
            }
        }

        if (baseLayerIndex < 0)
        {
            Debug.LogError($"Layer '{BaseLayerName}' not found in {ControllerPath}");
            return;
        }

        var stateMachine = layers[baseLayerIndex].stateMachine;
        var dodgeRoll = FindOrCreateState(stateMachine, "DodgeRoll");
        var attack3Jump = FindOrCreateState(stateMachine, "LightAttack3Jump");
        dodgeRoll.motion = dodgeClip;
        dodgeRoll.speed = 1f;
        attack3Jump.motion = attack3JumpClip;
        attack3Jump.speed = 1f;
        ClearStateTransitions(dodgeRoll);
        ClearStateTransitions(attack3Jump);
    }

    private static void RebuildUpperBodyStates(AnimatorController controller, int layerIndex)
    {
        var idleClip = LoadClip(IdleClipPath);
        var attack1Clip = LoadClip(Attack1ClipPath);
        var attack2Clip = LoadClip(Attack2ClipPath);
        var blockIdleClip = LoadClip(BlockIdleClipPath);
        var dodgeClip = LoadClip(DodgeRollClipPath);
        if (idleClip == null || attack1Clip == null || attack2Clip == null || blockIdleClip == null || dodgeClip == null)
        {
            Debug.LogError("Missing one or more clips for UpperBody combat setup.");
            return;
        }

        var stateMachine = controller.layers[layerIndex].stateMachine;
        var upperIdle = FindOrCreateState(stateMachine, "UpperIdle");
        var attack1 = FindOrCreateState(stateMachine, "LightAttack1");
        var attack2 = FindOrCreateState(stateMachine, "LightAttack2");
        var blockIdle = FindOrCreateState(stateMachine, "BlockIdle");
        var dodgeRoll = FindOrCreateState(stateMachine, "DodgeRoll");

        upperIdle.motion = idleClip;
        attack1.motion = attack1Clip;
        attack2.motion = attack2Clip;
        blockIdle.motion = blockIdleClip;
        dodgeRoll.motion = dodgeClip;

        stateMachine.defaultState = upperIdle;

        ClearStateTransitions(attack1);
        ClearStateTransitions(attack2);
        ClearStateTransitions(dodgeRoll);
    }

    private static void ClearStateTransitions(AnimatorState state)
    {
        for (var i = state.transitions.Length - 1; i >= 0; i--)
        {
            state.RemoveTransition(state.transitions[i]);
        }
    }

    private static AnimatorState FindOrCreateState(AnimatorStateMachine stateMachine, string name)
    {
        foreach (var childState in stateMachine.states)
        {
            if (childState.state.name == name)
            {
                return childState.state;
            }
        }

        return stateMachine.AddState(name);
    }

    private static AnimationClip LoadClip(string assetPath)
    {
        var subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (var subAsset in subAssets)
        {
            if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }

        return null;
    }

    private static void ConfigureUpperBodyMask(AvatarMask mask)
    {
        for (var i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            var bodyPart = (AvatarMaskBodyPart)i;
            mask.SetHumanoidBodyPartActive(bodyPart, false);
        }

        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
    }
}
