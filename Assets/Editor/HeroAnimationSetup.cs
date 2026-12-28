using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class HeroAnimationSetup
{
    const string Ual1Path = "Assets/Animations/Quaternius/UAL1_Standard.fbx";
    const string Ual2Path = "Assets/Animations/Quaternius/UAL2_Standard.fbx";
    const string KayKitPath = "Assets/Animations/KayKit/Rig_Medium_CombatRanged.fbx";
    const string ControllerPath = "Assets/Resources/HeroAnimator.controller";
    const string StampPath = "Assets/Resources/HeroAnimator.stamp.txt";
    const string Stamp = "hero-anim-v3";

    static int retries;

    static HeroAnimationSetup()
    {
        EditorApplication.delayCall += EnsureReady;
    }

    [MenuItem("Roguelite/Setup Hero Animations")]
    public static void EnsureReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (!File.Exists(Ual1Path) || !File.Exists(Ual2Path) || !File.Exists(KayKitPath))
            return;

        bool waiting = false;
        waiting |= !ConfigureModel(Ual1Path, UalHumanBones());
        waiting |= !ConfigureModel(Ual2Path, UalHumanBones());
        waiting |= !ConfigureModel(KayKitPath, KayKitHumanBones());
        if (waiting)
        {
            Retry();
            return;
        }

        if (!BuildController())
            Retry();
        else
            retries = 0;
    }

    static void Retry()
    {
        if (retries++ > 30)
        {
            Debug.LogWarning("Hero animation setup is still waiting on FBX import.");
            return;
        }

        EditorApplication.delayCall += EnsureReady;
    }

    static bool ConfigureModel(string path, HumanBone[] bones)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
            return false;

        bool dirty = importer.animationType != ModelImporterAnimationType.Human
            || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
            || !importer.importAnimation
            || importer.optimizeGameObjects
            || NeedsClipSetup(importer)
            || NeedsBoneMap(importer, bones);

        if (!dirty)
            return importer.clipAnimations != null && importer.clipAnimations.Length > 0
                || importer.defaultClipAnimations != null && importer.defaultClipAnimations.Length > 0;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Optimal;

        var description = importer.humanDescription;
        description.human = bones;
        description.hasTranslationDoF = false;
        importer.humanDescription = description;

        var sourceClips = importer.defaultClipAnimations;
        if (sourceClips == null || sourceClips.Length == 0)
            sourceClips = importer.clipAnimations;

        if (sourceClips != null && sourceClips.Length > 0)
        {
            for (int i = 0; i < sourceClips.Length; i++)
            {
                var clip = sourceClips[i];
                clip.loopTime = ShouldLoop(clip.name);
                clip.loopPose = clip.loopTime;
                clip.rotationOffset = path == KayKitPath ? 180f : 0f;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
                sourceClips[i] = clip;
            }

            importer.clipAnimations = sourceClips;
        }

        importer.SaveAndReimport();
        return false;
    }

    static bool NeedsClipSetup(ModelImporter importer)
    {
        var clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            return true;

        foreach (var clip in clips)
        {
            if (clip.loopTime != ShouldLoop(clip.name))
                return true;
            if (!clip.lockRootPositionXZ || !clip.lockRootRotation)
                return true;
            float expectedOffset = importer.assetPath == KayKitPath ? 180f : 0f;
            if (!Mathf.Approximately(clip.rotationOffset, expectedOffset))
                return true;
        }

        return false;
    }

    static bool NeedsBoneMap(ModelImporter importer, HumanBone[] bones)
    {
        var current = importer.humanDescription.human;
        if (current == null || current.Length != bones.Length)
            return true;

        for (int i = 0; i < bones.Length; i++)
        {
            if (current[i].boneName != bones[i].boneName || current[i].humanName != bones[i].humanName)
                return true;
        }

        return false;
    }

    static bool ShouldLoop(string clipName)
    {
        string name = ShortName(clipName);
        return name.Contains("Loop")
            || name.Contains("Idle")
            || name.Contains("Walk")
            || name.Contains("Jog")
            || name.Contains("Sprint")
            || name == "Sword_Block"
            || name == "Ranged_Bow_Aiming_Idle";
    }

    static bool BuildController()
    {
        var meleeIdle = FindClip(Ual1Path, "Sword_Idle") ?? FindClip(Ual1Path, "Idle_Loop");
        var walk = FindClip(Ual1Path, "Walk_Loop");
        var jog = FindClip(Ual1Path, "Jog_Fwd_Loop") ?? FindClip(Ual1Path, "Sprint_Loop");
        var slash1 = FindClip(Ual2Path, "Sword_Regular_A") ?? FindClip(Ual1Path, "Sword_Attack");
        var slash2 = FindClip(Ual2Path, "Sword_Regular_B") ?? slash1;
        var slash3 = FindClip(Ual2Path, "Sword_Regular_C") ?? slash1;
        var swordBlock = FindClip(Ual2Path, "Sword_Block") ?? meleeIdle;
        var shieldBlock = FindClip(Ual2Path, "Idle_Shield_Loop") ?? swordBlock;
        var hit = FindClip(Ual1Path, "Hit_Chest") ?? FindClip(Ual2Path, "Hit_Knockback");
        var death = FindClip(Ual1Path, "Death01");
        var bowIdle = FindClip(KayKitPath, "Ranged_Bow_Idle") ?? FindClip(KayKitPath, "Ranged_Bow_Aiming_Idle") ?? meleeIdle;
        var bowShot = FindClip(KayKitPath, "Ranged_Bow_Release")
            ?? FindClip(KayKitPath, "Ranged_2H_Shoot")
            ?? FindClip(Ual1Path, "Spell_Simple_Shoot")
            ?? FindClip(Ual1Path, "Pistol_Shoot");

        if (meleeIdle == null || walk == null || jog == null || slash1 == null || bowShot == null || death == null)
            return false;

        if (File.Exists(ControllerPath) && File.Exists(StampPath) && File.ReadAllText(StampPath).Trim() == Stamp)
            return true;

        Directory.CreateDirectory("Assets/Resources");
        if (File.Exists(ControllerPath))
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Combo", AnimatorControllerParameterType.Int);
        controller.AddParameter("Block", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Ranged", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Shield", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

        var layers = controller.layers;
        layers[0].iKPass = true;
        controller.layers = layers;

        var root = controller.layers[0].stateMachine;
        var meleeMove = AddBlendState(controller, root, "MeleeMove", meleeIdle, walk, jog);
        var rangedMove = AddBlendState(controller, root, "RangedMove", bowIdle, walk, jog);
        var slashA = AddClipState(root, "Slash1", slash1);
        var slashB = AddClipState(root, "Slash2", slash2);
        var slashC = AddClipState(root, "Slash3", slash3);
        var bow = AddClipState(root, "BowShot", bowShot);
        var block = AddClipState(root, "Block", swordBlock);
        var shield = AddClipState(root, "ShieldBlock", shieldBlock);
        var hitState = hit != null ? AddClipState(root, "Hit", hit) : null;
        var deathState = AddClipState(root, "Death", death);

        root.defaultState = meleeMove;

        AddBoolTransition(meleeMove, rangedMove, "Ranged", true);
        AddBoolTransition(rangedMove, meleeMove, "Ranged", false);

        AddAttackTransition(root, slashA, 1, false);
        AddAttackTransition(root, slashB, 2, false);
        AddAttackTransition(root, slashC, 3, false);
        AddAttackTransition(root, bow, 0, true);

        AddExitTransition(slashA, meleeMove, rangedMove);
        AddExitTransition(slashB, meleeMove, rangedMove);
        AddExitTransition(slashC, meleeMove, rangedMove);
        AddExitTransition(bow, meleeMove, rangedMove);

        var toBlock = root.AddAnyStateTransition(block);
        ConfigureInstant(toBlock);
        toBlock.AddCondition(AnimatorConditionMode.If, 0f, "Block");
        toBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Shield");
        toBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

        var toShield = root.AddAnyStateTransition(shield);
        ConfigureInstant(toShield);
        toShield.AddCondition(AnimatorConditionMode.If, 0f, "Block");
        toShield.AddCondition(AnimatorConditionMode.If, 0f, "Shield");
        toShield.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

        var blockToMelee = block.AddTransition(meleeMove);
        ConfigureInstant(blockToMelee);
        blockToMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
        blockToMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Ranged");
        var shieldToMelee = shield.AddTransition(meleeMove);
        ConfigureInstant(shieldToMelee);
        shieldToMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
        shieldToMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Ranged");
        var blockToRanged = block.AddTransition(rangedMove);
        ConfigureInstant(blockToRanged);
        blockToRanged.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
        blockToRanged.AddCondition(AnimatorConditionMode.If, 0f, "Ranged");
        var shieldToRanged = shield.AddTransition(rangedMove);
        ConfigureInstant(shieldToRanged);
        shieldToRanged.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
        shieldToRanged.AddCondition(AnimatorConditionMode.If, 0f, "Ranged");

        if (hitState != null)
        {
            var toHit = root.AddAnyStateTransition(hitState);
            ConfigureInstant(toHit);
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            AddExitTransition(hitState, meleeMove, rangedMove);
        }

        var toDeath = root.AddAnyStateTransition(deathState);
        ConfigureInstant(toDeath);
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

        EditorUtility.SetDirty(controller);
        File.WriteAllText(StampPath, Stamp);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Hero Animator Controller built with shared locomotion, slashes, bow, block, hit, and death.");
        return true;
    }

    static AnimatorState AddBlendState(AnimatorController controller, AnimatorStateMachine root, string name, AnimationClip idle, AnimationClip walk, AnimationClip jog)
    {
        var tree = new BlendTree
        {
            name = name,
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 0.42f);
        tree.AddChild(jog, 1f);
        AssetDatabase.AddObjectToAsset(tree, controller);

        var state = root.AddState(name);
        state.motion = tree;
        state.writeDefaultValues = true;
        return state;
    }

    static AnimatorState AddClipState(AnimatorStateMachine root, string name, AnimationClip clip)
    {
        var state = root.AddState(name);
        state.motion = clip;
        state.writeDefaultValues = true;
        return state;
    }

    static void AddAttackTransition(AnimatorStateMachine root, AnimatorState target, int combo, bool ranged)
    {
        var transition = root.AddAnyStateTransition(target);
        ConfigureInstant(transition);
        transition.canTransitionToSelf = true;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        transition.AddCondition(ranged ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "Ranged");
        transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
        if (!ranged)
            transition.AddCondition(AnimatorConditionMode.Equals, combo, "Combo");
    }

    static void AddExitTransition(AnimatorState from, AnimatorState meleeMove, AnimatorState rangedMove)
    {
        var toMelee = from.AddTransition(meleeMove);
        toMelee.hasExitTime = true;
        toMelee.exitTime = 0.88f;
        toMelee.duration = 0.08f;
        toMelee.hasFixedDuration = true;
        toMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Ranged");
        toMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");

        var toRanged = from.AddTransition(rangedMove);
        toRanged.hasExitTime = true;
        toRanged.exitTime = 0.88f;
        toRanged.duration = 0.08f;
        toRanged.hasFixedDuration = true;
        toRanged.AddCondition(AnimatorConditionMode.If, 0f, "Ranged");
        toRanged.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
    }

    static void AddBoolTransition(AnimatorState from, AnimatorState to, string parameter, bool value)
    {
        var transition = from.AddTransition(to);
        ConfigureInstant(transition);
        transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
    }

    static void ConfigureInstant(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.duration = 0.06f;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;
    }

    static AnimationClip FindClip(string fbxPath, string clipName)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            var clip = asset as AnimationClip;
            if (clip == null || clip.name.StartsWith("__preview__"))
                continue;
            if (ShortName(clip.name) == clipName)
                return clip;
        }

        return null;
    }

    static string ShortName(string clipName)
    {
        int split = clipName.LastIndexOf('|');
        return split >= 0 ? clipName.Substring(split + 1) : clipName;
    }

    static HumanBone[] UalHumanBones()
    {
        return new[]
        {
            Bone("pelvis", "Hips"),
            Bone("spine_01", "Spine"),
            Bone("spine_02", "Chest"),
            Bone("spine_03", "UpperChest"),
            Bone("neck_01", "Neck"),
            Bone("Head", "Head"),
            Bone("clavicle_l", "LeftShoulder"),
            Bone("upperarm_l", "LeftUpperArm"),
            Bone("lowerarm_l", "LeftLowerArm"),
            Bone("hand_l", "LeftHand"),
            Bone("clavicle_r", "RightShoulder"),
            Bone("upperarm_r", "RightUpperArm"),
            Bone("lowerarm_r", "RightLowerArm"),
            Bone("hand_r", "RightHand"),
            Bone("thigh_l", "LeftUpperLeg"),
            Bone("calf_l", "LeftLowerLeg"),
            Bone("foot_l", "LeftFoot"),
            Bone("ball_l", "LeftToes"),
            Bone("thigh_r", "RightUpperLeg"),
            Bone("calf_r", "RightLowerLeg"),
            Bone("foot_r", "RightFoot"),
            Bone("ball_r", "RightToes")
        };
    }

    static HumanBone[] KayKitHumanBones()
    {
        return new[]
        {
            Bone("hips", "Hips"),
            Bone("spine", "Spine"),
            Bone("chest", "Chest"),
            Bone("head", "Head"),
            Bone("upperarm.l", "LeftUpperArm"),
            Bone("lowerarm.l", "LeftLowerArm"),
            Bone("hand.l", "LeftHand"),
            Bone("upperarm.r", "RightUpperArm"),
            Bone("lowerarm.r", "RightLowerArm"),
            Bone("hand.r", "RightHand"),
            Bone("upperleg.l", "LeftUpperLeg"),
            Bone("lowerleg.l", "LeftLowerLeg"),
            Bone("foot.l", "LeftFoot"),
            Bone("toes.l", "LeftToes"),
            Bone("upperleg.r", "RightUpperLeg"),
            Bone("lowerleg.r", "RightLowerLeg"),
            Bone("foot.r", "RightFoot"),
            Bone("toes.r", "RightToes")
        };
    }

    static HumanBone Bone(string boneName, string humanName)
    {
        return new HumanBone
        {
            boneName = boneName,
            humanName = humanName,
            limit = new HumanLimit { useDefaultValues = true }
        };
    }
}
