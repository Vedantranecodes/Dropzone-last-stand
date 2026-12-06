using System.Collections.Generic;
using UnityEngine;

// DROPZONE: LAST STAND - Spawns and swaps held weapon model in WeaponSocket (visuals only).
public class WeaponVisual : MonoBehaviour
{
    [Header("References")]
    public Transform weaponSocket;
    public PlayerInventory inventory;
    public Weapon weaponRunner;

    [Header("Muzzle Flash")]
    public float muzzleFlashDuration = 0.04f;
    public Vector3 muzzleFlashScale = new Vector3(0.16f, 0.16f, 0.16f);

    readonly Dictionary<WeaponData, GameObject> spawnedModels = new Dictionary<WeaponData, GameObject>(4);
    GameObject currentModel;
    Transform currentMuzzle;
    GameObject muzzleFlashObj;
    float muzzleFlashTimer;

    void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
        if (weaponRunner == null)
            weaponRunner = GetComponent<Weapon>();

        if (weaponSocket == null)
        {
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand != null)
                {
                    Transform existingSocket = rightHand.Find("WeaponSocket");
                    if (existingSocket != null)
                        weaponSocket = existingSocket;
                    else
                    {
                        GameObject socketGo = new GameObject("WeaponSocket");
                        socketGo.transform.SetParent(rightHand, false);
                        weaponSocket = socketGo.transform;
                    }
                }
            }
        }

        SetupMuzzleFlash();
    }

    void OnEnable()
    {
        if (inventory != null)
            inventory.OnWeaponChanged += HandleWeaponChanged;
        if (weaponRunner != null)
            weaponRunner.OnFired += HandleWeaponFired;
    }

    void Start()
    {
        if (inventory != null)
            HandleWeaponChanged(inventory.ActiveWeapon);
    }

    void OnDisable()
    {
        if (inventory != null)
            inventory.OnWeaponChanged -= HandleWeaponChanged;
        if (weaponRunner != null)
            weaponRunner.OnFired -= HandleWeaponFired;
    }

    void Update()
    {
        if (muzzleFlashTimer > 0f)
        {
            muzzleFlashTimer -= Time.deltaTime;
            if (muzzleFlashTimer <= 0f && muzzleFlashObj != null)
                muzzleFlashObj.SetActive(false);
        }
    }

    void HandleWeaponChanged(WeaponData weapon)
    {
        if (currentModel != null)
            currentModel.SetActive(false);

        currentModel = null;
        currentMuzzle = null;

        if (weapon == null || weapon.heldModelPrefab == null || weaponSocket == null)
        {
            if (weaponRunner != null)
                weaponRunner.muzzlePoint = null;
            return;
        }

        if (!spawnedModels.TryGetValue(weapon, out GameObject model) || model == null)
        {
            model = Instantiate(weapon.heldModelPrefab, weaponSocket, false);
            spawnedModels[weapon] = model;
        }

        model.SetActive(true);
        currentModel = model;
        currentMuzzle = model.transform.Find("MuzzlePoint");

        if (weaponRunner != null)
            weaponRunner.muzzlePoint = currentMuzzle != null ? currentMuzzle : model.transform;
    }

    void HandleWeaponFired()
    {
        if (muzzleFlashObj == null || currentMuzzle == null)
            return;

        muzzleFlashObj.transform.SetPositionAndRotation(currentMuzzle.position, currentMuzzle.rotation);
        muzzleFlashObj.SetActive(true);
        muzzleFlashTimer = muzzleFlashDuration;
    }

    void SetupMuzzleFlash()
    {
        muzzleFlashObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        muzzleFlashObj.name = "MuzzleFlash";
        muzzleFlashObj.transform.SetParent(transform, false);
        muzzleFlashObj.transform.localScale = muzzleFlashScale;

        Collider col = muzzleFlashObj.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        Renderer r = muzzleFlashObj.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = new Color(1f, 0.85f, 0.35f, 1f);
                r.sharedMaterial = mat;
            }
        }

        muzzleFlashObj.SetActive(false);
    }
}
