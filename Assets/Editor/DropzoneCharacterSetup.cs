using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// DROPZONE: LAST STAND - Builds held weapon models, Animator Controller, HitZones, PlayerVisual, and Bot.prefab.
public static class DropzoneCharacterSetup
{
    const string CharacterFbxPath = "Assets/Art/character/X Bot.fbx";
    const string AnimationFolder = "Assets/Art/Animation";
    const string ControllerPath = "Assets/Animations/PlayerAnimator.controller";
    const string MaskPath = "Assets/Animations/UpperBodyMask.mask";
    const string BotPrefabPath = "Assets/Prefabs/Bot.prefab";

    struct ClipMatch
    {
        public string keyword;
        public string fbxPath;
        public AnimationClip clip;
    }

    [MenuItem("Dropzone/Create Character Test")]
    public static void CreateCharacterTest()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Create Character Test");
        int undoGroup = Undo.GetCurrentGroup();

        EnsureFolder("Assets/Animations");
        EnsureFolder("Assets/Prefabs/Weapons");

        // 1. Discover & configure animation clips
        List<ClipMatch> matches = DiscoverAndConfigureClips(out List<string> missingKeywords);

        // 2. Build UpperBody AvatarMask & PlayerAnimator.controller
        AvatarMask upperMask = CreateOrUpdateUpperBodyMask();
        AnimatorController controller = CreateOrUpdateAnimatorController(matches, upperMask);

        // 3. Build held weapon prefabs & wire WeaponData assets
        BuildHeldWeaponPrefabsAndWireData();

        // 4. Rebuild PlayerVisual, WeaponSocket, and HitZones on player in active scene
        SetupPlayerInScene(controller);

        // 5. Rebuild Bot.prefab with X Bot, tint, PlayerAnimator, WeaponSocket, and HitZones
        RebuildBotPrefab(controller);

        // 6. Re-run ArenaBotSpawner refresh if BotTestArena exists so scene uses updated Bot.prefab
        BotSpawner spawner = Object.FindAnyObjectByType<BotSpawner>();
        if (spawner != null)
        {
            Undo.RecordObject(spawner, "Update BotSpawner Prefab");
            spawner.botPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BotPrefabPath);
            EditorUtility.SetDirty(spawner);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        // 7. Log detailed summary
        LogCharacterTestSummary(matches, missingKeywords, controller);
    }

    static List<ClipMatch> DiscoverAndConfigureClips(out List<string> missingKeywords)
    {
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { AnimationFolder });
        List<string> fbxPaths = new List<string>(guids.Length);
        for (int i = 0; i < guids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                fbxPaths.Add(p);
        }

        var specs = new (string keyword, string[] searchTerms, bool loop)[]
        {
            ("idle",         new[] { "idle" }, true),
            ("walk",         new[] { "walking" }, true),
            ("run",          new[] { "run" }, true),
            ("backward",     new[] { "backward" }, true),
            ("strafe left",  new[] { "left strafe" }, true),
            ("strafe right", new[] { "right strafe" }, true),
            ("jump",         new[] { "jump" }, false),
            ("fall",         new[] { "falling", "fall" }, true),
            ("land",         new[] { "landing", "land" }, false),
            ("aim",          new[] { "rifle idle", "aim" }, true),
            ("fire",         new[] { "firing", "fire" }, false),
            ("reload",       new[] { "reload" }, false),
            ("death",        new[] { "death" }, false),
        };

        List<ClipMatch> results = new List<ClipMatch>(specs.Length);
        missingKeywords = new List<string>();

        foreach (var spec in specs)
        {
            string matchedPath = FindMatchingFbx(fbxPaths, spec.searchTerms, spec.keyword == "idle");
            if (string.IsNullOrEmpty(matchedPath))
            {
                missingKeywords.Add(spec.keyword);
                results.Add(new ClipMatch { keyword = spec.keyword, fbxPath = null, clip = null });
                continue;
            }

            ConfigureLoopIfNeeded(matchedPath, spec.loop);
            AnimationClip clip = LoadFirstClipFromFbx(matchedPath);
            if (clip == null)
                missingKeywords.Add(spec.keyword);

            results.Add(new ClipMatch { keyword = spec.keyword, fbxPath = matchedPath, clip = clip });
        }

        return results;
    }

    static string FindMatchingFbx(List<string> paths, string[] terms, bool excludeRifleIdle)
    {
        for (int t = 0; t < terms.Length; t++)
        {
            string term = terms[t];
            for (int i = 0; i < paths.Count; i++)
            {
                string fileName = Path.GetFileNameWithoutExtension(paths[i]).ToLowerInvariant();
                if (excludeRifleIdle && fileName.Contains("rifle"))
                    continue;
                if (term == "walking" && (fileName.Contains("backward") || fileName.Contains("strafe")))
                    continue;
                if (fileName.Contains(term))
                    return paths[i];
            }
        }
        return null;
    }

    static void ConfigureLoopIfNeeded(string fbxPath, bool shouldLoop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;

        if (clips == null || clips.Length == 0)
            return;

        bool changed = false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].loopTime != shouldLoop || !clips[i].lockRootRotation || !clips[i].lockRootHeightY)
            {
                clips[i].loopTime = shouldLoop;
                clips[i].lockRootRotation = true;
                clips[i].keepOriginalOrientation = true;
                clips[i].lockRootHeightY = true;
                clips[i].keepOriginalPositionY = true;
                changed = true;
            }
        }

        if (changed)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    static AnimationClip LoadFirstClipFromFbx(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    static AvatarMask CreateOrUpdateUpperBodyMask()
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, MaskPath);
        }

        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, false);

        EditorUtility.SetDirty(mask);
        return mask;
    }

    static AnimatorController CreateOrUpdateAnimatorController(List<ClipMatch> matches, AvatarMask upperMask)
    {
        if (File.Exists(ControllerPath))
            AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        // Add parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        var isGroundedParam = new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true };
        controller.AddParameter(isGroundedParam);
        controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsReloading", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("WeaponType", AnimatorControllerParameterType.Int);
        controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

        AnimationClip GetClip(string kw)
        {
            for (int i = 0; i < matches.Count; i++)
            {
                if (matches[i].keyword == kw)
                    return matches[i].clip;
            }
            return null;
        }

        // --- Base Layer (Layer 0) ---
        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;

        BlendTree locoTree;
        AnimatorState locoState = controller.CreateBlendTreeInController("Locomotion", out locoTree, 0);
        locoTree.blendType = BlendTreeType.FreeformDirectional2D;
        locoTree.blendParameter = "MoveX";
        locoTree.blendParameterY = "MoveY";

        locoTree.AddChild(GetClip("idle"), new Vector2(0f, 0f));
        locoTree.AddChild(GetClip("walk"), new Vector2(0f, 0.5f));
        locoTree.AddChild(GetClip("run"), new Vector2(0f, 1f));
        locoTree.AddChild(GetClip("backward"), new Vector2(0f, -1f));
        locoTree.AddChild(GetClip("strafe left"), new Vector2(-1f, 0f));
        locoTree.AddChild(GetClip("strafe right"), new Vector2(1f, 0f));
        baseSm.defaultState = locoState;

        AnimatorState jumpState = baseSm.AddState("Jump", new Vector3(320f, -80f, 0f));
        jumpState.motion = GetClip("jump");

        AnimatorState fallState = baseSm.AddState("Fall", new Vector3(560f, 20f, 0f));
        fallState.motion = GetClip("fall");

        AnimatorState landState = baseSm.AddState("Land", new Vector3(320f, 120f, 0f));
        landState.motion = GetClip("land");

        AnimatorState deathState = baseSm.AddState("Death", new Vector3(60f, 220f, 0f));
        deathState.motion = GetClip("death");

        // Locomotion -> Jump
        var locoToJump = locoState.AddTransition(jumpState);
        locoToJump.hasExitTime = false;
        locoToJump.duration = 0.1f;
        locoToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        locoToJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VerticalVelocity");

        // Locomotion -> Fall
        var locoToFall = locoState.AddTransition(fallState);
        locoToFall.hasExitTime = false;
        locoToFall.duration = 0.15f;
        locoToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        locoToFall.AddCondition(AnimatorConditionMode.Less, 0.11f, "VerticalVelocity");

        // Jump -> Fall
        var jumpToFall = jumpState.AddTransition(fallState);
        jumpToFall.hasExitTime = false;
        jumpToFall.duration = 0.15f;
        jumpToFall.AddCondition(AnimatorConditionMode.Less, 0.1f, "VerticalVelocity");

        // Jump -> Land
        var jumpToLand = jumpState.AddTransition(landState);
        jumpToLand.hasExitTime = false;
        jumpToLand.duration = 0.08f;
        jumpToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        // Fall -> Land
        var fallToLand = fallState.AddTransition(landState);
        fallToLand.hasExitTime = false;
        fallToLand.duration = 0.08f;
        fallToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        // Land -> Locomotion (exit time allowed on landing)
        var landToLoco = landState.AddTransition(locoState);
        landToLoco.hasExitTime = true;
        landToLoco.exitTime = 0.7f;
        landToLoco.duration = 0.15f;

        // AnyState -> Death (cannot be left)
        var anyToDeath = baseSm.AddAnyStateTransition(deathState);
        anyToDeath.hasExitTime = false;
        anyToDeath.duration = 0.1f;
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

        // --- UpperBody Layer (Layer 1) ---
        controller.AddLayer("UpperBody");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].defaultWeight = 1f;
        layers[1].avatarMask = upperMask;
        controller.layers = layers;

        AnimatorStateMachine upperSm = controller.layers[1].stateMachine;
        AnimatorState aimState = upperSm.AddState("Aim", new Vector3(260f, 40f, 0f));
        aimState.motion = GetClip("aim");
        upperSm.defaultState = aimState;

        AnimatorState fireState = upperSm.AddState("Fire", new Vector3(520f, -40f, 0f));
        fireState.motion = GetClip("fire");

        AnimatorState reloadState = upperSm.AddState("Reload", new Vector3(520f, 120f, 0f));
        reloadState.motion = GetClip("reload");

        // Aim -> Fire
        var aimToFire = aimState.AddTransition(fireState);
        aimToFire.hasExitTime = false;
        aimToFire.duration = 0.05f;
        aimToFire.AddCondition(AnimatorConditionMode.If, 0f, "Fire");

        // Fire -> Aim
        var fireToAim = fireState.AddTransition(aimState);
        fireToAim.hasExitTime = true;
        fireToAim.exitTime = 0.85f;
        fireToAim.duration = 0.1f;

        // Aim -> Reload
        var aimToReload = aimState.AddTransition(reloadState);
        aimToReload.hasExitTime = false;
        aimToReload.duration = 0.1f;
        aimToReload.AddCondition(AnimatorConditionMode.If, 0f, "IsReloading");

        // Reload -> Aim
        var reloadToAim = reloadState.AddTransition(aimState);
        reloadToAim.hasExitTime = false;
        reloadToAim.duration = 0.1f;
        reloadToAim.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsReloading");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static void BuildHeldWeaponPrefabsAndWireData()
    {
        GameObject arPrefab = CreateHeldGunPrefab(
            "Held_RangerAR",
            "Assets/Prefabs/Weapons/Held_RangerAR.prefab",
            "Assets/Materials/Pickup_RangerARMat.mat",
            bodyScale: new Vector3(0.08f, 0.11f, 0.55f),
            barrelLength: 0.35f);

        GameObject smgPrefab = CreateHeldGunPrefab(
            "Held_ViperSMG",
            "Assets/Prefabs/Weapons/Held_ViperSMG.prefab",
            "Assets/Materials/Pickup_ViperSMGMat.mat",
            bodyScale: new Vector3(0.07f, 0.1f, 0.36f),
            barrelLength: 0.22f);

        GameObject sgPrefab = CreateHeldGunPrefab(
            "Held_HammerShotgun",
            "Assets/Prefabs/Weapons/Held_HammerShotgun.prefab",
            "Assets/Materials/Pickup_HammerShotgunMat.mat",
            bodyScale: new Vector3(0.09f, 0.12f, 0.68f),
            barrelLength: 0.42f);

        WireWeaponData("Assets/Data/RangerAR.asset", 1, arPrefab);
        WireWeaponData("Assets/Data/ViperSMG.asset", 2, smgPrefab);
        WireWeaponData("Assets/Data/HammerShotgun.asset", 3, sgPrefab);
    }

    static GameObject CreateHeldGunPrefab(string name, string prefabPath, string matPath, Vector3 bodyScale, float barrelLength)
    {
        Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Material darkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BotGunMat.mat");

        GameObject root = new GameObject(name);

        // Receiver body
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = bodyScale;
        body.transform.localPosition = new Vector3(0f, 0.04f, bodyScale.z * 0.3f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        if (bodyMat != null) body.GetComponent<Renderer>().sharedMaterial = bodyMat;

        // Grip
        GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        grip.name = "Grip";
        grip.transform.SetParent(root.transform, false);
        grip.transform.localScale = new Vector3(0.05f, 0.12f, 0.06f);
        grip.transform.localPosition = new Vector3(0f, -0.04f, 0f);
        grip.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
        Object.DestroyImmediate(grip.GetComponent<Collider>());
        if (darkMat != null) grip.GetComponent<Renderer>().sharedMaterial = darkMat;

        // Barrel
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Barrel";
        barrel.transform.SetParent(root.transform, false);
        barrel.transform.localScale = new Vector3(0.035f, barrelLength * 0.5f, 0.035f);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        float muzzleZ = bodyScale.z * 0.3f + bodyScale.z * 0.5f + barrelLength * 0.5f;
        barrel.transform.localPosition = new Vector3(0f, 0.06f, bodyScale.z * 0.3f + bodyScale.z * 0.5f + barrelLength * 0.25f);
        Object.DestroyImmediate(barrel.GetComponent<Collider>());
        if (darkMat != null) barrel.GetComponent<Renderer>().sharedMaterial = darkMat;

        // MuzzlePoint
        GameObject muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(root.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.06f, muzzleZ);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void WireWeaponData(string assetPath, int weaponType, GameObject heldPrefab)
    {
        WeaponData data = AssetDatabase.LoadAssetAtPath<WeaponData>(assetPath);
        if (data == null) return;

        Undo.RecordObject(data, "Wire Held Model Prefab");
        data.weaponType = weaponType;
        data.heldModelPrefab = heldPrefab;
        EditorUtility.SetDirty(data);
    }

    static void SetupPlayerInScene(AnimatorController controller)
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("DropzoneCharacterSetup: Could not find PlayerController in active scene.");
            return;
        }

        // Hide placeholder capsule MeshRenderer while keeping CharacterController unchanged
        MeshRenderer capsuleRenderer = player.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null)
        {
            Undo.RecordObject(capsuleRenderer, "Hide Player Placeholder Capsule");
            capsuleRenderer.enabled = false;
        }

        // Remove old PlayerVisual if re-running
        Transform existingVisual = player.transform.Find("PlayerVisual");
        if (existingVisual != null)
            Undo.DestroyObjectImmediate(existingVisual.gameObject);

        GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbxPath);
        if (charPrefab == null)
        {
            Debug.LogError($"DropzoneCharacterSetup: Missing character FBX at {CharacterFbxPath}");
            return;
        }

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab, player.transform);
        visual.name = "PlayerVisual";
        visual.transform.localPosition = new Vector3(0f, -1f, 0f);
        visual.transform.localRotation = Quaternion.identity;
        Undo.RegisterCreatedObjectUndo(visual, "Create PlayerVisual");

        Animator anim = visual.GetComponent<Animator>();
        if (anim == null) anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;

        Transform weaponSocket = AttachWeaponSocket(anim);
        AttachHitZones(anim);

        // Ensure PlayerAnimator & WeaponVisual exist on player
        PlayerAnimator playerAnim = player.GetComponent<PlayerAnimator>();
        if (playerAnim == null)
            playerAnim = Undo.AddComponent<PlayerAnimator>(player.gameObject);
        playerAnim.animator = anim;
        EditorUtility.SetDirty(playerAnim);

        WeaponVisual weaponVisual = player.GetComponent<WeaponVisual>();
        if (weaponVisual == null)
            weaponVisual = Undo.AddComponent<WeaponVisual>(player.gameObject);
        weaponVisual.weaponSocket = weaponSocket;
        weaponVisual.inventory = player.GetComponent<PlayerInventory>();
        weaponVisual.weaponRunner = player.GetComponent<Weapon>();
        EditorUtility.SetDirty(weaponVisual);

        // Keep third-person camera ignoring HitZone layer as well
        int hitZoneLayer = LayerMask.NameToLayer("HitZone");
        ThirdPersonCamera tppCam = Object.FindAnyObjectByType<ThirdPersonCamera>();
        if (hitZoneLayer >= 0 && tppCam != null)
        {
            Undo.RecordObject(tppCam, "Exclude HitZone From Camera Mask");
            tppCam.collisionMask &= ~(1 << hitZoneLayer);
            EditorUtility.SetDirty(tppCam);
        }
    }

    static void RebuildBotPrefab(AnimatorController controller)
    {
        GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbxPath);
        if (charPrefab == null) return;

        Material botMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BotMat.mat");
        Material tracerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TracerMat.mat");
        Material sparkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SparkMat.mat");

        GameObject root = new GameObject("Bot");

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.baseOffset = 0f;
        agent.radius = 0.45f;
        agent.height = 1.85f;
        agent.speed = 3.5f;
        agent.acceleration = 12f;
        agent.angularSpeed = 360f;
        agent.stoppingDistance = 0.5f;

        root.AddComponent<Health>();
        root.AddComponent<BotMotor>();
        BotShooter shooter = root.AddComponent<BotShooter>();
        shooter.tracerMaterial = tracerMat;
        shooter.sparkMaterial = sparkMat;

        BotBrain brain = root.AddComponent<BotBrain>();
        int hitZoneLayer = LayerMask.NameToLayer("HitZone");
        if (hitZoneLayer >= 0)
            brain.sightObstacleMask = ~(1 << hitZoneLayer);

        // Instantiate X Bot as BotVisual
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab, root.transform);
        visual.name = "BotVisual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        // Tint bot meshes with distinct BotMat
        if (botMat != null)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = botMat;
        }

        Animator anim = visual.GetComponent<Animator>();
        if (anim == null) anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;

        AttachWeaponSocket(anim);
        AttachHitZones(anim);

        PlayerAnimator botAnim = root.AddComponent<PlayerAnimator>();
        botAnim.animator = anim;

        PrefabUtility.SaveAsPrefabAsset(root, BotPrefabPath);
        Object.DestroyImmediate(root);
    }

    static Transform AttachWeaponSocket(Animator anim)
    {
        if (anim == null || !anim.isHuman) return null;

        Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand == null) return null;

        Transform existing = rightHand.Find("WeaponSocket");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        GameObject socket = new GameObject("WeaponSocket");
        socket.transform.SetParent(rightHand, false);
        float invScale = rightHand.lossyScale.y > 0.0001f ? 1f / rightHand.lossyScale.y : 1f;
        socket.transform.localScale = Vector3.one * invScale;
        // Align +Z forward and +Y up when holding rifle in Mixamo RightHand bone
        socket.transform.localPosition = new Vector3(0.02f, 0.09f, 0.02f) * invScale;
        socket.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        return socket.transform;
    }

    static void AttachHitZones(Animator anim)
    {
        if (anim == null || !anim.isHuman) return;

        int hitZoneLayer = LayerMask.NameToLayer("HitZone");
        if (hitZoneLayer < 0) hitZoneLayer = 0;

        // Head (2.0x)
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.Head), "HitZone_Head", hitZoneLayer, 2.0f, 0.13f, 0.26f, new Vector3(0f, 0.08f, 0f));

        // Body (1.0x)
        AddBoxHitZone(anim.GetBoneTransform(HumanBodyBones.Chest), "HitZone_Chest", hitZoneLayer, 1.0f, new Vector3(0.32f, 0.34f, 0.22f), new Vector3(0f, 0.06f, 0f));
        AddBoxHitZone(anim.GetBoneTransform(HumanBodyBones.Hips), "HitZone_Pelvis", hitZoneLayer, 1.0f, new Vector3(0.30f, 0.22f, 0.20f), new Vector3(0f, 0.04f, 0f));

        // Limbs (0.75x)
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), "HitZone_LArm", hitZoneLayer, 0.75f, 0.07f, 0.28f, new Vector3(0f, 0.12f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), "HitZone_LForearm", hitZoneLayer, 0.75f, 0.06f, 0.26f, new Vector3(0f, 0.12f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.RightUpperArm), "HitZone_RArm", hitZoneLayer, 0.75f, 0.07f, 0.28f, new Vector3(0f, 0.12f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.RightLowerArm), "HitZone_RForearm", hitZoneLayer, 0.75f, 0.06f, 0.26f, new Vector3(0f, 0.12f, 0f));

        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), "HitZone_LThigh", hitZoneLayer, 0.75f, 0.09f, 0.42f, new Vector3(0f, 0.18f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), "HitZone_LCalf", hitZoneLayer, 0.75f, 0.07f, 0.40f, new Vector3(0f, 0.18f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), "HitZone_RThigh", hitZoneLayer, 0.75f, 0.09f, 0.42f, new Vector3(0f, 0.18f, 0f));
        AddCapsuleHitZone(anim.GetBoneTransform(HumanBodyBones.RightLowerLeg), "HitZone_RCalf", hitZoneLayer, 0.75f, 0.07f, 0.40f, new Vector3(0f, 0.18f, 0f));
    }

    static void AddCapsuleHitZone(Transform bone, string name, int layer, float multiplier, float radius, float height, Vector3 center)
    {
        if (bone == null) return;
        GameObject go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(bone, false);
        float invScale = bone.lossyScale.y > 0.0001f ? 1f / bone.lossyScale.y : 1f;
        go.transform.localScale = Vector3.one * invScale;

        CapsuleCollider col = go.AddComponent<CapsuleCollider>();
        col.radius = radius;
        col.height = height;
        col.center = center;
        col.direction = 1;

        HitZone hz = go.AddComponent<HitZone>();
        hz.damageMultiplier = multiplier;
    }

    static void AddBoxHitZone(Transform bone, string name, int layer, float multiplier, Vector3 size, Vector3 center)
    {
        if (bone == null) return;
        GameObject go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(bone, false);
        float invScale = bone.lossyScale.y > 0.0001f ? 1f / bone.lossyScale.y : 1f;
        go.transform.localScale = Vector3.one * invScale;

        BoxCollider col = go.AddComponent<BoxCollider>();
        col.size = size;
        col.center = center;

        HitZone hz = go.AddComponent<HitZone>();
        hz.damageMultiplier = multiplier;
    }

    static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string name = Path.GetFileName(folderPath);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void LogCharacterTestSummary(List<ClipMatch> matches, List<string> missingKeywords, AnimatorController controller)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== DROPZONE: Create Character Test Summary ===");

        sb.AppendLine("Matched Animation Clips:");
        for (int i = 0; i < matches.Count; i++)
        {
            string clipInfo = matches[i].clip != null ? $"{matches[i].clip.name} ({matches[i].fbxPath})" : "MISSING";
            sb.AppendLine($"  - {matches[i].keyword}: {clipInfo}");
        }

        sb.AppendLine(missingKeywords.Count == 0
            ? "Missing Clips: None (all 13 matched)"
            : $"Missing Clips ({missingKeywords.Count}): {string.Join(", ", missingKeywords)}");

        sb.Append("Animator Parameters: ");
        var parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append($"{parameters[i].name} ({parameters[i].type})");
        }
        sb.AppendLine();
        Debug.Log(sb.ToString());
    }
}
