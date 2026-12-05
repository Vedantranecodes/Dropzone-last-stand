using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// DROPZONE: LAST STAND - Editor tool to build the cover arena, bake NavMesh, and configure bot spawns.
public static class DropzoneBotArenaSetup
{
    private const string ArenaRootName = "BotTestArena";
    private const string NavMeshObjectName = "NavMesh";

    [MenuItem("Dropzone/Create Bot Test Arena")]
    public static void CreateBotTestArena()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Create Bot Test Arena");
        int undoGroup = Undo.GetCurrentGroup();

        // Safe to run twice: remove previous BotTestArena root
        GameObject existingArena = GameObject.Find(ArenaRootName);
        if (existingArena != null)
            Undo.DestroyObjectImmediate(existingArena);

        GameObject arenaRoot = new GameObject(ArenaRootName);
        Undo.RegisterCreatedObjectUndo(arenaRoot, "Create Bot Test Arena");

        // Anchor relative to player start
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

        // 1. Add 5 cover blocks and walls in the arena (18m to 36m out)
        Material coverMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CoverMat.mat");
        CreateCoverBlock("CoverWall_West", origin + forward * 20f + right * -12f, new Vector3(1.2f, 2.5f, 6f), arenaRoot.transform, coverMat);
        CreateCoverBlock("CoverWall_East", origin + forward * 22f + right * 12f, new Vector3(1.2f, 2.5f, 6f), arenaRoot.transform, coverMat);
        CreateCoverBlock("CoverBlock_Center", origin + forward * 26f, new Vector3(5f, 2.0f, 1.5f), arenaRoot.transform, coverMat);
        CreateCoverBlock("CoverBlock_FarLeft", origin + forward * 33f + right * -14f, new Vector3(4f, 2.2f, 2f), arenaRoot.transform, coverMat);
        CreateCoverBlock("CoverBlock_FarRight", origin + forward * 34f + right * 14f, new Vector3(4f, 2.2f, 2f), arenaRoot.transform, coverMat);

        // 2. Add or update "NavMesh" object with NavMeshSurface using ground and cover blocks, and bake
        GameObject navGo = GameObject.Find(NavMeshObjectName);
        if (navGo == null)
        {
            navGo = new GameObject(NavMeshObjectName);
            Undo.RegisterCreatedObjectUndo(navGo, "Create NavMesh");
        }
        else
        {
            Undo.RecordObject(navGo, "Update NavMesh");
        }

        NavMeshSurface surface = navGo.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(navGo);
        else
            Undo.RecordObject(surface, "Update NavMeshSurface");

        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.ignoreNavMeshAgent = true;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        // 3. Configure BotSpawner with 5 bots (2 Rookie, 2 Regular, 1 Veteran) 20-40m from player start
        GameObject spawnerGo = new GameObject("ArenaBotSpawner");
        spawnerGo.transform.SetParent(arenaRoot.transform, false);
        Undo.RegisterCreatedObjectUndo(spawnerGo, "Create Bot Spawner");

        BotSpawner spawner = spawnerGo.AddComponent<BotSpawner>();
        spawner.botPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bot.prefab");
        spawner.playerTarget = player != null ? player.transform : null;
        spawner.respawnDeadBots = true;
        spawner.respawnDelay = 10f;

        BotProfile rookie = AssetDatabase.LoadAssetAtPath<BotProfile>("Assets/Data/Bot_Rookie.asset");
        BotProfile regular = AssetDatabase.LoadAssetAtPath<BotProfile>("Assets/Data/Bot_Regular.asset");
        BotProfile veteran = AssetDatabase.LoadAssetAtPath<BotProfile>("Assets/Data/Bot_Veteran.asset");

        spawner.spawnSlots = new BotSpawner.SpawnSlot[]
        {
            new BotSpawner.SpawnSlot { position = SampleNavPos(origin + forward * 20f + right * -14f), rotation = Quaternion.LookRotation(-forward), profile = rookie },
            new BotSpawner.SpawnSlot { position = SampleNavPos(origin + forward * 22f + right * 15f), rotation = Quaternion.LookRotation(-forward), profile = rookie },
            new BotSpawner.SpawnSlot { position = SampleNavPos(origin + forward * 30f + right * -10f), rotation = Quaternion.LookRotation(-forward), profile = regular },
            new BotSpawner.SpawnSlot { position = SampleNavPos(origin + forward * 32f + right * 12f), rotation = Quaternion.LookRotation(-forward), profile = regular },
            new BotSpawner.SpawnSlot { position = SampleNavPos(origin + forward * 38f), rotation = Quaternion.LookRotation(-forward), profile = veteran },
        };

        spawner.dropLootPrefabs = new GameObject[]
        {
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_RangerAR.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_ViperSMG.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_HammerShotgun.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_LightAmmo.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_MediumAmmo.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_ShellsAmmo.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_Wrap.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_FieldKit.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/Pickup_TraumaKit.prefab"),
        };

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = arenaRoot;
    }

    private static void CreateCoverBlock(string name, Vector3 groundCenter, Vector3 scale, Transform parent, Material mat)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localScale = scale;
        block.transform.position = groundCenter + Vector3.up * (scale.y * 0.5f);

        if (mat != null)
            block.GetComponent<MeshRenderer>().sharedMaterial = mat;

        Undo.RegisterCreatedObjectUndo(block, "Create Arena Cover");
    }

    private static Vector3 SampleNavPos(Vector3 rawPos)
    {
        if (NavMesh.SamplePosition(rawPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            return hit.position;
        return rawPos;
    }
}
