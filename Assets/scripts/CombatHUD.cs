using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DROPZONE: LAST STAND - Event-driven HUD for weapons, pickups, health, armour, and healing.
public class CombatHUD : MonoBehaviour
{
    [Serializable]
    public struct HealButtonUI
    {
        public HealItemData itemData;
        public Image backgroundImage;
        public TMP_Text labelText;
    }

    [Header("Weapon & Pickup HUD (Task 2)")]
    public PlayerInventory inventory;
    public PlayerPickup playerPickup;
    public TMP_Text weaponAmmoText;
    public TMP_Text pickupPromptText;

    [Header("Health & Armour HUD (Task 3)")]
    public PlayerHealth playerHealth;
    public PlayerArmour playerArmour;
    public HealingInventory healingInventory;
    public Image healthBarFill;
    public TMP_Text healthText;
    public GameObject armourBarRoot;
    public Image armourBarFill;
    public TMP_Text armourLevelText;

    [Header("Healing UI (Task 3)")]
    public HealButtonUI[] healButtons;
    public GameObject healProgressRoot;
    public Image healProgressFill;

    [Header("Damage Overlays (Task 3)")]
    public Image damageFlashOverlay;
    public Image lowHealthVignette;
    public float flashFadeSpeed = 2.5f;

    static readonly Color UsableHealColor = new Color(0.2f, 0.78f, 0.45f, 0.75f);
    static readonly Color DisabledHealColor = new Color(0.35f, 0.35f, 0.35f, 0.4f);

    float flashAlpha;

    void Awake()
    {
        if (inventory == null)
            inventory = FindAnyObjectByType<PlayerInventory>();
        if (playerPickup == null)
            playerPickup = FindAnyObjectByType<PlayerPickup>();
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerArmour == null)
            playerArmour = FindAnyObjectByType<PlayerArmour>();
        if (healingInventory == null)
            healingInventory = FindAnyObjectByType<HealingInventory>();
    }

    void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnWeaponChanged += HandleWeaponChanged;
            inventory.OnAmmoChanged += HandleAmmoChanged;
            inventory.OnReloadStarted += HandleReloadStarted;
            inventory.OnReloadFinished += HandleReloadFinished;
        }

        if (playerPickup != null)
            playerPickup.OnPromptChanged += HandlePromptChanged;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += HandleHealthChanged;
            playerHealth.OnDamaged += HandlePlayerDamaged;
            playerHealth.OnDied += HandlePlayerDied;
        }

        if (playerArmour != null)
            playerArmour.OnArmourChanged += HandleArmourChanged;

        if (healingInventory != null)
        {
            healingInventory.OnItemCountChanged += HandleItemCountChanged;
            healingInventory.OnUseStarted += HandleUseStarted;
            healingInventory.OnUseCancelled += HandleUseEnded;
            healingInventory.OnUseFinished += HandleUseEnded;
        }
    }

    void Start()
    {
        RefreshAmmoText();
        HandlePromptChanged(string.Empty);

        if (playerHealth != null)
            HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.maxHealth);
        if (playerArmour != null)
            HandleArmourChanged(playerArmour.EquippedArmour, playerArmour.CurrentDurability, playerArmour.MaxDurability);

        RefreshAllHealButtons();
        SetHealProgressVisible(false);
        SetOverlayAlpha(damageFlashOverlay, 0f);
    }

    void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnWeaponChanged -= HandleWeaponChanged;
            inventory.OnAmmoChanged -= HandleAmmoChanged;
            inventory.OnReloadStarted -= HandleReloadStarted;
            inventory.OnReloadFinished -= HandleReloadFinished;
        }

        if (playerPickup != null)
            playerPickup.OnPromptChanged -= HandlePromptChanged;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= HandleHealthChanged;
            playerHealth.OnDamaged -= HandlePlayerDamaged;
            playerHealth.OnDied -= HandlePlayerDied;
        }

        if (playerArmour != null)
            playerArmour.OnArmourChanged -= HandleArmourChanged;

        if (healingInventory != null)
        {
            healingInventory.OnItemCountChanged -= HandleItemCountChanged;
            healingInventory.OnUseStarted -= HandleUseStarted;
            healingInventory.OnUseCancelled -= HandleUseEnded;
            healingInventory.OnUseFinished -= HandleUseEnded;
        }
    }

    void Update()
    {
        if (flashAlpha > 0f)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - flashFadeSpeed * Time.deltaTime);
            SetOverlayAlpha(damageFlashOverlay, flashAlpha);
        }

        if (healingInventory != null && healingInventory.IsUsing && healProgressFill != null)
        {
            healProgressFill.fillAmount = healingInventory.UseProgress;
        }
    }

    void HandleWeaponChanged(WeaponData weapon) => RefreshAmmoText();
    void HandleAmmoChanged(int mag, int reserve) => RefreshAmmoText();
    void HandleReloadStarted() => RefreshAmmoText();
    void HandleReloadFinished() => RefreshAmmoText();

    void HandlePromptChanged(string prompt)
    {
        if (pickupPromptText == null) return;

        bool hasPrompt = !string.IsNullOrEmpty(prompt);
        pickupPromptText.gameObject.SetActive(hasPrompt);
        if (hasPrompt)
            pickupPromptText.text = prompt;
    }

    void HandleHealthChanged(float current, float max)
    {
        if (healthBarFill != null)
            healthBarFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (healthText != null)
            healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";

        float vignetteAlpha = (current > 0f && current < 25f) ? 0.18f : 0f;
        SetOverlayAlpha(lowHealthVignette, vignetteAlpha);

        RefreshAllHealButtons();
    }

    void HandlePlayerDamaged(float amount)
    {
        flashAlpha = 0.42f;
        SetOverlayAlpha(damageFlashOverlay, flashAlpha);
    }

    void HandlePlayerDied()
    {
        SetHealProgressVisible(false);
        RefreshAllHealButtons();
    }

    void HandleArmourChanged(ArmourData armour, float durability, float maxDurability)
    {
        bool hasArmour = armour != null && durability > 0f;

        if (armourBarRoot != null)
            armourBarRoot.SetActive(hasArmour);
        if (armourLevelText != null)
            armourLevelText.gameObject.SetActive(hasArmour);

        if (!hasArmour) return;

        if (armourBarFill != null)
            armourBarFill.fillAmount = maxDurability > 0f ? Mathf.Clamp01(durability / maxDurability) : 0f;

        if (armourLevelText != null)
            armourLevelText.text = $"Lv.{armour.level}";
    }

    void HandleItemCountChanged(HealItemData item, int count)
    {
        RefreshAllHealButtons();
    }

    void HandleUseStarted(float duration)
    {
        if (healProgressFill != null)
            healProgressFill.fillAmount = 0f;
        SetHealProgressVisible(true);
    }

    void HandleUseEnded()
    {
        SetHealProgressVisible(false);
        RefreshAllHealButtons();
    }

    void RefreshAllHealButtons()
    {
        if (healButtons == null) return;

        for (int i = 0; i < healButtons.Length; i++)
        {
            HealButtonUI btn = healButtons[i];
            if (btn.itemData == null) continue;

            int count = healingInventory != null ? healingInventory.GetCount(btn.itemData) : 0;
            bool usable = healingInventory != null && healingInventory.CanUseItem(btn.itemData);

            if (btn.labelText != null)
                btn.labelText.text = $"{btn.itemData.itemName}\n{count}";

            if (btn.backgroundImage != null)
                btn.backgroundImage.color = usable ? UsableHealColor : DisabledHealColor;
        }
    }

    void RefreshAmmoText()
    {
        if (weaponAmmoText == null) return;

        if (inventory == null || inventory.ActiveWeapon == null)
        {
            weaponAmmoText.text = "Unarmed  0 / 0";
            return;
        }

        string nameStr = inventory.ActiveWeapon.weaponName;
        if (inventory.IsReloading)
            weaponAmmoText.text = $"{nameStr}  Reloading...";
        else
            weaponAmmoText.text = $"{nameStr}  {inventory.ActiveMagazine} / {inventory.ActiveReserve}";
    }

    void SetHealProgressVisible(bool visible)
    {
        if (healProgressRoot != null)
            healProgressRoot.SetActive(visible);
    }

    static void SetOverlayAlpha(Image img, float alpha)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = alpha;
        img.color = c;
    }
}
