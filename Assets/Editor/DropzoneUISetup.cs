using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// DROPZONE: LAST STAND - Editor tool to build the mobile HUD controls.
public static class DropzoneUISetup
{
    private const string CanvasName = "MobileControls";

    [MenuItem("Dropzone/Create Mobile Controls")]
    public static void CreateMobileControls()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Create Mobile Controls");
        int undoGroup = Undo.GetCurrentGroup();

        // Set default mobile orientation to LandscapeLeft
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        // Safe to run twice: remove any existing MobileControls canvas first (with Undo)
        GameObject existing = GameObject.Find(CanvasName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        // Load Unity's built-in sprites
        Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // Create Canvas root
        GameObject canvasGo = new GameObject(CanvasName);
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Mobile Controls");
        canvasGo.layer = LayerMask.NameToLayer("UI");

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // Ensure an EventSystem exists and uses InputSystemUIInputModule
        EnsureEventSystem();

        // --- Task 3 full-screen overlays (placed first so they stay behind controls) ---

        Image lowHealthVignette = CreateFullScreenOverlay("LowHealthVignette", canvasGo.transform, new Color(0.85f, 0.05f, 0.05f, 0f));
        Image damageFlashOverlay = CreateFullScreenOverlay("DamageFlashOverlay", canvasGo.transform, new Color(0.95f, 0.1f, 0.1f, 0f));

        // --- Task 1 controls (unchanged layout) ---

        // 1. Move Stick (Bottom-Left) -> <Gamepad>/leftStick
        CreateStick(
            canvasGo.transform,
            "MoveStick",
            knobSprite,
            anchor: new Vector2(0f, 0f),
            anchoredPosition: new Vector2(230f, 230f),
            baseSize: 240f,
            knobSize: 110f,
            movementRange: 75f,
            controlPath: "<Gamepad>/leftStick");

        // 2. Look Stick (Bottom-Right) -> <Gamepad>/rightStick
        CreateStick(
            canvasGo.transform,
            "LookStick",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-230f, 230f),
            baseSize: 240f,
            knobSize: 110f,
            movementRange: 75f,
            controlPath: "<Gamepad>/rightStick");

        // 3. Jump Button (Bottom-Right, above Look Stick) -> <Gamepad>/buttonSouth
        CreateActionButton(
            canvasGo.transform,
            "JumpButton",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-140f, 470f),
            size: 140f,
            color: new Color(0.35f, 0.85f, 1f, 0.45f),
            controlPath: "<Gamepad>/buttonSouth");

        // 4. Fire Button (Bottom-Right, left of Look Stick) -> <Gamepad>/rightTrigger
        CreateActionButton(
            canvasGo.transform,
            "FireButton",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-460f, 230f),
            size: 160f,
            color: new Color(1f, 0.35f, 0.25f, 0.5f),
            controlPath: "<Gamepad>/rightTrigger");

        // 5. Small dot crosshair at screen centre
        CreateUIImage(
            "Crosshair",
            canvasGo.transform,
            knobSprite,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(12f, 12f),
            new Color(1f, 1f, 1f, 0.8f),
            raycastTarget: false);

        // --- Task 2 combat buttons & HUD texts (unchanged layout) ---

        TMP_FontAsset defaultFont = TMP_Settings.LoadDefaultSettings() != null ? TMP_Settings.GetFontAsset() : null;
        if (defaultFont == null)
        {
            Debug.LogWarning("TMP Essential Resources are missing. Open Window > TextMeshPro > Import TMP Essential Resources, then re-run Dropzone > Create Mobile Controls.");
        }

        // 6. Reload Button -> <Gamepad>/buttonWest
        GameObject reloadBtn = CreateActionButton(
            canvasGo.transform,
            "ReloadButton",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-330f, 470f),
            size: 120f,
            color: new Color(1f, 0.85f, 0.25f, 0.45f),
            controlPath: "<Gamepad>/buttonWest");
        CreateTMPText("Label", reloadBtn.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 50f), "R", 28f, TextAlignmentOptions.Center);

        // 7. Switch Weapon Button -> <Gamepad>/buttonNorth
        GameObject switchBtn = CreateActionButton(
            canvasGo.transform,
            "SwitchWeaponButton",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-140f, 650f),
            size: 120f,
            color: new Color(0.75f, 0.5f, 1f, 0.45f),
            controlPath: "<Gamepad>/buttonNorth");
        CreateTMPText("Label", switchBtn.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 50f), "SWAP", 24f, TextAlignmentOptions.Center);

        // 8. Pickup Button -> <Gamepad>/buttonEast
        GameObject pickupBtn = CreateActionButton(
            canvasGo.transform,
            "PickupButton",
            knobSprite,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-330f, 650f),
            size: 120f,
            color: new Color(0.35f, 0.95f, 0.45f, 0.45f),
            controlPath: "<Gamepad>/buttonEast");
        CreateTMPText("Label", pickupBtn.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 50f), "PICK", 24f, TextAlignmentOptions.Center);

        // 9. Weapon & Ammo text at bottom-right
        TMP_Text weaponAmmoText = CreateTMPText(
            "WeaponAmmoText",
            canvasGo.transform,
            anchor: new Vector2(1f, 0f),
            anchoredPosition: new Vector2(-230f, 55f),
            sizeDelta: new Vector2(460f, 60f),
            defaultText: "Ranger AR  30 / 60",
            fontSize: 30f,
            alignment: TextAlignmentOptions.Center);

        // 10. Pickup prompt text at centre-bottom
        TMP_Text pickupPromptText = CreateTMPText(
            "PickupPromptText",
            canvasGo.transform,
            anchor: new Vector2(0.5f, 0f),
            anchoredPosition: new Vector2(0f, 140f),
            sizeDelta: new Vector2(600f, 60f),
            defaultText: string.Empty,
            fontSize: 30f,
            alignment: TextAlignmentOptions.Center);
        pickupPromptText.gameObject.SetActive(false);

        // --- Task 3 health, armour, heal buttons & progress bar ---

        // 11. Health bar above Move Stick
        GameObject healthBarBg = CreateUIImage(
            "HealthBarBG",
            canvasGo.transform,
            uiSprite,
            new Vector2(0f, 0f),
            new Vector2(230f, 425f),
            new Vector2(300f, 32f),
            new Color(0f, 0f, 0f, 0.55f),
            raycastTarget: false);

        Image healthBarFill = CreateFilledBar(
            "HealthBarFill",
            healthBarBg.transform,
            uiSprite,
            new Color(0.2f, 0.85f, 0.3f, 0.95f));

        TMP_Text healthText = CreateTMPText(
            "HealthText",
            healthBarBg.transform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(280f, 32f),
            "100 / 100",
            22f,
            TextAlignmentOptions.Center);

        // 12. Thinner Armour bar below Health bar + Vest level text
        GameObject armourBarBg = CreateUIImage(
            "ArmourBarBG",
            canvasGo.transform,
            uiSprite,
            new Vector2(0f, 0f),
            new Vector2(230f, 392f),
            new Vector2(300f, 16f),
            new Color(0f, 0f, 0f, 0.55f),
            raycastTarget: false);

        Image armourBarFill = CreateFilledBar(
            "ArmourBarFill",
            armourBarBg.transform,
            uiSprite,
            new Color(0.25f, 0.72f, 1f, 0.95f));

        TMP_Text armourLevelText = CreateTMPText(
            "ArmourLevelText",
            canvasGo.transform,
            new Vector2(0f, 0f),
            new Vector2(415f, 392f),
            new Vector2(80f, 28f),
            "Lv.1",
            22f,
            TextAlignmentOptions.Left);

        // 13. Three heal buttons in a row at left-centre
        HealItemData wrapData = AssetDatabase.LoadAssetAtPath<HealItemData>("Assets/Data/Wrap.asset");
        HealItemData fieldKitData = AssetDatabase.LoadAssetAtPath<HealItemData>("Assets/Data/FieldKit.asset");
        HealItemData traumaKitData = AssetDatabase.LoadAssetAtPath<HealItemData>("Assets/Data/TraumaKit.asset");

        CombatHUD.HealButtonUI[] healButtonUIs = new CombatHUD.HealButtonUI[3];
        healButtonUIs[0] = CreateHealButton(canvasGo.transform, "HealWrapButton", uiSprite, new Vector2(100f, 20f), "<Gamepad>/dpad/left", wrapData, "Wrap");
        healButtonUIs[1] = CreateHealButton(canvasGo.transform, "HealFieldKitButton", uiSprite, new Vector2(225f, 20f), "<Gamepad>/dpad/up", fieldKitData, "Field Kit");
        healButtonUIs[2] = CreateHealButton(canvasGo.transform, "HealTraumaKitButton", uiSprite, new Vector2(350f, 20f), "<Gamepad>/dpad/right", traumaKitData, "Trauma Kit");

        // 14. Centre heal progress bar (hidden by default)
        GameObject healProgressBg = CreateUIImage(
            "HealProgressBarBG",
            canvasGo.transform,
            uiSprite,
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -70f),
            new Vector2(260f, 22f),
            new Color(0f, 0f, 0f, 0.6f),
            raycastTarget: false);

        Image healProgressFill = CreateFilledBar(
            "HealProgressBarFill",
            healProgressBg.transform,
            uiSprite,
            new Color(0.3f, 0.9f, 0.55f, 0.95f));
        healProgressFill.fillAmount = 0f;
        healProgressBg.SetActive(false);

        // --- Task 4 FPS Counter (top-left, visible only in Editor & Development Builds) ---
        TMP_Text fpsText = CreateTMPText(
            "FPSCounterText",
            canvasGo.transform,
            new Vector2(0f, 1f),
            new Vector2(120f, -45f),
            new Vector2(200f, 50f),
            "FPS: 60",
            26f,
            TextAlignmentOptions.Left);
        fpsText.color = new Color(0.85f, 1f, 0.45f, 0.9f);
        FPSCounter fpsCounter = fpsText.gameObject.AddComponent<FPSCounter>();
        fpsCounter.fpsText = fpsText;

        // Attach CombatHUD and wire references
        CombatHUD hud = canvasGo.AddComponent<CombatHUD>();
        hud.weaponAmmoText = weaponAmmoText;
        hud.pickupPromptText = pickupPromptText;
        hud.inventory = Object.FindAnyObjectByType<PlayerInventory>();
        hud.playerPickup = Object.FindAnyObjectByType<PlayerPickup>();
        hud.playerHealth = Object.FindAnyObjectByType<PlayerHealth>();
        hud.playerArmour = Object.FindAnyObjectByType<PlayerArmour>();
        hud.healingInventory = Object.FindAnyObjectByType<HealingInventory>();
        hud.healthBarFill = healthBarFill;
        hud.healthText = healthText;
        hud.armourBarRoot = armourBarBg;
        hud.armourBarFill = armourBarFill;
        hud.armourLevelText = armourLevelText;
        hud.healButtons = healButtonUIs;
        hud.healProgressRoot = healProgressBg;
        hud.healProgressFill = healProgressFill;
        hud.damageFlashOverlay = damageFlashOverlay;
        hud.lowHealthVignette = lowHealthVignette;

        Undo.CollapseUndoOperations(undoGroup);

        // Mark active scene dirty so user is prompted to save
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGo;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
            eventSystem = esGo.AddComponent<EventSystem>();
        }

        // Remove legacy StandaloneInputModule if present
        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Undo.DestroyObjectImmediate(legacyModule);
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        }
    }

    private static void CreateStick(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 anchor,
        Vector2 anchoredPosition,
        float baseSize,
        float knobSize,
        float movementRange,
        string controlPath)
    {
        GameObject baseGo = CreateUIImage(
            name + "Base",
            parent,
            sprite,
            anchor,
            anchoredPosition,
            new Vector2(baseSize, baseSize),
            new Color(1f, 1f, 1f, 0.2f),
            raycastTarget: false);

        GameObject knobGo = CreateUIImage(
            name + "Knob",
            baseGo.transform,
            sprite,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(knobSize, knobSize),
            new Color(1f, 1f, 1f, 0.5f),
            raycastTarget: true);

        OnScreenStick stick = knobGo.AddComponent<OnScreenStick>();
        stick.movementRange = movementRange;
        stick.controlPath = controlPath;
    }

    private static GameObject CreateActionButton(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 anchor,
        Vector2 anchoredPosition,
        float size,
        Color color,
        string controlPath)
    {
        GameObject btnGo = CreateUIImage(
            name,
            parent,
            sprite,
            anchor,
            anchoredPosition,
            new Vector2(size, size),
            color,
            raycastTarget: true);

        OnScreenButton button = btnGo.AddComponent<OnScreenButton>();
        button.controlPath = controlPath;
        return btnGo;
    }

    private static CombatHUD.HealButtonUI CreateHealButton(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 anchoredPosition,
        string controlPath,
        HealItemData itemData,
        string fallbackLabel)
    {
        GameObject btnGo = CreateUIImage(
            name,
            parent,
            sprite,
            new Vector2(0f, 0.5f),
            anchoredPosition,
            new Vector2(115f, 90f),
            new Color(0.35f, 0.35f, 0.35f, 0.4f),
            raycastTarget: true);

        OnScreenButton onScreenButton = btnGo.AddComponent<OnScreenButton>();
        onScreenButton.controlPath = controlPath;

        TMP_Text label = CreateTMPText(
            "Label",
            btnGo.transform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(105f, 80f),
            $"{fallbackLabel}\n0",
            20f,
            TextAlignmentOptions.Center);

        return new CombatHUD.HealButtonUI
        {
            itemData = itemData,
            backgroundImage = btnGo.GetComponent<Image>(),
            labelText = label
        };
    }

    private static Image CreateFilledBar(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(2f, 2f);
        rt.offsetMax = new Vector2(-2f, -2f);

        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
        img.raycastTarget = false;

        return img;
    }

    private static Image CreateFullScreenOverlay(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static GameObject CreateUIImage(
        string name,
        Transform parent,
        Sprite sprite,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        Color color,
        bool raycastTarget)
    {
        GameObject go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycastTarget;

        return go;
    }

    private static TMP_Text CreateTMPText(
        string name,
        Transform parent,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        string defaultText,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        TMP_FontAsset defaultFont = TMP_Settings.LoadDefaultSettings() != null ? TMP_Settings.GetFontAsset() : null;
        if (defaultFont != null)
            tmp.font = defaultFont;

        return tmp;
    }
}
