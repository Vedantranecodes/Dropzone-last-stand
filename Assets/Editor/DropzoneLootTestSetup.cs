using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// DROPZONE: LAST STAND - Editor tool to spawn the weapon, ammo, armour, heal, and dummy test area.
public static class DropzoneLootTestSetup
{
    private const string RootName = "LootTestArea";

    [MenuItem("Dropzone/Create Loot Test Area")]
    public static void CreateLootTestArea()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Create Loot Test Area");
        int undoGroup = Undo.GetCurrentGroup();

        // Safe to run twice: remove existing test area root
        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Loot Test Area");

        // Anchor layout relative to the player's starting position and facing
        Vector3 origin = Vector3.zero;
        Vector3 forward = Vector3.forward;
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            origin = new Vector3(player.transform.position.x, 0f, player.transform.position.z);
            Vector3 flatForward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.001f)
                forward = flatForward.normalized;
        }
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        // 1. Three weapon pickups (~5.2m forward)
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_RangerAR.prefab", origin + forward * 5.2f + right * -2f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_ViperSMG.prefab", origin + forward * 5.2f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_HammerShotgun.prefab", origin + forward * 5.2f + right * 2f + Vector3.up * 0.25f, root.transform);

        // 2. Three armour vests (~6.2m forward)
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_LightVest.prefab", origin + forward * 6.2f + right * -2f + Vector3.up * 0.35f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_PlatedVest.prefab", origin + forward * 6.2f + Vector3.up * 0.35f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_HeavyVest.prefab", origin + forward * 6.2f + right * 2f + Vector3.up * 0.35f, root.transform);

        // 3. Two ammo pickups of each type (~7.2m forward)
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_LightAmmo.prefab", origin + forward * 7.2f + right * -3f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_LightAmmo.prefab", origin + forward * 7.2f + right * -2f + Vector3.up * 0.25f, root.transform);

        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_MediumAmmo.prefab", origin + forward * 7.2f + right * -0.5f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_MediumAmmo.prefab", origin + forward * 7.2f + right * 0.5f + Vector3.up * 0.25f, root.transform);

        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_ShellsAmmo.prefab", origin + forward * 7.2f + right * 2f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_ShellsAmmo.prefab", origin + forward * 7.2f + right * 3f + Vector3.up * 0.25f, root.transform);

        // 4. Heal items (~8.2m forward): 3 Wraps, 2 Field Kits, 1 Trauma Kit
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_Wrap.prefab", origin + forward * 8.2f + right * -3.2f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_Wrap.prefab", origin + forward * 8.2f + right * -2.4f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_Wrap.prefab", origin + forward * 8.2f + right * -1.6f + Vector3.up * 0.25f, root.transform);

        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_FieldKit.prefab", origin + forward * 8.2f + right * -0.4f + Vector3.up * 0.25f, root.transform);
        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_FieldKit.prefab", origin + forward * 8.2f + right * 0.4f + Vector3.up * 0.25f, root.transform);

        SpawnPrefab("Assets/Prefabs/Pickups/Pickup_TraumaKit.prefab", origin + forward * 8.2f + right * 1.8f + Vector3.up * 0.25f, root.transform);

        // 5. Three target dummies from Task 1 (8m to 10m forward)
        SpawnPrefab("Assets/Prefabs/TargetDummy.prefab", origin + forward * 8.0f + right * -3f + Vector3.up * 1.0f, root.transform, "TargetDummy_Left");
        SpawnPrefab("Assets/Prefabs/TargetDummy.prefab", origin + forward * 9.0f + Vector3.up * 1.0f, root.transform, "TargetDummy_Center");
        SpawnPrefab("Assets/Prefabs/TargetDummy.prefab", origin + forward * 10.0f + right * 3f + Vector3.up * 1.0f, root.transform, "TargetDummy_Right");

        // 6. Damage Pad: flat red cube trigger dealing 10 DPS
        CreateDamagePad(origin + forward * 3.5f + right * -4.5f + Vector3.up * 0.05f, root.transform);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
    }

    private static void CreateDamagePad(Vector3 position, Transform parent)
    {
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = "DamagePad";
        pad.transform.SetParent(parent, false);
        pad.transform.position = position;
        pad.transform.localScale = new Vector3(3f, 0.1f, 3f);

        BoxCollider box = pad.GetComponent<BoxCollider>();
        box.isTrigger = true;
        // Make trigger volume slightly taller so CharacterController clearly overlaps while standing on it
        box.size = new Vector3(1f, 12f, 1f);
        box.center = new Vector3(0f, 5.5f, 0f);

        Material redMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DamagePadMat.mat");
        if (redMat != null)
            pad.GetComponent<MeshRenderer>().sharedMaterial = redMat;

        DamagePad damagePad = pad.AddComponent<DamagePad>();
        damagePad.damagePerSecond = 10f;

        Undo.RegisterCreatedObjectUndo(pad, "Create Damage Pad");
    }

    private static void SpawnPrefab(string assetPath, Vector3 position, Transform parent, string overrideName = null)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning($"DropzoneLootTestSetup: Missing prefab at {assetPath}");
            return;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.position = position;
        if (!string.IsNullOrEmpty(overrideName))
            instance.name = overrideName;

        Undo.RegisterCreatedObjectUndo(instance, "Spawn Test Area Item");
    }
}
