using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// DROPZONE: LAST STAND - Builds or repairs the independent third-person CameraRig and CameraTarget.
public static class DropzoneCameraSetup
{
    const string RigName = "CameraRig";
    const string TargetName = "CameraTarget";

    [MenuItem("Dropzone/Fix Third Person Camera")]
    public static void FixThirdPersonCamera()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Fix Third Person Camera");
        int undoGroup = Undo.GetCurrentGroup();

        StringBuilder summary = new StringBuilder();
        summary.AppendLine("=== DROPZONE: Fix Third Person Camera Summary ===");

        // 1. Find root player
        GameObject playerGo = FindRootPlayer();
        if (playerGo == null)
        {
            Debug.LogError("DropzoneCameraSetup: Could not find root 'player' GameObject with PlayerController.");
            return;
        }

        // 2. Find Main Camera (preserve it before modifying/rebuilding CameraRig)
        Camera mainCam = FindMainCamera();
        if (mainCam == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            mainCam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            Undo.RegisterCreatedObjectUndo(camGo, "Create Main Camera");
            summary.AppendLine("- Created missing Main Camera.");
        }

        // Unparent Main Camera from player or old rig before rebuilding CameraRig
        if (mainCam.transform.parent != null)
        {
            string oldParent = mainCam.transform.parent.name;
            Undo.SetTransformParent(mainCam.transform, null, "Unparent Main Camera");
            summary.AppendLine($"- Unparented Main Camera from '{oldParent}'.");
        }

        // 3. Create or rebuild CameraRig at scene root
        GameObject existingRig = GameObject.Find(RigName);
        if (existingRig != null)
            Undo.DestroyObjectImmediate(existingRig);

        GameObject rigGo = new GameObject(RigName);
        Undo.RegisterCreatedObjectUndo(rigGo, "Create CameraRig");

        ThirdPersonCamera tppCam = rigGo.AddComponent<ThirdPersonCamera>();
        tppCam.distance = 3.5f;
        tppCam.shoulderOffset = 0.5f;
        tppCam.minPitch = -30f;
        tppCam.maxPitch = 60f;
        tppCam.collisionRadius = 0.25f;

        int hitZoneLayer = LayerMask.NameToLayer("HitZone");
        int uiLayer = LayerMask.NameToLayer("UI");
        int mask = ~0;
        if (hitZoneLayer >= 0) mask &= ~(1 << hitZoneLayer);
        if (uiLayer >= 0) mask &= ~(1 << uiLayer);
        tppCam.collisionMask = mask;

        // 4. Create or update CameraTarget on player at shoulder height (~1.6m above feet)
        Transform targetTransform = playerGo.transform.Find(TargetName);
        if (targetTransform == null)
        {
            GameObject targetGo = new GameObject(TargetName);
            Undo.RegisterCreatedObjectUndo(targetGo, "Create CameraTarget");
            Undo.SetTransformParent(targetGo.transform, playerGo.transform, "Parent CameraTarget");
            targetTransform = targetGo.transform;
        }
        else
        {
            Undo.RecordObject(targetTransform, "Update CameraTarget");
        }
        targetTransform.localPosition = new Vector3(0f, 0.6f, 0f);
        targetTransform.localRotation = Quaternion.identity;

        // Position rig & parent Main Camera
        rigGo.transform.SetPositionAndRotation(targetTransform.position, playerGo.transform.rotation);
        Undo.SetTransformParent(mainCam.transform, rigGo.transform, "Parent Main Camera to CameraRig");
        mainCam.transform.localPosition = Vector3.zero;
        mainCam.transform.localRotation = Quaternion.identity;
        mainCam.enabled = true;

        tppCam.target = targetTransform;
        tppCam.cameraTransform = mainCam.transform;
        tppCam.SnapToTarget();
        EditorUtility.SetDirty(tppCam);
        summary.AppendLine("- Built CameraRig at root, set CameraTarget at shoulder height (1.6m above feet), and parented Main Camera to CameraRig.");

        // 5. Wire PlayerController and Weapon on player
        PlayerController playerController = playerGo.GetComponent<PlayerController>();
        if (playerController != null)
        {
            Undo.RecordObject(playerController, "Assign ThirdPersonCamera");
            playerController.thirdPersonCamera = tppCam;
            EditorUtility.SetDirty(playerController);
            summary.AppendLine("- Wired PlayerController.thirdPersonCamera to CameraRig.");
        }

        Weapon weapon = playerGo.GetComponent<Weapon>();
        if (weapon != null)
        {
            Undo.RecordObject(weapon, "Assign Aim Camera");
            weapon.aimCamera = mainCam;
            EditorUtility.SetDirty(weapon);
            summary.AppendLine("- Wired Weapon.aimCamera to Main Camera.");
        }

        // 6. Enforce exactly one active Camera and one AudioListener
        EnsureSingleCameraAndAudioListener(mainCam, summary);

        // 7. Re-enable player renderers (PlayerVisual if present, otherwise capsule MeshRenderer)
        EnsurePlayerVisibility(playerGo, summary);

        // 8. Check for stray child PlayerController from early setup
        Transform strayChild = playerGo.transform.Find("PlayerController");
        if (strayChild != null)
            summary.AppendLine("- Manual check: stray child 'player/PlayerController' still exists; delete it if no longer needed.");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = rigGo;

        Debug.Log(summary.ToString());
    }

    static GameObject FindRootPlayer()
    {
        GameObject named = GameObject.Find("player");
        if (named != null && named.transform.parent == null && named.GetComponent<PlayerController>() != null)
            return named;

        PlayerController[] controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        for (int i = 0; i < controllers.Length; i++)
        {
            if (controllers[i].transform.parent == null)
                return controllers[i].gameObject;
        }
        return controllers.Length > 0 ? controllers[0].gameObject : null;
    }

    static Camera FindMainCamera()
    {
        if (Camera.main != null)
            return Camera.main;

        Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return cams.Length > 0 ? cams[0] : null;
    }

    static void EnsureSingleCameraAndAudioListener(Camera mainCam, StringBuilder summary)
    {
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int disabledCameras = 0;
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != mainCam && cameras[i].enabled)
            {
                Undo.RecordObject(cameras[i], "Disable Extra Camera");
                cameras[i].enabled = false;
                disabledCameras++;
            }
        }
        if (disabledCameras > 0)
            summary.AppendLine($"- Disabled {disabledCameras} extra Camera component(s).");

        AudioListener mainListener = mainCam.GetComponent<AudioListener>();
        if (mainListener == null)
            mainListener = Undo.AddComponent<AudioListener>(mainCam.gameObject);
        mainListener.enabled = true;

        AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int removedListeners = 0;
        for (int i = 0; i < listeners.Length; i++)
        {
            if (listeners[i] != mainListener && listeners[i].enabled)
            {
                Undo.RecordObject(listeners[i], "Disable Extra AudioListener");
                listeners[i].enabled = false;
                removedListeners++;
            }
        }
        if (removedListeners > 0)
            summary.AppendLine($"- Disabled {removedListeners} extra AudioListener component(s).");
    }

    static void EnsurePlayerVisibility(GameObject playerGo, StringBuilder summary)
    {
        Transform visual = playerGo.transform.Find("PlayerVisual");
        MeshRenderer capsuleRenderer = playerGo.GetComponent<MeshRenderer>();

        if (visual != null)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            int enabledCount = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i].enabled)
                {
                    Undo.RecordObject(renderers[i], "Enable PlayerVisual Renderer");
                    renderers[i].enabled = true;
                }
                enabledCount++;
            }

            if (capsuleRenderer != null && capsuleRenderer.enabled)
            {
                Undo.RecordObject(capsuleRenderer, "Keep Capsule Hidden");
                capsuleRenderer.enabled = false;
            }
            summary.AppendLine($"- Enabled {enabledCount} renderer(s) on PlayerVisual (capsule MeshRenderer kept hidden).");
        }
        else if (capsuleRenderer != null)
        {
            Undo.RecordObject(capsuleRenderer, "Enable Player Capsule Renderer");
            capsuleRenderer.enabled = true;
            summary.AppendLine("- PlayerVisual not found; enabled placeholder capsule MeshRenderer.");
        }
    }
}
