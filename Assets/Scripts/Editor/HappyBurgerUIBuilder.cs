using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 1-Click Figma UI Builder cho HappyBurger:
/// 1. Tự động cấu hình 20 Icon PNG xuất từ Figma (Assets/Art/UI/Icons/) thành Sprite (2D and UI).
/// 2. Sinh bộ 9-Slice UI Sprites sắc nét đúng bảng màu Figma (Assets/Art/UI/Sprites/).
/// 3. Dựng toàn bộ 8 màn hình UI (01_MainMenu -> 08_LevelUp_BranchMap) lên UICanvas (1080x1920)
///    và nối sẵn vào MoneyManager, ProgressionManager, PlayerUpgradeManager, HRManager, SettingsManager, ThemeManager.
/// </summary>
public static class HappyBurgerUIBuilder
{
    private const string ICONS_DIR = "Assets/Art/UI/Icons";
    private const string FOOD_SPRITES_DIR = "Assets/Art/UI/Food Sprites/Sliced";
    private const string SPRITES_DIR = "Assets/Art/UI/Sprites";
    private const string PREFAB_PATH = "Assets/Prefabs/UI/UICanvas_HappyBurger.prefab";

    private static int activeThemeIndex = 1;

    private const string TITLE_TTF_PATH = "Assets/Art/UI/Font/Baloo_2/static/Baloo2-ExtraBold.ttf";
    private const string BODY_TTF_PATH = "Assets/Art/UI/Font/Nunito/static/Nunito-Bold.ttf";
    private const string TITLE_SDF_PATH = "Assets/Art/UI/Font/Baloo2-ExtraBold SDF.asset";
    private const string BODY_SDF_PATH = "Assets/Art/UI/Font/Nunito-Bold SDF.asset";
    private const string TITLE_OUTLINED_MAT_PATH = "Assets/Art/UI/Font/Baloo2-ExtraBold SDF - Outlined.mat";
    private const string TITLE_WHITE_OUTLINE_MAT_PATH = "Assets/Art/UI/Font/Baloo2-ExtraBold SDF - WhiteOutline.mat";

    private static TMP_FontAsset titleFontAsset;
    private static TMP_FontAsset bodyFontAsset;
    private static Material outlinedTitleMaterial;
    private static Material whiteOutlinedTitleMaterial;

    // Figma color palette
    private static readonly Color ColCream = Hex("#FFF7E0");
    private static readonly Color ColCreamBorder = Hex("#E5B567");
    private static readonly Color ColCardBorder = Hex("#EBD8B7");
    private static readonly Color ColIconBoxBg = Hex("#FFF2D0");
    private static readonly Color ColIconBoxBorder = Hex("#E8A84C");
    private static readonly Color ColBrownText = Hex("#3E2723");
    private static readonly Color ColSubText = Hex("#795548");
    private static readonly Color ColGreenStat = Hex("#1E9E3E");
    private static readonly Color ColOrangeHeader = Hex("#F46224");
    private static readonly Color ColOrangeHeaderLip = Hex("#B83B0B");
    private static readonly Color ColBlueHeader = Hex("#2488E5");
    private static readonly Color ColBlueHeaderLip = Hex("#165DA3");
    private static readonly Color ColGreenBtn = Hex("#1FD138");
    private static readonly Color ColGreenLip = Hex("#118A22");
    private static readonly Color ColOrangeBtn = Hex("#FF931E");
    private static readonly Color ColOrangeLip = Hex("#C46100");
    private static readonly Color ColBlueBtn = Hex("#289EFF");
    private static readonly Color ColBlueLip = Hex("#1267B8");
    private static readonly Color ColGrayBtn = Hex("#909AA6");
    private static readonly Color ColGrayLip = Hex("#5F6873");
    private static readonly Color ColPurpleBtn = Hex("#8B5CF6");
    private static readonly Color ColPurpleLip = Hex("#5B21B6");
    private static readonly Color ColRedBtn = Hex("#EF4444");
    private static readonly Color ColRedLip = Hex("#B91C1C");
    private static readonly Color ColOverlay = new Color(0.11f, 0.14f, 0.18f, 0.72f);

    [MenuItem("HappyBurger/UI/1. Generate 9-Slice Sprites & Configure Icons Only", false, 1)]
    public static void GenerateSpritesAndConfigureIcons()
    {
        EnsureDirectories();
        ConfigureFigmaIcons();
        GenerateAllNineSliceSprites();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HappyBurgerUIBuilder] Đã cấu hình 20 Figma Icons và sinh xong bộ 9-Slice Sprites tại Assets/Art/UI/Sprites/");
    }

    [MenuItem("HappyBurger/UI/2. Build UI - Theme 1 (Classic Diner)", false, 2)]
    public static void BuildUI_Theme1() => BuildAndApplyUIToScene(1);

    [MenuItem("HappyBurger/UI/3. Build UI - Theme 2 (Tropical Beach)", false, 3)]
    public static void BuildUI_Theme2() => BuildAndApplyUIToScene(2);

    [MenuItem("HappyBurger/UI/4. Build UI - Theme 3 (Cinema Lounge)", false, 4)]
    public static void BuildUI_Theme3() => BuildAndApplyUIToScene(3);

    [MenuItem("HappyBurger/UI/5. Update All Customer Order Bubbles", false, 5)]
    public static void UpdateAllCustomerOrderBubbles()
    {
        EnsureDirectories();
        ConfigureFigmaIcons();
        GenerateAllNineSliceSprites();
        EnsureTMPFonts();
        AssetDatabase.Refresh();

        var sp = LoadSprites();
        var ic = LoadIcons();
        Sprite bubbleSp = sp.ContainsKey("OrderBubble_Rounded") ? sp["OrderBubble_Rounded"] : sp["Card_White"];

        Sprite GetFoodSp(string k, string fallback) => ic.ContainsKey(k) ? ic[k] : (ic.ContainsKey(fallback) ? ic[fallback] : null);

        FoodVisualEntry[] fullVisuals = new[]
        {
            new FoodVisualEntry { foodType = FoodType.Burger,   icon = GetFoodSp("Food_Burger", "Icon_Burger"),     bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.Coffee,   icon = GetFoodSp("Food_Coffee", "Icon_Coffee"),     bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.BBQ,      icon = GetFoodSp("Food_BBQ", "Icon_Burger"),        bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.IceCream, icon = GetFoodSp("Food_IceCream", "Icon_Coffee"),   bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.Mocktail, icon = GetFoodSp("Food_Mocktail", "Icon_Coffee"),   bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.Popcorn,  icon = GetFoodSp("Food_Popcorn", "Icon_Burger"),    bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.Hotdog,   icon = GetFoodSp("Food_Hotdog", "Icon_Burger"),     bubbleColor = Color.white },
            new FoodVisualEntry { foodType = FoodType.Cola,     icon = GetFoodSp("Food_Cola", "Icon_Coffee"),       bubbleColor = Color.white }
        };

        var prefabConfigs = new (string path, string defaultIconKey)[]
        {
            ("Assets/Prefabs/AI/Khach.prefab", "Food_Burger"),
            ("Assets/Prefabs/AI/KhachCafe.prefab", "Food_Coffee"),
            ("Assets/Prefabs/AI/KhachTakeAway.prefab", "Food_Burger"),
            ("Assets/Prefabs/car.prefab", "Food_Burger"),
            ("Assets/Prefabs/Theme 2/AI/Khach_Beach_BBQ.prefab", "Food_BBQ"),
            ("Assets/Prefabs/Theme 2/AI/Khach_Beach_Bar.prefab", "Food_IceCream"),
            ("Assets/Prefabs/Theme 3/AI/Khach_Cinema_Snack.prefab", "Food_Popcorn"),
            ("Assets/Prefabs/Theme 3/AI/Khach_Cinema_Lounge.prefab", "Food_Cola")
        };

        int updatedCount = 0;
        foreach (var (prefabPath, iconKey) in prefabConfigs)
        {
            if (!File.Exists(prefabPath)) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform orderCanvasTr = root.transform.Find("OrderCanvas");
                if (orderCanvasTr == null)
                {
                    Canvas c = root.GetComponentInChildren<Canvas>(true);
                    if (c != null) orderCanvasTr = c.transform;
                }

                if (orderCanvasTr != null)
                {
                    RectTransform canvasRt = orderCanvasTr.GetComponent<RectTransform>();
                    float cw = (canvasRt != null && canvasRt.sizeDelta.x > 1f) ? canvasRt.sizeDelta.x : 200f;
                    float ch = (canvasRt != null && canvasRt.sizeDelta.y > 1f) ? canvasRt.sizeDelta.y : 175f;

                    float bw = cw;
                    float bh = ch;
                    Vector2 bgCenter = Vector2.zero;

                    // Update BubbleBG to crisp rounded speech bubble with pointer tail
                    Transform bgTr = orderCanvasTr.Find("BubbleBG");
                    if (bgTr != null)
                    {
                        RectTransform bgRt = bgTr.GetComponent<RectTransform>();
                        if (bgRt != null && bgRt.sizeDelta.x > 1f && bgRt.sizeDelta.y > 1f)
                        {
                            bw = bgRt.sizeDelta.x;
                            bh = bgRt.sizeDelta.y;
                            bgCenter = bgRt.anchoredPosition;
                        }
                        Image bgImg = bgTr.GetComponent<Image>();
                        if (bgImg != null)
                        {
                            bgImg.sprite = bubbleSp;
                            bgImg.type = Image.Type.Simple;
                            bgImg.preserveAspect = true;
                            bgImg.color = Color.white;
                        }
                    }

                    float bodyCenterY = bgCenter.y + bh * 0.08f; // Vertically centered inside rounded bubble body above tail

                    // Center FoodIcon on left-center of bubble body
                    Transform iconTr = orderCanvasTr.Find("FoodIcon");
                    if (iconTr != null)
                    {
                        RectTransform iconRt = iconTr.GetComponent<RectTransform>();
                        if (iconRt != null)
                        {
                            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                            iconRt.pivot = new Vector2(0.5f, 0.5f);
                            iconRt.anchoredPosition = new Vector2(bgCenter.x - bw * 0.16f, bodyCenterY);
                            iconRt.sizeDelta = new Vector2(bw * 0.44f, bh * 0.54f);
                        }
                        Image iconImg = iconTr.GetComponent<Image>();
                        if (iconImg != null)
                        {
                            iconImg.sprite = GetFoodSp(iconKey, "Icon_Burger");
                            iconImg.preserveAspect = true;
                            iconImg.color = Color.white;
                        }
                    }

                    // Center & enlarge QuantityText (number only, no 'x') on right-center of bubble body
                    TextMeshProUGUI qtyTmp = orderCanvasTr.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (qtyTmp != null)
                    {
                        // Ensure QuantityText sits directly under OrderCanvas so its coordinates match FoodIcon cleanly
                        if (qtyTmp.transform.parent != orderCanvasTr)
                        {
                            qtyTmp.transform.SetParent(orderCanvasTr, false);
                        }
                        qtyTmp.transform.SetAsLastSibling();

                        RectTransform qtyRt = qtyTmp.GetComponent<RectTransform>();
                        if (qtyRt != null)
                        {
                            qtyRt.anchorMin = new Vector2(0.5f, 0.5f);
                            qtyRt.anchorMax = new Vector2(0.5f, 0.5f);
                            qtyRt.pivot = new Vector2(0.5f, 0.5f);
                            qtyRt.anchoredPosition = new Vector2(bgCenter.x + bw * 0.22f, bodyCenterY - bh * 0.01f);
                            qtyRt.sizeDelta = new Vector2(bw * 0.34f, bh * 0.54f);
                        }
                        if (titleFontAsset != null) qtyTmp.font = titleFontAsset;
                        qtyTmp.fontStyle = FontStyles.Normal;
                        qtyTmp.color = ColBrownText;
                        qtyTmp.alignment = TextAlignmentOptions.Center;
                        qtyTmp.enableAutoSizing = true;
                        qtyTmp.fontSizeMin = 12f;
                        qtyTmp.fontSizeMax = Mathf.Max(36f, bh * 0.48f);
                        qtyTmp.text = "1";
                    }
                }

                // Wire CustomerAI foodVisuals for all 8 foods
                CustomerAI cai = root.GetComponent<CustomerAI>();
                if (cai != null)
                {
                    cai.foodVisuals = fullVisuals;
                }

                // Wire TakeAwayCustomer food sprites
                TakeAwayCustomer tac = root.GetComponent<TakeAwayCustomer>();
                if (tac != null)
                {
                    tac.burgerSprite = GetFoodSp("Food_Burger", "Icon_Burger");
                    tac.coffeeSprite = GetFoodSp("Food_Coffee", "Icon_Coffee");
                    tac.burgerBubbleColor = Color.white;
                    tac.coffeeBubbleColor = Color.white;
                    tac.extraFoodVisuals = fullVisuals;
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                updatedCount++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[HappyBurgerUIBuilder] Đã cập nhật Order Bubble đẹp + 8 Food Sprites + Font Baloo2 cho {updatedCount} Prefab khách hàng!");
    }

    [MenuItem("HappyBurger/UI/6. Create Loading Screen in Hierarchy (Keep Scene UI)", false, 6)]
    public static void CreateLoadingScreenInHierarchyOnly()
    {
        EnsureDirectories();
        ConfigureFigmaIcons();
        GenerateAllNineSliceSprites();
        EnsureTMPFonts();
        AssetDatabase.Refresh();

        var sprites = LoadSprites();
        var icons = LoadIcons();
        activeThemeIndex = ResolveCurrentThemeIndex();

        GameObject loadingCanvas = SetupLoadingScreenManager(sprites, icons, keepVisible: true);
        if (loadingCanvas != null)
            Selection.activeGameObject = loadingCanvas;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log($"[HappyBurgerUIBuilder] Đã tạo sẵn LoadingScreenManager -> LoadingCanvas trong Hierarchy (Theme {activeThemeIndex}) để chỉnh sửa & thuyết trình. Khi bấm Play sẽ tự ẩn an toàn.");
    }

    [MenuItem("HappyBurger/UI/7. Polish All Floor Upgrade Pads (Theme-Aware)", false, 7)]
    public static void PolishAllFloorUpgradePads()
    {
        EnsureDirectories();
        ConfigureFigmaIcons();
        GenerateAllNineSliceSprites();
        EnsureTMPFonts();
        AssetDatabase.Refresh();

        var sp = LoadSprites();
        var ic = LoadIcons();
        activeThemeIndex = ResolveCurrentThemeIndex();

        string frameKey = activeThemeIndex == 2 ? "FloorPad_Frame_T2" : (activeThemeIndex == 3 ? "FloorPad_Frame_T3" : "FloorPad_Frame_T1");
        Sprite frameSprite = sp.ContainsKey(frameKey) ? sp[frameKey] : (sp.ContainsKey("Panel_Cream") ? sp["Panel_Cream"] : null);
        Sprite innerSprite = sp.ContainsKey("FloorPad_Inner") ? sp["FloorPad_Inner"] : null;
        Sprite pillSprite = sp.ContainsKey("Pill_White") ? sp["Pill_White"] : null;
        Sprite cashSprite = ic.ContainsKey("Icon_Cash") ? ic["Icon_Cash"] : null;

        Color innerColor = activeThemeIndex == 2
            ? new Color(0.05f, 0.19f, 0.24f, 0.82f)
            : (activeThemeIndex == 3 ? new Color(0.12f, 0.08f, 0.22f, 0.84f) : new Color(0.08f, 0.15f, 0.11f, 0.82f));
        Color fillColor = activeThemeIndex == 2
            ? new Color(0.10f, 0.90f, 0.72f, 0.60f)
            : (activeThemeIndex == 3 ? new Color(1.00f, 0.78f, 0.22f, 0.56f) : new Color(0.14f, 0.88f, 0.36f, 0.60f));
        Color pillColor = activeThemeIndex == 2
            ? Hex("#FF8A2B")
            : (activeThemeIndex == 3 ? Hex("#E11D48") : Hex("#22B845"));
        Color costColor = activeThemeIndex == 2 ? Color.white : Hex("#FFF5B8");

        BuildingUpgrade[] upgrades = Object.FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int styledCount = 0;

        foreach (BuildingUpgrade bu in upgrades)
        {
            if (bu == null) continue;

            GameObject canvasObj = bu.upgradeCanvas;
            if (canvasObj == null)
            {
                if (!bu.autoCreateFloorPad) continue;
                canvasObj = new GameObject("AutoUpgradePad");
                canvasObj.transform.SetParent(bu.transform, false);
                canvasObj.transform.localPosition = bu.padLocalOffset;
                canvasObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                canvasObj.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
                Canvas c = canvasObj.AddComponent<Canvas>();
                c.renderMode = RenderMode.WorldSpace;
                RectTransform crt = canvasObj.GetComponent<RectTransform>();
                crt.sizeDelta = new Vector2(bu.padWorldSize.x * 100f, bu.padWorldSize.y * 100f);
                bu.upgradeCanvas = canvasObj;
            }

            // Preserve existing position, rotation, scale, and sizeDelta of upgradeCanvas!
            for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);
            }

            // 1. Rounded square outer frame
            GameObject bgObj = CreateFullStretch("PadBG", canvasObj.transform);
            Image bgImg = bgObj.AddComponent<Image>();
            if (frameSprite != null)
            {
                bgImg.sprite = frameSprite;
                bgImg.type = Image.Type.Sliced;
            }
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // 2. Translucent rounded inner core + Mask for rising progress fill
            GameObject innerMaskObj = new GameObject("InnerMask", typeof(RectTransform));
            innerMaskObj.transform.SetParent(bgObj.transform, false);
            RectTransform imRt = innerMaskObj.GetComponent<RectTransform>();
            imRt.anchorMin = Vector2.zero;
            imRt.anchorMax = Vector2.one;
            imRt.offsetMin = new Vector2(10f, 10f);
            imRt.offsetMax = new Vector2(-10f, -10f);
            Image imImg = innerMaskObj.AddComponent<Image>();
            if (innerSprite != null)
            {
                imImg.sprite = innerSprite;
                imImg.type = Image.Type.Sliced;
            }
            imImg.color = innerColor;
            imImg.raycastTarget = false;
            Mask mask = innerMaskObj.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            // 3. Vertical rising progress fill when standing on pad (sprite required for Image.Type.Filled!)
            GameObject fillObj = CreateFullStretch("ProgressFill", innerMaskObj.transform);
            Image fillImg = fillObj.AddComponent<Image>();
            if (innerSprite != null) fillImg.sprite = innerSprite;
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Vertical;
            fillImg.fillOrigin = (int)Image.OriginVertical.Bottom;
            fillImg.fillAmount = 0f;
            fillImg.raycastTarget = false;

            // 4. LabelText (top half, Baloo2 + outline)
            GameObject lblObj = new GameObject("LabelText", typeof(RectTransform));
            lblObj.transform.SetParent(bgObj.transform, false);
            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.08f, 0.50f);
            lblRt.anchorMax = new Vector2(0.92f, 0.90f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTmp = lblObj.AddComponent<TextMeshProUGUI>();
            if (titleFontAsset != null) lblTmp.font = titleFontAsset;
            if (outlinedTitleMaterial != null) lblTmp.fontSharedMaterial = outlinedTitleMaterial;
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.enableAutoSizing = true;
            lblTmp.fontSizeMin = 13f;
            lblTmp.fontSizeMax = 26f;
            lblTmp.color = Color.white;
            lblTmp.textWrappingMode = TextWrappingModes.Normal;
            lblTmp.raycastTarget = false;
            int nextLv = bu.startUnbuilt ? (bu.currentLevel + 1) : (bu.currentLevel + 2);
            string action = (bu.startUnbuilt && bu.currentLevel == 0) ? "XÂY" : $"LV.{nextLv}";
            lblTmp.text = string.IsNullOrEmpty(bu.displayName) ? action : $"{action}\n{bu.displayName}";

            // 5. Rounded Cost Pill (bottom half) with Cash Icon + CostText
            GameObject pillObj = new GameObject("CostPill", typeof(RectTransform));
            pillObj.transform.SetParent(bgObj.transform, false);
            RectTransform pillRt = pillObj.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.10f, 0.11f);
            pillRt.anchorMax = new Vector2(0.90f, 0.45f);
            pillRt.offsetMin = Vector2.zero;
            pillRt.offsetMax = Vector2.zero;
            Image pillImg = pillObj.AddComponent<Image>();
            if (pillSprite != null)
            {
                pillImg.sprite = pillSprite;
                pillImg.type = Image.Type.Sliced;
            }
            pillImg.color = pillColor;
            pillImg.raycastTarget = false;

            if (cashSprite != null)
            {
                GameObject iconObj = new GameObject("CashIcon", typeof(RectTransform));
                iconObj.transform.SetParent(pillObj.transform, false);
                RectTransform iRt = iconObj.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0.06f, 0.15f);
                iRt.anchorMax = new Vector2(0.35f, 0.85f);
                iRt.offsetMin = Vector2.zero;
                iRt.offsetMax = Vector2.zero;
                Image iImg = iconObj.AddComponent<Image>();
                iImg.sprite = cashSprite;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            GameObject costObj = new GameObject("CostText", typeof(RectTransform));
            costObj.transform.SetParent(pillObj.transform, false);
            RectTransform costRt = costObj.GetComponent<RectTransform>();
            costRt.anchorMin = new Vector2(cashSprite != null ? 0.34f : 0.08f, 0.06f);
            costRt.anchorMax = new Vector2(0.94f, 0.94f);
            costRt.offsetMin = Vector2.zero;
            costRt.offsetMax = Vector2.zero;
            TextMeshProUGUI costTmp = costObj.AddComponent<TextMeshProUGUI>();
            if (titleFontAsset != null) costTmp.font = titleFontAsset;
            if (outlinedTitleMaterial != null) costTmp.fontSharedMaterial = outlinedTitleMaterial;
            costTmp.alignment = TextAlignmentOptions.Center;
            costTmp.enableAutoSizing = true;
            costTmp.fontSizeMin = 16f;
            costTmp.fontSizeMax = 34f;
            costTmp.color = costColor;
            costTmp.raycastTarget = false;
            int previewCost = (bu.upgradeCosts != null && bu.upgradeCosts.Length > 0) ? bu.upgradeCosts[Mathf.Clamp(bu.currentLevel, 0, bu.upgradeCosts.Length - 1)] : 50;
            costTmp.text = "$" + (previewCost >= 1000 ? (previewCost / 1000f).ToString("0.##") + "K" : previewCost.ToString());

            bu.labelText = lblTmp;
            bu.costText = costTmp;
            bu.progressFillImage = fillImg;

            EditorUtility.SetDirty(canvasObj);
            EditorUtility.SetDirty(bu);
            styledCount++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log($"[HappyBurgerUIBuilder] Đã làm đẹp {styledCount} ô Floor Upgrade Pad theo bảng màu Theme {activeThemeIndex} (giữ nguyên 100% vị trí & kích thước)!");
    }

    public static void BuildAndApplyUIToScene(int forcedThemeIndex = 0)
    {
        EnsureDirectories();
        ConfigureFigmaIcons();
        GenerateAllNineSliceSprites();
        EnsureTMPFonts();
        AssetDatabase.Refresh();

        var sprites = LoadSprites();
        var icons = LoadIcons();
        activeThemeIndex = (forcedThemeIndex >= 1 && forcedThemeIndex <= 3) ? forcedThemeIndex : ResolveCurrentThemeIndex();

        // Ensure EventSystem exists
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Find or create UICanvas
        GameObject canvasObj = GameObject.Find("UICanvas");
        if (canvasObj == null)
        {
            Canvas existing = Object.FindFirstObjectByType<Canvas>();
            if (existing != null && existing.renderMode == RenderMode.ScreenSpaceOverlay)
                canvasObj = existing.gameObject;
        }
        if (canvasObj == null)
        {
            canvasObj = new GameObject("UICanvas");
        }

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        if (canvas == null) canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            canvasObj.AddComponent<GraphicRaycaster>();

        // Preserve any previous non-Figma UI safely under _Legacy_UI_Backup (disabled)
        Transform oldFigmaRoot = canvasObj.transform.Find("FigmaUI_Root");
        if (oldFigmaRoot != null)
            Object.DestroyImmediate(oldFigmaRoot.gameObject);

        List<Transform> legacyChildren = new List<Transform>();
        for (int i = 0; i < canvasObj.transform.childCount; i++)
        {
            Transform ch = canvasObj.transform.GetChild(i);
            if (ch.name != "_Legacy_UI_Backup")
                legacyChildren.Add(ch);
        }
        if (legacyChildren.Count > 0)
        {
            Transform backup = canvasObj.transform.Find("_Legacy_UI_Backup");
            if (backup == null)
            {
                GameObject bk = new GameObject("_Legacy_UI_Backup", typeof(RectTransform));
                bk.transform.SetParent(canvasObj.transform, false);
                backup = bk.transform;
            }
            foreach (var ch in legacyChildren)
                ch.SetParent(backup, true);
            backup.gameObject.SetActive(false);
        }

        // Create root container
        GameObject root = CreateFullStretch("FigmaUI_Root", canvasObj.transform);
        HappyBurgerUIController uiCtrl = canvasObj.GetComponent<HappyBurgerUIController>();
        if (uiCtrl == null) uiCtrl = canvasObj.AddComponent<HappyBurgerUIController>();
        uiCtrl.showMainMenuOnStart = (activeThemeIndex == 1);
        uiCtrl.btnGreenSprite = sprites["Btn_Green"];
        uiCtrl.btnOrangeSprite = sprites["Btn_Orange"];
        uiCtrl.btnGraySprite = sprites["Btn_Gray"];

        // Build all 15 screens (HUD -> MainMenu -> Popups so every popup renders ABOVE MainMenu!)
        BuildScreen02_HUD(root.transform, sprites, icons, uiCtrl);
        BuildScreen01_MainMenu(root.transform, sprites, icons, uiCtrl);
        BuildScreen03_PlayerUpgrade(root.transform, sprites, icons);
        BuildScreen04_StaffHR(root.transform, sprites, icons);
        BuildScreen05_Settings(root.transform, sprites, icons, uiCtrl);
        BuildScreen06_Shop(root.transform, sprites, icons, uiCtrl);
        BuildScreen07_OfflineReward(root.transform, sprites, icons, uiCtrl);
        BuildScreen08_BranchMap(root.transform, sprites, icons, uiCtrl);
        BuildScreen09_Win(root.transform, sprites, icons, uiCtrl);
        BuildScreen10_UnlockBurgerMachine(root.transform, sprites, icons, uiCtrl);
        BuildScreen11_Unlock(root.transform, sprites, icons, uiCtrl);
        BuildScreen12_Introduction(root.transform, sprites, icons, uiCtrl);
        BuildScreen13_Mechanic(root.transform, sprites, icons, uiCtrl);
        BuildScreen14_Booster(root.transform, sprites, icons, uiCtrl);
        BuildScreen15_LevelUpPopup(root.transform, sprites, icons, uiCtrl);
        BuildScreen16_DailyMission(root.transform, sprites, icons, uiCtrl);
        BuildScreen17_LevelRewards(root.transform, sprites, icons, uiCtrl);

        // Apply 1024x1024 GameIcon to Unity PlayerSettings if present
        ApplyGameIconToPlayerSettings();

        // Setup LoadingScreenManager in scene so map transitions show polished Loading UI
        SetupLoadingScreenManager(sprites, icons);

        // Disable ThemeManager auto runtime UI so Figma BranchMap takes over cleanly
        ThemeManager tm = Object.FindFirstObjectByType<ThemeManager>();
        if (tm != null)
        {
            tm.autoCreateMapUI = false;
            EditorUtility.SetDirty(tm);
        }

        // Save reusable prefab per theme
        string targetPrefabPath = activeThemeIndex == 1 ? PREFAB_PATH : $"Assets/Prefabs/UI/UICanvas_Theme{activeThemeIndex}.prefab";
        string prefabDir = Path.GetDirectoryName(targetPrefabPath);
        if (!Directory.Exists(prefabDir)) Directory.CreateDirectory(prefabDir);
        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);

        EditorUtility.SetDirty(canvasObj);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log($"[HappyBurgerUIBuilder] HOÀN TẤT (Theme {activeThemeIndex})! Đã dựng đủ UI lên UICanvas, nối xong Manager và lưu Prefab tại {targetPrefabPath}");
    }

    // =========================================================================
    // SCREEN 01: MAIN MENU OVERLAY
    // =========================================================================
    private static void BuildScreen01_MainMenu(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        string bgKey = activeThemeIndex == 2 ? "MainMenu_BeachBG" : (activeThemeIndex == 3 ? "MainMenu_CinemaBG" : "MainMenu_BG");
        string raysKey = activeThemeIndex == 2 ? "MainMenu_BeachRays" : (activeThemeIndex == 3 ? "MainMenu_CinemaRays" : "MainMenu_Rays");
        string circleKey = activeThemeIndex == 2 ? "Circle_BeachEmblem" : (activeThemeIndex == 3 ? "Circle_CinemaEmblem" : "Circle_Emblem");
        string subTitle = activeThemeIndex == 2 ? "TROPICAL BEACH RESORT" : (activeThemeIndex == 3 ? "CINEMA LOUNGE" : "RESTAURANT TYCOON");
        Color stripeA = activeThemeIndex == 2 ? Hex("#00B4D8") : (activeThemeIndex == 3 ? Hex("#7B2CBF") : Hex("#D9381E"));
        Color stripeB = activeThemeIndex == 2 ? Hex("#FFF3B0") : Hex("#FFF7E0");

        GameObject panel = CreateFullStretch("01_MainMenu", parent);
        Image bg = panel.AddComponent<Image>();
        bg.sprite = sp.ContainsKey(bgKey) ? sp[bgKey] : (sp.ContainsKey("MainMenu_BG") ? sp["MainMenu_BG"] : null);
        bg.color = Color.white;
        panel.AddComponent<RectMask2D>(); // Keep rotating oversized sunburst rays clipped cleanly to screen bounds

        // Animated rotating + pulsing sunburst rays radiating behind the Center Emblem (4800x4800 covers 21:9)
        if (sp.ContainsKey(raysKey))
        {
            GameObject rays = CreateRect("MainMenu_SunburstRays", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 175), new Vector2(4800, 4800));
            Image rImg = rays.AddComponent<Image>();
            rImg.sprite = sp[raysKey];
            rImg.raycastTarget = false;
            ctrl.mainMenuRaysRect = rays.GetComponent<RectTransform>();
        }

        // Festive top awning stripe across top of Main Menu
        GameObject topAwning = CreateRect("MainMenu_TopAwning", panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40), new Vector2(0, 88));
        HorizontalLayoutGroup ahlg = topAwning.AddComponent<HorizontalLayoutGroup>();
        ahlg.spacing = 0;
        ahlg.childControlWidth = true;
        ahlg.childControlHeight = true;
        ahlg.childForceExpandWidth = true;
        ahlg.childForceExpandHeight = true;
        for (int i = 0; i < 10; i++)
        {
            GameObject stripe = new GameObject("Stripe_" + i, typeof(RectTransform));
            stripe.transform.SetParent(topAwning.transform, false);
            Image sImg = stripe.AddComponent<Image>();
            sImg.sprite = sp["Awning_White"];
            sImg.color = (i % 2 == 0) ? stripeA : stripeB;
            sImg.type = Image.Type.Sliced;
        }

        // Top-right Settings button
        ctrl.mainSettingsButton = CreateQuickSquareBtn("Main_SettingsBtn", panel.transform, sp["QuickBtn_Cream"], ic["Icon_Settings"], "", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-84, -148), 108, Hex("#8E96A0"));

        // Title Ribbon
        GameObject ribbon = CreateRect("TitleRibbon", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -340), new Vector2(780, 148));
        Image ribImg = ribbon.AddComponent<Image>();
        ribImg.sprite = GetThemeHeaderSprite(sp);
        ribImg.type = Image.Type.Sliced;
        CreateTMP("TitleText", ribbon.transform, "HAPPY BURGER", 66, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        GameObject sub = CreateRect("Subtitle", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -455), new Vector2(600, 50));
        CreateTMP("SubText", sub.transform, subTitle, 30, Hex("#FFF8DC"), FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        // Central Theme Food Emblem (BBQ for Theme 2, Popcorn for Theme 3, Burger for Theme 1)
        GameObject emblem = CreateRect("Hero_Burger_Emblem", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 175), new Vector2(344, 344));
        ctrl.mainMenuEmblemRect = emblem.GetComponent<RectTransform>();
        Image embImg = emblem.AddComponent<Image>();
        embImg.sprite = sp.ContainsKey(circleKey) ? sp[circleKey] : sp["Circle_Emblem"];
        GameObject burgerObj = CreateRect("BurgerIcon", emblem.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236, 236));
        Image bImg = burgerObj.AddComponent<Image>();
        bImg.sprite = GetThemeMainFoodSprite(ic);
        bImg.preserveAspect = true;

        // Primary Green PLAY CTA
        ctrl.mainPlayButton = CreateTactileButton("Btn_PLAY", panel.transform, sp["Btn_Green"], "PLAY", 54, new Vector2(0.5f, 0.5f), new Vector2(0, -195), new Vector2(560, 144));

        // Bottom 3 Quick Buttons Row
        GameObject row = CreateRect("QuickRow", panel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 340), new Vector2(560, 170));
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 48;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        ctrl.mainBranchesButton = CreateLabeledQuickBtn("Quick_Branches", row.transform, sp["QuickBtn_Cream"], ic["Icon_Map"], "BRANCHES", 128);
        ctrl.mainShopButton = CreateLabeledQuickBtn("Quick_Shop", row.transform, sp["QuickBtn_Cream"], ic["Icon_Shop"], "SHOP", 128);
        ctrl.mainDailyButton = CreateLabeledQuickBtn("Quick_Daily", row.transform, sp["QuickBtn_Cream"], ic["Icon_Gift"], "DAILY", 128);

        ctrl.mainMenuPanel = panel;
        panel.SetActive(false);
    }

    // =========================================================================
    // SCREEN 02: IN-GAME HUD
    // =========================================================================
    private static void BuildScreen02_HUD(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        GameObject hud = CreateFullStretch("02_InGame_HUD", parent);
        const float topBarY = -88f; // Exact shared vertical centerline (~36-52px top safe margin on 1080x1920)

        // --- TOP-LEFT: Settings Gear (clean neutral gray icon) ---
        ctrl.hudSettingsButton = CreateQuickSquareBtn("HUD_SettingsBtn", hud.transform, sp["QuickBtn_Cream"], ic["Icon_Settings"], "", new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, topBarY), 100, Hex("#8E96A0"));

        // --- TOP-CENTER: Star Level Bar (larger, clickable -> opens 10 Level Rewards popup!) ---
        GameObject starBar = CreateRect("HUD_StarLevelBar", hud.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, topBarY), new Vector2(384, 80));
        Image track = starBar.AddComponent<Image>();
        track.sprite = sp["Progress_Track"];
        track.type = Image.Type.Sliced;
        AddSoftDropShadow(starBar);
        Button starBarBtn = starBar.AddComponent<Button>();
        starBarBtn.targetGraphic = track;
        ctrl.hudProgressBarButton = starBarBtn;

        // Pill mask matching Progress_Track inner contour so StarFill stays perfectly rounded & snug
        GameObject fillMaskObj = CreateRect("StarFillMask", starBar.transform, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        RectTransform maskRt = fillMaskObj.GetComponent<RectTransform>();
        maskRt.offsetMin = new Vector2(6, 6);
        maskRt.offsetMax = new Vector2(-6, -6);
        Image maskImg = fillMaskObj.AddComponent<Image>();
        maskImg.sprite = sp["Pill_White"];
        maskImg.type = Image.Type.Sliced;
        Mask maskComp = fillMaskObj.AddComponent<Mask>();
        maskComp.showMaskGraphic = false;

        GameObject fillObj = CreateFullStretch("StarFill", fillMaskObj.transform);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = sp["Progress_FillGreen"];
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 0f;

        TextMeshProUGUI starCountTxt = CreateTMP("StarCountText", starBar.transform, "0 / 15", 30, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(26, 0), Vector2.zero, true);
        ApplyOutlinedTitleMaterial(starCountTxt);

        // Star icon + level number on left edge (number only, no "Lv.")
        GameObject starIconObj = CreateRect("StarIcon", starBar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(108, 108));
        Image starIconImg = starIconObj.AddComponent<Image>();
        starIconImg.sprite = ic["Icon_Star"];
        starIconImg.preserveAspect = true;
        TextMeshProUGUI lvBadgeTxt = CreateTMP("LevelBadgeText", starIconObj.transform, "1", 38, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0, -2), Vector2.zero, true);

        // --- TOP-RIGHT: Currency Pill (compact width, centered MoneyText, border + drop shadow) ---
        GameObject cashPill = CreateRect("HUD_CurrencyPill", hud.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-142, topBarY), new Vector2(224, 72));
        Image pillImg = cashPill.AddComponent<Image>();
        pillImg.sprite = sp["Pill_White"];
        pillImg.type = Image.Type.Sliced;
        AddSoftDropShadow(cashPill);

        GameObject cashIcon = CreateRect("CashIcon", cashPill.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(70, 70));
        Image cImg = cashIcon.AddComponent<Image>();
        cImg.sprite = ic["Icon_Cash"];
        cImg.preserveAspect = true;

        TextMeshProUGUI moneyTxt = CreateTMP("MoneyText", cashPill.transform, "$ 0", 34, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
        RectTransform moneyRt = moneyTxt.GetComponent<RectTransform>();
        moneyRt.offsetMin = new Vector2(44, 0);
        moneyRt.offsetMax = new Vector2(-14, 0);
        moneyTxt.enableAutoSizing = true;
        moneyTxt.fontSizeMin = 22;
        moneyTxt.fontSizeMax = 34;

        // --- TOP-RIGHT (BELOW CASH): Gem Pill ---
        GameObject gemPill = CreateRect("HUD_GemPill", hud.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-142, topBarY - 80f), new Vector2(224, 66));
        Image gemPillImg = gemPill.AddComponent<Image>();
        gemPillImg.sprite = sp["Pill_White"];
        gemPillImg.type = Image.Type.Sliced;
        AddSoftDropShadow(gemPill);

        GameObject gemIcon = CreateRect("GemIcon", gemPill.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(56, 56));
        Image gImg = gemIcon.AddComponent<Image>();
        gImg.sprite = ic["Icon_Gem"];
        gImg.preserveAspect = true;

        TextMeshProUGUI gemTxt = CreateTMP("GemText", gemPill.transform, "0", 32, Hex("#7B2CBF"), FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
        RectTransform gemRt = gemTxt.GetComponent<RectTransform>();
        gemRt.offsetMin = new Vector2(44, 0);
        gemRt.offsetMax = new Vector2(-14, 0);
        gemTxt.enableAutoSizing = true;
        gemTxt.fontSizeMin = 22;
        gemTxt.fontSizeMax = 32;
        ctrl.gemCountText = gemTxt;

        // --- TOP-CENTER: Current Goal Pill (positioned cleanly below Gem Pill so zero overlap at 9:16 & 9:20) ---
        GameObject goalPill = CreateRect("HUD_GoalBanner", hud.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -242), new Vector2(700, 74));
        Image goalImg = goalPill.AddComponent<Image>();
        goalImg.sprite = sp["Pill_White"];
        goalImg.type = Image.Type.Sliced;
        AddSoftDropShadow(goalPill);
        TextMeshProUGUI goalTxt = CreateTMP("CurrentGoalText", goalPill.transform, "GOAL: Build Grill Machine #1", 28, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
        RectTransform goalRt = goalTxt.GetComponent<RectTransform>();
        goalRt.offsetMin = new Vector2(36, 4);
        goalRt.offsetMax = new Vector2(-36, -4);
        goalTxt.enableAutoSizing = true;
        goalTxt.fontSizeMin = 20;
        goalTxt.fontSizeMax = 28;

        // --- LEVEL UP BANNER (hidden until level up) ---
        GameObject lvUpBanner = CreateRect("HUD_LevelUpBanner", hud.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -284), new Vector2(560, 84));
        Image lubImg = lvUpBanner.AddComponent<Image>();
        lubImg.sprite = sp["Header_Orange"];
        lubImg.type = Image.Type.Sliced;
        TextMeshProUGUI lvUpTxt = CreateTMP("LevelUpBannerText", lvUpBanner.transform, "LEVEL UP!", 36, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
        lvUpBanner.SetActive(false);

        // --- SIDE QUICK BUTTONS (labels tucked inside bottom edge with dark green text + thick white outline) ---
        Sprite badgeSp = sp["Btn_CloseRed"];
        Sprite questionSp = ic.ContainsKey("Icon_Question") ? ic["Icon_Question"] : ic["Icon_Settings"];
        // Left side: Daily Gift, Daily Mission (Theme main food icon), Super Booster, Tutorial Guide (? icon)
        ctrl.hudDailyButton = CreateQuickSquareBtn("HUD_DailyBtn", hud.transform, sp["QuickBtn_Cream"], ic["Icon_Gift"], "GIFT", new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -340), 112, null, true, badgeSp);
        Transform giftBadgeTr = ctrl.hudDailyButton.transform.Find("NotificationBadge");
        if (giftBadgeTr != null) ctrl.giftNotificationBadge = giftBadgeTr.gameObject;
        ctrl.hudMissionButton = CreateQuickSquareBtn("HUD_MissionBtn", hud.transform, sp["QuickBtn_Cream"], GetThemeMainFoodSprite(ic), "MISSION", new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -472), 112, null, true, badgeSp);
        Transform missionBadgeTr = ctrl.hudMissionButton.transform.Find("NotificationBadge");
        if (missionBadgeTr != null) ctrl.missionNotificationBadge = missionBadgeTr.gameObject;
        ctrl.hudBoosterButton = CreateQuickSquareBtn("HUD_BoosterBtn", hud.transform, sp["QuickBtn_Cream"], ic["Icon_ProfitsUp"], "BOOST", new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -604), 112, null, true, badgeSp);
        ctrl.hudGuideButton = CreateQuickSquareBtn("HUD_GuideBtn", hud.transform, sp["QuickBtn_Cream"], questionSp, "GUIDE", new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -736), 112);

        // Right side: Shop & Branches Map
        ctrl.hudShopButton = CreateQuickSquareBtn("HUD_ShopBtn", hud.transform, sp["QuickBtn_Cream"], ic["Icon_Shop"], "SHOP", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-84, -340), 112, null, true, badgeSp);
        ctrl.hudBranchesButton = CreateQuickSquareBtn("HUD_BranchesBtn", hud.transform, sp["QuickBtn_Cream"], ic["Icon_Map"], "MAP", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-84, -472), 112, null, true, badgeSp);

        // Wire MoneyManager & ProgressionManager
        MoneyManager mm = Object.FindFirstObjectByType<MoneyManager>();
        if (mm != null)
        {
            mm.moneyText = moneyTxt;
            EditorUtility.SetDirty(mm);
        }

        ProgressionManager pm = Object.FindFirstObjectByType<ProgressionManager>();
        if (pm != null)
        {
            pm.levelBadgeText = lvBadgeTxt;
            pm.starFillImage = fillImg;
            pm.starCountText = starCountTxt;
            pm.currentGoalText = goalTxt;
            pm.levelUpBanner = lvUpBanner;
            pm.levelUpBannerText = lvUpTxt;
            EditorUtility.SetDirty(pm);
        }
    }

    // =========================================================================
    // SCREEN 03: PLAYER UPGRADE POPUP
    // =========================================================================
    private static void BuildScreen03_PlayerUpgrade(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic)
    {
        var popup = CreateModalPopup("03_Player_Upgrade", parent, sp, "UPGRADE", 920, 960, false);

        GameObject list = CreateCardListContainer(popup.body.transform, 130, 44);

        var c1 = CreateFeatureCard(list.transform, sp, ic["Icon_MoveSpeed"], "MOVE SPEED", "Walk faster across the restaurant", "5.0 -> 6.0 m/s", "$150", sp["Btn_Green"]);
        var c2 = CreateFeatureCard(list.transform, sp, ic["Icon_Capacity"], "STACK CAPACITY", "Carry more burgers & drinks", "5 -> 7 items", "$250", sp["Btn_Orange"]);
        var c3 = CreateFeatureCard(list.transform, sp, ic["Icon_ProfitsUp"], "FOOD PROFITS", "Earn extra cash from every order", "Lv.MAX (+50%)", "MAX", sp["Btn_Gray"]);
        c3.button.interactable = false;

        // Wire PlayerUpgradeManager
        PlayerUpgradeManager pum = Object.FindFirstObjectByType<PlayerUpgradeManager>();
        if (pum != null)
        {
            pum.upgradePanel = popup.overlay;
            pum.closeButton = popup.closeBtn;
            pum.speedInfoText = c1.statText;
            pum.speedUpgradeButton = c1.button;
            pum.speedCostText = c1.btnLabel;
            pum.capacityInfoText = c2.statText;
            pum.capacityUpgradeButton = c2.button;
            pum.capacityCostText = c2.btnLabel;
            EditorUtility.SetDirty(pum);
        }

        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 04: STAFF HR OFFICE POPUP
    // =========================================================================
    private static void BuildScreen04_StaffHR(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic)
    {
        var popup = CreateModalPopup("04_Staff_HR", parent, sp, "HR OFFICE", 920, 960, false);

        GameObject list = CreateCardListContainer(popup.body.transform, 130, 44);

        var c1 = CreateFeatureCard(list.transform, sp, ic["Icon_Employ"], "HIRE STAFF", "Recruit a new helper bot", "2 / 4 Staff", "$250", sp["Btn_Green"]);
        var c2 = CreateFeatureCard(list.transform, sp, ic["Icon_MoveSpeed"], "STAFF SPEED", "Increase staff movement speed", "4.5 -> 5.5 m/s", "$400", sp["Btn_Orange"]);
        var c3 = CreateFeatureCard(list.transform, sp, ic["Icon_Capacity"], "STAFF CAPACITY", "Increase trays carried by staff", "3 -> 4 items", "$500", sp["Btn_Blue"]);

        // Wire HRManager
        HRManager hr = Object.FindFirstObjectByType<HRManager>();
        if (hr != null)
        {
            hr.hrPanel = popup.overlay;
            hr.closeButton = popup.closeBtn;
            hr.hireInfoText = c1.statText;
            hr.hireButton = c1.button;
            hr.hireCostText = c1.btnLabel;
            hr.speedInfoText = c2.statText;
            hr.speedUpgradeButton = c2.button;
            hr.speedCostText = c2.btnLabel;
            hr.capacityInfoText = c3.statText;
            hr.capacityUpgradeButton = c3.button;
            hr.capacityCostText = c3.btnLabel;
            EditorUtility.SetDirty(hr);
        }

        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 05: SETTINGS & PAUSE POPUP
    // =========================================================================
    private static void BuildScreen05_Settings(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("05_Settings_Pause", parent, sp, "SETTINGS", 900, 860, false);
        ctrl.settingsCloseButton = popup.closeBtn;

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 48);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 24;
        vlg.childForceExpandHeight = false;

        Slider sfxSlider = CreateAudioSliderRow(content.transform, sp, ic["Icon_Sound"], "SOUND FX");
        Slider bgmSlider = CreateAudioSliderRow(content.transform, sp, ic["Icon_Music"], "MUSIC");

        // System UI: Save / Load Row
        GameObject saveRow = new GameObject("SaveLoadRow", typeof(RectTransform));
        saveRow.transform.SetParent(content.transform, false);
        HorizontalLayoutGroup shlg = saveRow.AddComponent<HorizontalLayoutGroup>();
        shlg.spacing = 28;
        shlg.childControlWidth = true;
        shlg.childControlHeight = true;
        shlg.childForceExpandWidth = true;
        shlg.childForceExpandHeight = false;
        LayoutElement saveRowLe = saveRow.AddComponent<LayoutElement>();
        saveRowLe.preferredHeight = 90;
        saveRowLe.flexibleHeight = 0;

        ctrl.settingsSaveButton = CreateTactileButton("Btn_SAVE_GAME", saveRow.transform, sp["Btn_Blue"], "SAVE GAME", 32, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 90));
        ctrl.settingsSaveButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 90;
        ctrl.settingsLoadButton = CreateTactileButton("Btn_LOAD_GAME", saveRow.transform, sp["Btn_Orange"], "LOAD SAVE", 32, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 90));
        ctrl.settingsLoadButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 90;

        TextMeshProUGUI saveStatus = CreateTMP("SaveStatusText", content.transform, "Auto-Save Active (JSON)", 22, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(760, 32), false);
        saveStatus.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;
        ctrl.settingsSaveStatusText = saveStatus;

        // Primary Green RESUME button
        Button resumeBtn = CreateTactileButton("Btn_RESUME", content.transform, sp["Btn_Green"], "RESUME", 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 100));
        LayoutElement resLe = resumeBtn.gameObject.AddComponent<LayoutElement>();
        resLe.preferredHeight = 100;
        resLe.flexibleHeight = 0;

        // Bottom 2-button row (QUIT / RESET SAVE)
        GameObject row = new GameObject("BottomBtnRow", typeof(RectTransform));
        row.transform.SetParent(content.transform, false);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 28;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;
        LayoutElement rowLe = row.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 92;
        rowLe.flexibleHeight = 0;

        Button quitBtn = CreateTactileButton("Btn_QUIT", row.transform, sp["Btn_Purple"], "QUIT", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 92));
        quitBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 92;
        Button resetBtn = CreateTactileButton("Btn_RESET_SAVE", row.transform, sp["Btn_Red"], "RESET SAVE", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 92));
        resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 92;

        // Wire SettingsManager
        SettingsManager sm = Object.FindFirstObjectByType<SettingsManager>();
        if (sm != null)
        {
            sm.settingsPanel = popup.overlay;
            sm.sfxSlider = sfxSlider;
            sm.bgmSlider = bgmSlider;
            sm.resumeButton = resumeBtn;
            sm.resetSaveButton = resetBtn;
            sm.quitButton = quitBtn;
            EditorUtility.SetDirty(sm);
        }

        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 06: SHOP POPUP (WITH 10-STRIPE SCALLOPED AWNING)
    // =========================================================================
    private static void BuildScreen06_Shop(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        GameObject overlay = CreateFullStretch("06_Shop", parent);
        Image ovImg = overlay.AddComponent<Image>();
        ovImg.color = ColOverlay;

        GameObject panel = CreateRect("ShopPanel", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 1180));
        Image pImg = panel.AddComponent<Image>();
        pImg.sprite = sp["Panel_CreamBlue"];
        pImg.type = Image.Type.Sliced;

        // 10-stripe full-width blue/white scalloped awning
        GameObject awning = CreateRect("ShopAwning", panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 14), new Vector2(0, 108));
        HorizontalLayoutGroup ahlg = awning.AddComponent<HorizontalLayoutGroup>();
        ahlg.spacing = 0;
        ahlg.childControlWidth = true;
        ahlg.childControlHeight = true;
        ahlg.childForceExpandWidth = true;
        ahlg.childForceExpandHeight = true;
        for (int i = 0; i < 10; i++)
        {
            GameObject stripe = new GameObject("Stripe_" + i, typeof(RectTransform));
            stripe.transform.SetParent(awning.transform, false);
            Image sImg = stripe.AddComponent<Image>();
            sImg.sprite = (i % 2 == 0) ? sp["Awning_Blue"] : sp["Awning_White"];
            sImg.type = Image.Type.Sliced;
        }

        // Centered blue SHOP badge below awning (zero overlap!)
        GameObject badge = CreateRect("ShopTitleBadge", panel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(340, 76));
        Image bImg = badge.AddComponent<Image>();
        bImg.sprite = sp["Header_Blue"];
        bImg.type = Image.Type.Sliced;
        CreateTMP("ShopTitle", badge.transform, "SHOP", 40, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        // Close (X) button anchored top-right
        ctrl.shopCloseButton = CreateCloseButton(panel.transform, sp["Btn_CloseRed"], new Vector2(-12, 12));

        // Body list
        GameObject body = CreateCardListContainer(panel.transform, 178, 36);
        VerticalLayoutGroup vlg = body.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 28;

        // Featured Starter Pack card
        var starter = CreateFeatureCard(body.transform, sp, ic["Icon_CleanBot"], "STARTER PACK", "No Ads + Auto CleanBot + $5,000", "BEST VALUE!", "$4.99", sp["Btn_Orange"]);
        ctrl.shopStarterPackButton = starter.button;

        // Row 1: $5,000 Cash + 250 Gems
        GameObject row1 = CreateShopGridRow(body.transform);
        ctrl.shopCashPackButton = CreateShopGridCard(row1.transform, sp, ic["Icon_Cash"], "$5,000 CASH", "$1.99", sp["Btn_Green"]);
        ctrl.shopGemsPackButton = CreateShopGridCard(row1.transform, sp, ic["Icon_Gem"], "250 GEMS", "$2.99", sp["Btn_Orange"]);

        // Row 2: Remove Ads (Blue button!) + Chef Hat Pack
        GameObject row2 = CreateShopGridRow(body.transform);
        ctrl.shopRemoveAdsButton = CreateShopGridCard(row2.transform, sp, ic["Icon_BurgerCoin"], "REMOVE ADS", "$2.99", sp["Btn_Blue"]);
        ctrl.shopChefHatButton = CreateShopGridCard(row2.transform, sp, ic["Icon_Skin"], "CHEF HAT PACK", "100 GEMS", sp["Btn_Green"]);

        ctrl.shopPanel = overlay;
        overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 07: OFFLINE REWARD POPUP
    // =========================================================================
    private static void BuildScreen07_OfflineReward(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("07_Offline_Reward", parent, sp, "WELCOME BACK!", 900, 820, false);

        GameObject subObj = CreateRect("Subtitle", popup.body.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -155), new Vector2(780, 48));
        CreateTMP("SubTxt", subObj.transform, "Your staff earned cash while you were away!", 28, ColSubText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        // White reward card
        GameObject card = CreateRect("RewardCard", popup.body.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 15), new Vector2(680, 270));
        Image cImg = card.AddComponent<Image>();
        cImg.sprite = sp["Card_White"];
        cImg.type = Image.Type.Sliced;

        GameObject cashIcon = CreateRect("CashIcon", card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(128, 128));
        Image ci = cashIcon.AddComponent<Image>();
        ci.sprite = ic["Icon_Cash"];
        ci.preserveAspect = true;

        GameObject amtObj = CreateRect("AmountObj", card.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(560, 72));
        ctrl.offlineAmountText = CreateTMP("AmountText", amtObj.transform, "+$ 2,480", 54, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        // Bottom buttons: CLAIM (Green) + CLAIM X2 (Orange + red x2 badge)
        ctrl.offlineClaimButton = CreateTactileButton("Btn_CLAIM", popup.body.transform, sp["Btn_Green"], "CLAIM", 38, new Vector2(0.5f, 0), new Vector2(-196, 130), new Vector2(360, 114));
        ctrl.offlineClaimX2Button = CreateTactileButton("Btn_CLAIM_X2", popup.body.transform, sp["Btn_Orange"], "CLAIM X2", 38, new Vector2(0.5f, 0), new Vector2(196, 130), new Vector2(360, 114));

        // Red x2 badge on CLAIM X2 button
        GameObject x2Badge = CreateRect("Badge_X2", ctrl.offlineClaimX2Button.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, 10), new Vector2(96, 52));
        Image x2Img = x2Badge.AddComponent<Image>();
        x2Img.sprite = sp["Badge_Red"];
        x2Img.type = Image.Type.Sliced;
        CreateTMP("X2Text", x2Badge.transform, "x2", 28, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        ctrl.offlineRewardPanel = popup.overlay;
        ctrl.offlineCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 08: LEVEL UP / BRANCH MAP POPUP
    // =========================================================================
    private static void BuildScreen08_BranchMap(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("08_LevelUp_BranchMap", parent, sp, "BRANCH MAP", 920, 1040, false);

        GameObject statusObj = CreateRect("BranchStatus", popup.body.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(820, 44));
        ctrl.branchStatusText = CreateTMP("BranchStatusText", statusObj.transform, "SELECT YOUR RESTAURANT BRANCH", 24, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        GameObject list = CreateCardListContainer(popup.body.transform, 178, 44);

        Sprite b1Icon = ic.ContainsKey("Food_Burger") ? ic["Food_Burger"] : ic["Icon_Burger"];
        Sprite b2Icon = ic.ContainsKey("Food_Mocktail") ? ic["Food_Mocktail"] : ic["Icon_Gift"];
        Sprite b3Icon = ic.ContainsKey("Food_Popcorn") ? ic["Food_Popcorn"] : ic["Icon_Star"];

        var b1 = CreateFeatureCard(list.transform, sp, b1Icon, "1. CLASSIC DINER", "Burger, Coffee & Drive-Thru", "Current Branch", "ACTIVE", sp["Btn_Green"]);
        var b2 = CreateFeatureCard(list.transform, sp, b2Icon, "2. TROPICAL BEACH", "BBQ, Ice Cream & Mocktail", "Unlocked!", "TRAVEL", sp["Btn_Orange"]);
        var b3 = CreateFeatureCard(list.transform, sp, b3Icon, "3. CINEMA LOUNGE", "Popcorn, Hotdog & Cola", "Complete Theme 2 Lv.10", "LOCKED", sp["Btn_Gray"]);

        ctrl.branchMapPanel = popup.overlay;
        ctrl.branchCloseButton = popup.closeBtn;
        ctrl.branchActionButtons = new[] { b1.button, b2.button, b3.button };
        ctrl.branchActionLabels = new[] { b1.btnLabel, b2.btnLabel, b3.btnLabel };
        ctrl.branchCardStatusTexts = new[] { b1.statText, b2.statText, b3.statText };

        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 09: LEVEL WIN / BRANCH COMPLETE
    // =========================================================================
    private static void BuildScreen09_Win(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("09_Win_BranchComplete", parent, sp, "BRANCH COMPLETE!", 920, 880, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 48);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 26;

        // 3 Stars Row
        GameObject starsRow = new GameObject("StarsRow", typeof(RectTransform));
        starsRow.transform.SetParent(content.transform, false);
        starsRow.AddComponent<LayoutElement>().preferredHeight = 136;
        HorizontalLayoutGroup shlg = starsRow.AddComponent<HorizontalLayoutGroup>();
        shlg.spacing = 24;
        shlg.childAlignment = TextAnchor.MiddleCenter;
        shlg.childControlWidth = false;
        shlg.childControlHeight = false;
        CreateIconOnly("StarL", starsRow.transform, ic["Icon_Star"], 104);
        CreateIconOnly("StarC", starsRow.transform, ic["Icon_Star"], 136);
        CreateIconOnly("StarR", starsRow.transform, ic["Icon_Star"], 104);

        TextMeshProUGUI badge = CreateTMP("WinBadge", content.transform, "LEVEL 10 CLEARED — NEW BRANCH UNLOCKED!", 26, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(800, 40), false);
        badge.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

        // Summary white card
        GameObject card = new GameObject("WinSummaryCard", typeof(RectTransform));
        card.transform.SetParent(content.transform, false);
        card.AddComponent<Image>().sprite = sp["Card_White"];
        card.GetComponent<Image>().type = Image.Type.Sliced;
        card.AddComponent<LayoutElement>().preferredHeight = 220;
        VerticalLayoutGroup cvlg = card.AddComponent<VerticalLayoutGroup>();
        cvlg.padding = new RectOffset(28, 28, 24, 24);
        cvlg.spacing = 12;
        cvlg.childAlignment = TextAnchor.MiddleCenter;
        CreateTMP("StarsStat", card.transform, "TOTAL STARS EARNED: 210 / 210", 28, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 40), false);
        ctrl.winSummaryText = CreateTMP("CashStat", card.transform, "TOTAL CASH EARNED: $ 12,450", 34, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 48), false);
        CreateTMP("NextHint", card.transform, "NEXT: TROPICAL BEACH / CINEMA LOUNGE", 22, ColSubText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 34), false);

        // Action buttons
        GameObject btnRow = CreateHorizontalButtonRow(content.transform, 104);
        ctrl.winReplayButton = CreateTactileButton("Btn_REPLAY", btnRow.transform, sp["Btn_Orange"], "REPLAY", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 104));
        ctrl.winReplayButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;
        ctrl.winNextBranchButton = CreateTactileButton("Btn_NEXT_BRANCH", btnRow.transform, sp["Btn_Green"], "NEXT BRANCH", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 104));
        ctrl.winNextBranchButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;

        ctrl.winPanel = popup.overlay;
        ctrl.winCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 10: UNLOCK MAIN MACHINE (Burger / BBQ / Popcorn per Theme)
    // =========================================================================
    private static void BuildScreen10_UnlockBurgerMachine(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("10_Unlock_BurgerMachine", parent, sp, "MACHINE UNLOCKED!", 900, 820, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 48);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 26;

        GameObject emb = new GameObject("BurgerEmblem", typeof(RectTransform));
        emb.transform.SetParent(content.transform, false);
        emb.AddComponent<LayoutElement>().preferredHeight = 200;
        GameObject circle = CreateRect("Circle", emb.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200));
        circle.AddComponent<Image>().sprite = sp.ContainsKey("Circle_BeachEmblem") && activeThemeIndex == 2 ? sp["Circle_BeachEmblem"] : sp["Circle_Emblem"];
        CreateIconOnly("Burger", circle.transform, GetThemeMainFoodSprite(ic), 144);

        string title = activeThemeIndex == 2 ? "BBQ GRILL #1" : (activeThemeIndex == 3 ? "POPCORN MACHINE #1" : "BURGER MACHINE #1");
        string desc = activeThemeIndex == 2 ? "Grill smoky skewers automatically & serve beach guests!" : (activeThemeIndex == 3 ? "Pop fresh buttery popcorn automatically!" : "Grill juicy burgers automatically & serve customers!");
        string stat = activeThemeIndex == 2 ? "EARNINGS: +$25 PER BBQ  |  +3 STARS" : (activeThemeIndex == 3 ? "EARNINGS: +$25 PER POPCORN  |  +3 STARS" : "EARNINGS: +$20 PER BURGER  |  +3 STARS");

        GameObject card = new GameObject("BurgerUnlockCard", typeof(RectTransform));
        card.transform.SetParent(content.transform, false);
        card.AddComponent<Image>().sprite = sp["Card_White"];
        card.GetComponent<Image>().type = Image.Type.Sliced;
        card.AddComponent<LayoutElement>().preferredHeight = 200;
        VerticalLayoutGroup cvlg = card.AddComponent<VerticalLayoutGroup>();
        cvlg.padding = new RectOffset(28, 28, 22, 22);
        cvlg.spacing = 10;
        cvlg.childAlignment = TextAnchor.MiddleCenter;
        CreateTMP("UnlockBurgerTitle", card.transform, title, 34, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(740, 44), false);
        CreateTMP("UnlockBurgerDesc", card.transform, desc, 23, ColSubText, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, new Vector2(740, 36), false);
        CreateTMP("UnlockBurgerStat", card.transform, stat, 24, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(740, 38), false);

        ctrl.unlockBurgerStartButton = CreateTactileButton("Btn_START_COOKING", content.transform, sp["Btn_Green"], "START COOKING!", 36, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 106));
        ctrl.unlockBurgerStartButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 106;

        ctrl.unlockBurgerPanel = popup.overlay;
        ctrl.unlockBurgerCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 15: AUTOMATIC LEVEL UP POP-UP
    // =========================================================================
    private static void BuildScreen15_LevelUpPopup(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("15_Popup_LevelUp", parent, sp, "LEVEL UP!", 880, 820, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 48);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 24;

        GameObject starsRow = new GameObject("LevelUpStars", typeof(RectTransform));
        starsRow.transform.SetParent(content.transform, false);
        starsRow.AddComponent<LayoutElement>().preferredHeight = 136;
        HorizontalLayoutGroup shlg = starsRow.AddComponent<HorizontalLayoutGroup>();
        shlg.spacing = 18;
        shlg.childAlignment = TextAnchor.MiddleCenter;
        shlg.childControlWidth = false;
        shlg.childControlHeight = false;
        CreateIconOnly("StarL", starsRow.transform, ic["Icon_Star"], 92);
        CreateIconOnly("StarC", starsRow.transform, ic["Icon_Star"], 136);
        CreateIconOnly("StarR", starsRow.transform, ic["Icon_Star"], 92);

        GameObject card = new GameObject("LevelUpCard", typeof(RectTransform));
        card.transform.SetParent(content.transform, false);
        card.AddComponent<Image>().sprite = sp["Card_White"];
        card.GetComponent<Image>().type = Image.Type.Sliced;
        card.AddComponent<LayoutElement>().preferredHeight = 220;
        VerticalLayoutGroup cvlg = card.AddComponent<VerticalLayoutGroup>();
        cvlg.padding = new RectOffset(28, 28, 22, 22);
        cvlg.spacing = 12;
        cvlg.childAlignment = TextAnchor.MiddleCenter;
        ctrl.levelUpTitleText = CreateTMP("LevelUpTitle", card.transform, "LEVEL 2 REACHED!", 38, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 48), false);
        CreateTMP("LevelUpSub", card.transform, "New upgrades & stations are now available!", 23, ColSubText, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 36), false);
        ctrl.levelUpBonusText = CreateTMP("LevelUpBonus", card.transform, "LEVEL BONUS: +$ 200", 32, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 44), false);

        ctrl.levelUpClaimButton = CreateTactileButton("Btn_CLAIM_LEVELUP", content.transform, sp["Btn_Green"], "CLAIM & CONTINUE", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 108));
        ctrl.levelUpClaimButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 108;

        ctrl.levelUpPanel = popup.overlay;
        ctrl.levelUpCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 16: DAILY MISSIONS POP-UP
    // =========================================================================
    private static void BuildScreen16_DailyMission(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("16_DailyMission_Popup", parent, sp, "DAILY MISSIONS", 920, 960, false);

        GameObject list = CreateCardListContainer(popup.body.transform, 132, 44);
        VerticalLayoutGroup vlg = list.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 26;

        var missions = DailyMissionManager.GetMissionsForTheme(activeThemeIndex);
        Sprite[] mIcons = new[]
        {
            GetThemeMainFoodSprite(ic),
            GetThemeDrinkSprite(ic),
            ic["Icon_Cash"]
        };

        int count = missions.Length;
        ctrl.missionProgressTexts = new TextMeshProUGUI[count];
        ctrl.missionProgressFills = new Image[count];
        ctrl.missionClaimButtons = new Button[count];
        ctrl.missionClaimLabels = new TextMeshProUGUI[count];

        for (int i = 0; i < count; i++)
        {
            var m = missions[i];

            GameObject card = new GameObject("MissionCard_" + i, typeof(RectTransform));
            card.transform.SetParent(list.transform, false);
            Image cImg = card.AddComponent<Image>();
            cImg.sprite = sp["Card_White"];
            cImg.type = Image.Type.Sliced;
            card.AddComponent<LayoutElement>().preferredHeight = 230;

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(26, 26, 24, 24);
            hlg.spacing = 22;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // Icon box
            GameObject iconBox = new GameObject("IconBox", typeof(RectTransform));
            iconBox.transform.SetParent(card.transform, false);
            iconBox.GetComponent<RectTransform>().sizeDelta = new Vector2(132, 132);
            Image ibImg = iconBox.AddComponent<Image>();
            ibImg.sprite = sp["IconBox_Cream"];
            ibImg.type = Image.Type.Sliced;
            CreateIconOnly("Icon", iconBox.transform, mIcons[i % mIcons.Length], 90);

            // Middle column: title + mini progress bar + progress text
            GameObject col = new GameObject("TextColumn", typeof(RectTransform));
            col.transform.SetParent(card.transform, false);
            col.GetComponent<RectTransform>().sizeDelta = new Vector2(390, 150);
            VerticalLayoutGroup cvlg = col.AddComponent<VerticalLayoutGroup>();
            cvlg.spacing = 10;
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = false;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            CreateTMP("Title", col.transform, m.title, 26, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(390, 34), false);

            // Mini progress bar (uses dedicated 28px-matched 9-slice sprites so corners never distort)
            GameObject bar = new GameObject("ProgressBar", typeof(RectTransform));
            bar.transform.SetParent(col.transform, false);
            bar.GetComponent<RectTransform>().sizeDelta = new Vector2(370, 28);
            Image barBg = bar.AddComponent<Image>();
            barBg.sprite = sp.ContainsKey("Progress_MiniTrack") ? sp["Progress_MiniTrack"] : sp["Progress_Track"];
            barBg.type = Image.Type.Sliced;

            GameObject fillMask = CreateFullStretch("FillMask", bar.transform);
            RectTransform mRt = fillMask.GetComponent<RectTransform>();
            mRt.offsetMin = new Vector2(3, 3);
            mRt.offsetMax = new Vector2(-3, -3);
            Image fmImg = fillMask.AddComponent<Image>();
            fmImg.sprite = sp.ContainsKey("Progress_MiniMask") ? sp["Progress_MiniMask"] : sp["Pill_White"];
            fmImg.type = Image.Type.Sliced;
            Mask fm = fillMask.AddComponent<Mask>();
            fm.showMaskGraphic = false;

            GameObject fillObj = CreateFullStretch("Fill", fillMask.transform);
            Image fImg = fillObj.AddComponent<Image>();
            fImg.sprite = sp["Progress_FillGreen"];
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fImg.fillAmount = 0f;
            ctrl.missionProgressFills[i] = fImg;

            ctrl.missionProgressTexts[i] = CreateTMP("ProgressText", col.transform, $"0 / {m.target}  (Reward: +${m.rewardCash})", 21, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(390, 30), false);

            // Right button
            Button btn = CreateTactileButton("ClaimBtn", card.transform, sp["Btn_Orange"], $"+${m.rewardCash}", 28, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 96));
            ctrl.missionClaimButtons[i] = btn;
            ctrl.missionClaimLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
        }

        ctrl.dailyMissionPanel = popup.overlay;
        ctrl.dailyMissionCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 17: 10-LEVEL REWARDS POP-UP (CLICKABLE FROM PROGRESSION BAR)
    // =========================================================================
    private static void BuildScreen17_LevelRewards(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("17_LevelRewards_Popup", parent, sp, "LEVEL REWARDS", 920, 1140, false);

        // Scrollable Viewport
        GameObject scrollObj = CreateFullStretch("LevelsScroll", popup.body.transform);
        RectTransform sRt = scrollObj.GetComponent<RectTransform>();
        sRt.offsetMin = new Vector2(38, 44);
        sRt.offsetMax = new Vector2(-38, -128);

        ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 35f;

        GameObject viewport = CreateFullStretch("Viewport", scrollObj.transform);
        viewport.AddComponent<RectMask2D>();
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateRect("Content", viewport.transform, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 1600));
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.pivot = new Vector2(0.5f, 1f);
        sr.content = cRt;

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20;
        vlg.padding = new RectOffset(6, 6, 8, 16);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        const int totalLevels = 10;
        ctrl.levelRewardButtons = new Button[totalLevels];
        ctrl.levelRewardLabels = new TextMeshProUGUI[totalLevels];
        ctrl.levelRewardStatusTexts = new TextMeshProUGUI[totalLevels];

        for (int i = 0; i < totalLevels; i++)
        {
            int lv = i + 1;
            int rewardGems = lv * 10;

            GameObject row = new GameObject("LevelRow_" + lv, typeof(RectTransform));
            row.transform.SetParent(content.transform, false);
            Image rImg = row.AddComponent<Image>();
            rImg.sprite = sp["Card_White"];
            rImg.type = Image.Type.Sliced;
            row.AddComponent<LayoutElement>().preferredHeight = 148;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 16, 16);
            hlg.spacing = 20;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // Star with level number
            GameObject starBox = new GameObject("StarBadge", typeof(RectTransform));
            starBox.transform.SetParent(row.transform, false);
            starBox.GetComponent<RectTransform>().sizeDelta = new Vector2(104, 104);
            Image stImg = starBox.AddComponent<Image>();
            stImg.sprite = ic["Icon_Star"];
            stImg.preserveAspect = true;
            CreateTMP("LvNum", starBox.transform, lv.ToString(), 34, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0, -2), Vector2.zero, true);

            // Middle info column
            GameObject col = new GameObject("InfoCol", typeof(RectTransform));
            col.transform.SetParent(row.transform, false);
            col.GetComponent<RectTransform>().sizeDelta = new Vector2(430, 100);
            VerticalLayoutGroup cvlg = col.AddComponent<VerticalLayoutGroup>();
            cvlg.spacing = 6;
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            CreateTMP("LvTitle", col.transform, $"LEVEL {lv}", 30, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(430, 38), false);
            string rewardLabel = lv == 10 ? $"Reward: +{rewardGems} Gems + Unlock Branch" : $"Reward: +{rewardGems} Gems";
            ctrl.levelRewardStatusTexts[i] = CreateTMP("LvReward", col.transform, rewardLabel, 22, Hex("#7B2CBF"), FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(430, 34), false);

            // Claim/Locked button
            Button btn = CreateTactileButton("Btn_LvClaim_" + lv, row.transform, sp["Btn_Gray"], "LOCKED", 28, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 88));
            ctrl.levelRewardButtons[i] = btn;
            ctrl.levelRewardLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
        }

        ctrl.levelRewardsPanel = popup.overlay;
        ctrl.levelRewardsCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 11: POP-UP #2 — NEW UNLOCK
    // =========================================================================
    private static void BuildScreen11_Unlock(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("11_Popup_Unlock", parent, sp, "NEW UNLOCK!", 880, 820, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 48);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 26;

        GameObject emb = new GameObject("UnlockEmblem", typeof(RectTransform));
        emb.transform.SetParent(content.transform, false);
        emb.AddComponent<LayoutElement>().preferredHeight = 200;
        GameObject circle = CreateRect("Circle", emb.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200));
        circle.AddComponent<Image>().sprite = sp.ContainsKey("Circle_BeachEmblem") && activeThemeIndex == 2 ? sp["Circle_BeachEmblem"] : sp["Circle_Emblem"];
        ctrl.unlockIconImage = CreateIconOnly("UnlockIcon", circle.transform, GetThemeDrinkSprite(ic), 136);
        ctrl.unlockFoodSprites = new Sprite[]
        {
            ic.ContainsKey("Food_Burger") ? ic["Food_Burger"] : ic["Icon_Burger"],
            ic.ContainsKey("Food_Coffee") ? ic["Food_Coffee"] : ic["Icon_Coffee"],
            ic.ContainsKey("Food_BBQ") ? ic["Food_BBQ"] : ic["Icon_Burger"],
            ic.ContainsKey("Food_IceCream") ? ic["Food_IceCream"] : ic["Icon_Coffee"],
            ic.ContainsKey("Food_Mocktail") ? ic["Food_Mocktail"] : ic["Icon_Coffee"],
            ic.ContainsKey("Food_Popcorn") ? ic["Food_Popcorn"] : ic["Icon_Burger"],
            ic.ContainsKey("Food_Hotdog") ? ic["Food_Hotdog"] : ic["Icon_Burger"],
            ic.ContainsKey("Food_Cola") ? ic["Food_Cola"] : ic["Icon_Coffee"]
        };

        string defTitle = activeThemeIndex == 2 ? "ICE CREAM MACHINE!" : (activeThemeIndex == 3 ? "COLA FOUNTAIN!" : "COFFEE MACHINE #1");
        string defDesc = activeThemeIndex == 2 ? "Scoop sweet tropical ice cream for beach guests!" : (activeThemeIndex == 3 ? "Pour ice-cold cola for moviegoers!" : "Serve fresh coffee to earn +$15 per cup!");

        GameObject card = new GameObject("UnlockCard", typeof(RectTransform));
        card.transform.SetParent(content.transform, false);
        card.AddComponent<Image>().sprite = sp["Card_White"];
        card.GetComponent<Image>().type = Image.Type.Sliced;
        card.AddComponent<LayoutElement>().preferredHeight = 200;
        VerticalLayoutGroup cvlg = card.AddComponent<VerticalLayoutGroup>();
        cvlg.padding = new RectOffset(28, 28, 22, 22);
        cvlg.spacing = 10;
        cvlg.childAlignment = TextAnchor.MiddleCenter;
        ctrl.unlockTitleText = CreateTMP("UnlockTitle", card.transform, defTitle, 34, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 44), false);
        ctrl.unlockDescText = CreateTMP("UnlockDesc", card.transform, defDesc, 24, ColSubText, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 36), false);
        CreateTMP("UnlockReward", card.transform, "REWARD: +3 STARS", 26, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(720, 38), false);

        ctrl.unlockAwesomeButton = CreateTactileButton("Btn_AWESOME", content.transform, sp["Btn_Green"], "AWESOME!", 38, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 106));
        ctrl.unlockAwesomeButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 106;

        ctrl.unlockPanel = popup.overlay;
        ctrl.unlockCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 12: POP-UP #3 — INTRODUCTION / TUTORIAL
    // =========================================================================
    private static void BuildScreen12_Introduction(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("12_Popup_Introduction", parent, sp, "WELCOME CHEF!", 920, 960, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 44);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 22;

        string introDesc = activeThemeIndex == 2
            ? "Build your tropical beach resort in 3 easy steps:"
            : (activeThemeIndex == 3 ? "Build your cinema lounge empire in 3 easy steps:" : "Build your dream burger empire in 3 easy steps:");
        TextMeshProUGUI sub = CreateTMP("IntroSub", content.transform, introDesc, 25, ColSubText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(800, 38), false);
        sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;

        CreateGuideRowCard(content.transform, sp, ic["Icon_MoveSpeed"], "1. MOVE AROUND", "Use WASD or Joystick to walk around the restaurant", 162);
        CreateGuideRowCard(content.transform, sp, GetThemeMainFoodSprite(ic), "2. SERVE CUSTOMERS", "Pick up food from machines & bring to counters", 162);
        CreateGuideRowCard(content.transform, sp, ic["Icon_Cash"], "3. EXPAND & UPGRADE", "Collect cash to unlock tables, staff & new branches", 162);

        ctrl.introStartButton = CreateTactileButton("Btn_LETS_COOK", content.transform, sp["Btn_Green"], "NEXT: MECHANICS", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 102));
        ctrl.introStartButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 102;

        ctrl.introPanel = popup.overlay;
        ctrl.introCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 13: POP-UP #4 — MECHANIC GUIDE
    // =========================================================================
    private static void BuildScreen13_Mechanic(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("13_Popup_Mechanic", parent, sp, "GAME MECHANICS", 920, 960, true);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 44);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 24;

        CreateGuideRowCard(content.transform, sp, ic["Icon_Employ"], "HR OFFICE & STAFF", "Hire helper bots to cook, serve & clean automatically", 180);
        CreateGuideRowCard(content.transform, sp, ic["Icon_ArrowUp"], "FLOOR UPGRADE PADS", "Stand on glowing green pads to build new stations", 180);
        CreateGuideRowCard(content.transform, sp, ic["Icon_Map"], "3 UNIQUE BRANCHES", "Finish Level 10 to unlock Beach & Cinema Lounge!", 180);

        ctrl.mechanicGotItButton = CreateTactileButton("Btn_GOT_IT", content.transform, sp["Btn_Blue"], "GOT IT!", 36, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 102));
        ctrl.mechanicGotItButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 102;

        ctrl.mechanicPanel = popup.overlay;
        ctrl.mechanicCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    // =========================================================================
    // SCREEN 14: POP-UP #5 — SUPER BOOSTER
    // =========================================================================
    private static void BuildScreen14_Booster(Transform parent, Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, HappyBurgerUIController ctrl)
    {
        var popup = CreateModalPopup("14_Popup_Booster", parent, sp, "SUPER BOOSTER!", 920, 820, false);

        GameObject content = CreateCardListContainer(popup.body.transform, 132, 44);
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 26;

        ctrl.boosterStatusText = CreateTMP("BoosterSub", content.transform, "Activate temporary power-ups to grow faster!", 25, ColSubText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(800, 38), false);
        ctrl.boosterStatusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;

        var b1 = CreateFeatureCard(content.transform, sp, ic["Icon_MoveSpeed"], "2X MOVE SPEED", "Run faster across the restaurant", "Duration: 30s", "ACTIVATE", sp["Btn_Orange"]);
        var b2 = CreateFeatureCard(content.transform, sp, ic["Icon_ProfitsUp"], "INSTANT CASH BOOST", "Instant bonus cash for upgrades", "Bonus: +$500", "FREE BOOST", sp["Btn_Green"]);

        ctrl.boosterSpeedButton = b1.button;
        ctrl.boosterCashButton = b2.button;
        ctrl.boosterPanel = popup.overlay;
        ctrl.boosterCloseButton = popup.closeBtn;
        popup.overlay.SetActive(false);
    }

    private static Image CreateIconOnly(string name, Transform parent, Sprite sprite, float size)
    {
        GameObject obj = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        return img;
    }

    private static GameObject CreateHorizontalButtonRow(Transform parent, float height)
    {
        GameObject row = new GameObject("BtnRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 28;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleHeight = 0;
        return row;
    }

    private static void CreateGuideRowCard(Transform parent, Dictionary<string, Sprite> sp, Sprite iconSprite, string title, string desc, float height)
    {
        GameObject card = new GameObject("GuideCard_" + title, typeof(RectTransform));
        card.transform.SetParent(parent, false);
        Image cImg = card.AddComponent<Image>();
        cImg.sprite = sp["Card_White"];
        cImg.type = Image.Type.Sliced;
        card.AddComponent<LayoutElement>().preferredHeight = height;

        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(26, 26, 20, 20);
        hlg.spacing = 22;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        GameObject iconBox = new GameObject("IconBox", typeof(RectTransform));
        iconBox.transform.SetParent(card.transform, false);
        iconBox.GetComponent<RectTransform>().sizeDelta = new Vector2(110, 110);
        Image ibImg = iconBox.AddComponent<Image>();
        ibImg.sprite = sp["IconBox_Cream"];
        ibImg.type = Image.Type.Sliced;
        CreateIconOnly("Icon", iconBox.transform, iconSprite, 74);

        GameObject col = new GameObject("TextCol", typeof(RectTransform));
        col.transform.SetParent(card.transform, false);
        col.GetComponent<RectTransform>().sizeDelta = new Vector2(620, 110);
        VerticalLayoutGroup cvlg = col.AddComponent<VerticalLayoutGroup>();
        cvlg.spacing = 6;
        cvlg.childAlignment = TextAnchor.MiddleLeft;
        cvlg.childControlWidth = true;
        cvlg.childControlHeight = true;
        cvlg.childForceExpandWidth = true;
        cvlg.childForceExpandHeight = false;

        CreateTMP("Title", col.transform, title, 28, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(620, 38), false);
        CreateTMP("Desc", col.transform, desc, 22, ColSubText, FontStyles.Normal, TextAlignmentOptions.Left, Vector2.zero, new Vector2(620, 48), false);
    }

    private static void ApplyGameIconToPlayerSettings()
    {
        const string iconPath = "Assets/Art/UI/GameIcon.png";
        if (!File.Exists(iconPath)) return;

        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (iconTex != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
            Debug.Log("[HappyBurgerUIBuilder] Đã gắn GameIcon.png (1024x1024) làm Default App Icon trong Player Settings!");
        }
    }
    // =========================================================================
    private struct ModalRefs { public GameObject overlay; public GameObject body; public Button closeBtn; }
    private struct CardRefs { public Button button; public TextMeshProUGUI btnLabel; public TextMeshProUGUI statText; }

    private static ModalRefs CreateModalPopup(string name, Transform parent, Dictionary<string, Sprite> sp, string title, float w, float h, bool blueBorder)
    {
        GameObject overlay = CreateFullStretch(name, parent);
        Image ovImg = overlay.AddComponent<Image>();
        ovImg.color = ColOverlay;

        GameObject panel = CreateRect("PopupPanel", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        Image pImg = panel.AddComponent<Image>();
        pImg.sprite = sp[blueBorder ? "Panel_CreamBlue" : "Panel_Cream"];
        pImg.type = Image.Type.Sliced;

        // Centered Theme Header Bar
        GameObject header = CreateRect("HeaderBar", panel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(w - 64, 114));
        Image hImg = header.AddComponent<Image>();
        hImg.sprite = GetThemeHeaderSprite(sp);
        hImg.type = Image.Type.Sliced;
        CreateTMP("HeaderTitle", header.transform, title, 46, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);

        // Uniform Circular Red Close (X) Button top-right
        Button closeBtn = CreateCloseButton(panel.transform, sp["Btn_CloseRed"], new Vector2(-12, 12));

        return new ModalRefs { overlay = overlay, body = panel, closeBtn = closeBtn };
    }

    private static Button CreateCloseButton(Transform parent, Sprite closeSprite, Vector2 offset)
    {
        GameObject obj = CreateRect("Btn_CloseX", parent, new Vector2(1, 1), new Vector2(1, 1), offset, new Vector2(84, 84));
        Image img = obj.AddComponent<Image>();
        img.sprite = closeSprite;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        CreateTMP("XText", obj.transform, "X", 38, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
        return btn;
    }

    private static GameObject CreateCardListContainer(Transform parent, float topPad, float sidePad)
    {
        GameObject list = CreateFullStretch("CardList", parent);
        RectTransform rt = list.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(sidePad, 44);
        rt.offsetMax = new Vector2(-sidePad, -topPad);

        VerticalLayoutGroup vlg = list.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 28;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        return list;
    }

    private static CardRefs CreateFeatureCard(Transform parent, Dictionary<string, Sprite> sp, Sprite iconSprite, string title, string subtitle, string statText, string btnText, Sprite btnSprite)
    {
        GameObject card = new GameObject("Card_" + title, typeof(RectTransform));
        card.transform.SetParent(parent, false);
        Image cImg = card.AddComponent<Image>();
        cImg.sprite = sp["Card_White"];
        cImg.type = Image.Type.Sliced;

        LayoutElement le = card.AddComponent<LayoutElement>();
        le.preferredHeight = 224;

        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 26, 26);
        hlg.spacing = 24;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        // Icon box
        GameObject iconBox = new GameObject("IconBox", typeof(RectTransform));
        iconBox.transform.SetParent(card.transform, false);
        iconBox.GetComponent<RectTransform>().sizeDelta = new Vector2(142, 142);
        Image ibImg = iconBox.AddComponent<Image>();
        ibImg.sprite = sp["IconBox_Cream"];
        ibImg.type = Image.Type.Sliced;

        GameObject icObj = CreateRect("Icon", iconBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
        Image ii = icObj.AddComponent<Image>();
        ii.sprite = iconSprite;
        ii.preserveAspect = true;

        // Middle text column
        GameObject col = new GameObject("TextColumn", typeof(RectTransform));
        col.transform.SetParent(card.transform, false);
        col.GetComponent<RectTransform>().sizeDelta = new Vector2(360, 156);
        VerticalLayoutGroup cvlg = col.AddComponent<VerticalLayoutGroup>();
        cvlg.spacing = 8;
        cvlg.childAlignment = TextAnchor.MiddleLeft;
        cvlg.childControlWidth = true;
        cvlg.childControlHeight = true;
        cvlg.childForceExpandWidth = true;
        cvlg.childForceExpandHeight = false;

        CreateTMP("Title", col.transform, title, 30, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(360, 38), false);
        CreateTMP("Subtitle", col.transform, subtitle, 21, ColSubText, FontStyles.Normal, TextAlignmentOptions.Left, Vector2.zero, new Vector2(360, 30), false);
        TextMeshProUGUI statTmp = CreateTMP("StatText", col.transform, statText, 24, ColGreenStat, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(360, 34), false);

        // Action button
        Button btn = CreateTactileButton("ActionBtn", card.transform, btnSprite, btnText, 32, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(226, 102));
        TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>();

        return new CardRefs { button = btn, btnLabel = lbl, statText = statTmp };
    }

    private static GameObject CreateShopGridRow(Transform parent)
    {
        GameObject row = new GameObject("ShopRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 320;
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 28;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        return row;
    }

    private static Button CreateShopGridCard(Transform parent, Dictionary<string, Sprite> sp, Sprite iconSprite, string title, string priceText, Sprite btnSprite)
    {
        GameObject card = new GameObject("ShopCard_" + title, typeof(RectTransform));
        card.transform.SetParent(parent, false);
        Image cImg = card.AddComponent<Image>();
        cImg.sprite = sp["Card_White"];
        cImg.type = Image.Type.Sliced;

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(24, 24, 26, 26);
        vlg.spacing = 16;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        GameObject icObj = new GameObject("Icon", typeof(RectTransform));
        icObj.transform.SetParent(card.transform, false);
        icObj.GetComponent<RectTransform>().sizeDelta = new Vector2(104, 104);
        Image ii = icObj.AddComponent<Image>();
        ii.sprite = iconSprite;
        ii.preserveAspect = true;

        CreateTMP("Title", card.transform, title, 26, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(340, 38), false);

        return CreateTactileButton("BuyBtn", card.transform, btnSprite, priceText, 30, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 90));
    }

    private static Slider CreateAudioSliderRow(Transform parent, Dictionary<string, Sprite> sp, Sprite iconSprite, string label)
    {
        GameObject row = new GameObject("Row_" + label, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 88;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        GameObject icObj = new GameObject("Icon", typeof(RectTransform));
        icObj.transform.SetParent(row.transform, false);
        icObj.GetComponent<RectTransform>().sizeDelta = new Vector2(68, 68);
        Image ii = icObj.AddComponent<Image>();
        ii.sprite = iconSprite;
        ii.preserveAspect = true;

        CreateTMP("Label", row.transform, label, 30, ColBrownText, FontStyles.Bold, TextAlignmentOptions.Left, Vector2.zero, new Vector2(240, 54), false);

        // Slider
        GameObject sliderObj = new GameObject("Slider_" + label, typeof(RectTransform));
        sliderObj.transform.SetParent(row.transform, false);
        sliderObj.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 44);
        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        GameObject bg = CreateFullStretch("Background", sliderObj.transform);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.sprite = sp["Progress_Track"];
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Hex("#D6C3A5");

        GameObject fillArea = CreateFullStretch("Fill Area", sliderObj.transform);
        GameObject fill = CreateFullStretch("Fill", fillArea.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = sp["Pill_White"];
        fillImg.color = Hex("#22C55E");
        fillImg.type = Image.Type.Sliced;

        GameObject handleArea = CreateFullStretch("Handle Slide Area", sliderObj.transform);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.offsetMin = new Vector2(24, 0);
        haRt.offsetMax = new Vector2(-24, 0);

        GameObject handle = CreateRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
        Image hImg = handle.AddComponent<Image>();
        hImg.sprite = sp["Circle_Emblem"];
        hImg.preserveAspect = true;
        AspectRatioFitter arf = handle.AddComponent<AspectRatioFitter>();
        arf.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        arf.aspectRatio = 1f;

        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = hImg;
        return slider;
    }

    private static Button CreateTactileButton(string name, Transform parent, Sprite sprite, string text, float fontSize, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject obj = CreateRect(name, parent, anchor, anchor, pos, size);
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        CreateTMP("Label", obj.transform, text, fontSize, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0, 4), Vector2.zero, true);
        return btn;
    }

    private static Button CreateQuickSquareBtn(
        string name, Transform parent, Sprite boxSprite, Sprite iconSprite, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, float size,
        Color? iconTint = null, bool addNotificationBadge = false, Sprite badgeSprite = null)
    {
        GameObject obj = CreateRect(name, parent, anchorMin, anchorMax, pos, new Vector2(size, size));
        Image img = obj.AddComponent<Image>();
        img.sprite = boxSprite;
        img.type = Image.Type.Sliced;
        AddSoftDropShadow(obj);
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;

        bool hasLabel = !string.IsNullOrEmpty(label);
        float iconScale = hasLabel ? 0.62f : 0.70f;
        Vector2 iconOffset = hasLabel ? new Vector2(0f, 10f) : Vector2.zero;
        GameObject icObj = CreateRect("Icon", obj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), iconOffset, new Vector2(size * iconScale, size * iconScale));
        Image ii = icObj.AddComponent<Image>();
        ii.sprite = iconSprite;
        ii.preserveAspect = true;
        if (iconTint.HasValue) ii.color = iconTint.Value;

        if (hasLabel)
        {
            // Styled like Burger Please! (MAP / SKIN): uppercase dark green text with thick crisp white outline inside bottom of button
            GameObject lblObj = CreateRect("Label", obj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(size - 8f, 30f));
            TextMeshProUGUI lblTmp = lblObj.AddComponent<TextMeshProUGUI>();
            lblTmp.font = titleFontAsset != null ? titleFontAsset : bodyFontAsset;
            lblTmp.fontStyle = FontStyles.Normal;
            lblTmp.text = label.ToUpperInvariant();
            lblTmp.fontSize = 23;
            lblTmp.enableAutoSizing = true;
            lblTmp.fontSizeMin = 15;
            lblTmp.fontSizeMax = 23;
            lblTmp.color = Hex("#13523B");
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.raycastTarget = false;
            if (whiteOutlinedTitleMaterial != null)
                lblTmp.fontSharedMaterial = whiteOutlinedTitleMaterial;
        }

        if (addNotificationBadge && badgeSprite != null)
        {
            GameObject badge = CreateRect("NotificationBadge", obj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(30f, 30f));
            Image bImg = badge.AddComponent<Image>();
            bImg.sprite = badgeSprite;
            bImg.raycastTarget = false;
            CreateTMP("Exclamation", badge.transform, "!", 20, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, true);
            badge.SetActive(false); // Inactive by default; gameplay scripts can toggle active later
        }

        return btn;
    }

    private static void AddSoftDropShadow(GameObject obj)
    {
        Shadow sh = obj.AddComponent<Shadow>();
        sh.effectColor = new Color(0.16f, 0.11f, 0.08f, 0.25f);
        sh.effectDistance = new Vector2(0f, -4f);
    }

    private static void ApplyOutlinedTitleMaterial(TextMeshProUGUI tmp)
    {
        if (tmp == null || outlinedTitleMaterial == null) return;
        tmp.fontSharedMaterial = outlinedTitleMaterial;
    }

    private static Button CreateLabeledQuickBtn(string name, Transform parent, Sprite boxSprite, Sprite iconSprite, string label, float size)
    {
        GameObject wrap = new GameObject(name, typeof(RectTransform));
        wrap.transform.SetParent(parent, false);
        wrap.GetComponent<RectTransform>().sizeDelta = new Vector2(size + 24, size + 44);
        VerticalLayoutGroup vlg = wrap.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        Button btn = CreateQuickSquareBtn("Box", wrap.transform, boxSprite, iconSprite, "", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        CreateTMP("Text", wrap.transform, label, 22, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(size + 24, 30), false);
        return btn;
    }

    private static GameObject CreateFullStretch(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return obj;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return obj;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta, bool stretch)
    {
        GameObject obj = stretch ? CreateFullStretch(name, parent) : CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, sizeDelta);
        if (stretch && pos != Vector2.zero)
        {
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.offsetMin = new Vector2(Mathf.Max(0, pos.x), Mathf.Max(0, pos.y));
            rt.offsetMax = new Vector2(Mathf.Min(0, pos.x), Mathf.Min(0, pos.y));
        }
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        bool useTitleFont = (style == FontStyles.Bold && size >= 28f);
        if (useTitleFont && titleFontAsset != null)
        {
            tmp.font = titleFontAsset;
            tmp.fontStyle = FontStyles.Normal; // Baloo2-ExtraBold is already extra-bold
        }
        else if (bodyFontAsset != null)
        {
            tmp.font = bodyFontAsset;
            tmp.fontStyle = FontStyles.Normal; // Nunito-Bold is already bold
        }
        else
        {
            tmp.fontStyle = style;
        }
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void EnsureTMPFonts()
    {
        titleFontAsset = LoadOrCreateDynamicTMPFont(TITLE_TTF_PATH, TITLE_SDF_PATH);
        bodyFontAsset = LoadOrCreateDynamicTMPFont(BODY_TTF_PATH, BODY_SDF_PATH);
        outlinedTitleMaterial = LoadOrCreateOutlinedTMPMaterial(titleFontAsset, TITLE_OUTLINED_MAT_PATH, Hex("#2E221A"), 0.22f, true);
        whiteOutlinedTitleMaterial = LoadOrCreateOutlinedTMPMaterial(titleFontAsset, TITLE_WHITE_OUTLINE_MAT_PATH, Color.white, 0.30f, false);
    }

    private static Material LoadOrCreateOutlinedTMPMaterial(TMP_FontAsset fontAsset, string matPath, Color outlineColor, float outlineWidth, bool enableUnderlay)
    {
        if (fontAsset == null || fontAsset.material == null) return null;

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(fontAsset.material);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        mat.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.material.GetTexture(ShaderUtilities.ID_MainTex));
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
        if (enableUnderlay)
        {
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.18f, 0.13f, 0.10f, 0.80f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
        }
        else
        {
            mat.DisableKeyword("UNDERLAY_ON");
        }

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static TMP_FontAsset LoadOrCreateDynamicTMPFont(string ttfPath, string sdfAssetPath)
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfAssetPath);
        if (existing != null && existing.material != null) return existing;

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (sourceFont == null)
        {
            Debug.LogWarning("[HappyBurgerUIBuilder] Không tìm thấy font TTF tại: " + ttfPath);
            return null;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            64,
            6,
            GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic
        );

        if (fontAsset == null) return null;

        fontAsset.name = Path.GetFileNameWithoutExtension(sdfAssetPath);
        AssetDatabase.CreateAsset(fontAsset, sdfAssetPath);

        if (fontAsset.material != null)
        {
            fontAsset.material.name = fontAsset.name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, sdfAssetPath);
        }
        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
        {
            fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], sdfAssetPath);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("[HappyBurgerUIBuilder] Đã tạo Dynamic TMP Font Asset (hỗ trợ full tiếng Việt): " + sdfAssetPath);
        return fontAsset;
    }

    // =========================================================================
    // SPRITE GENERATION (CRISP ANTI-ALIASED 9-SLICE PNGs) & ICON IMPORT
    // =========================================================================
    private static void EnsureDirectories()
    {
        if (!Directory.Exists(ICONS_DIR)) Directory.CreateDirectory(ICONS_DIR);
        if (!Directory.Exists(SPRITES_DIR)) Directory.CreateDirectory(SPRITES_DIR);
    }

    private static void ConfigureFigmaIcons()
    {
        ConfigureSpriteFolder(ICONS_DIR);
        ConfigureSpriteFolder(FOOD_SPRITES_DIR);
    }

    private static void ConfigureSpriteFolder(string dir)
    {
        if (!Directory.Exists(dir)) return;
        string[] files = Directory.GetFiles(dir, "*.png");
        foreach (string f in files)
        {
            string assetPath = f.Replace("\\", "/");
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = true;
                imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                imp.filterMode = FilterMode.Trilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
        }
    }

    private static void GenerateAllNineSliceSprites()
    {
        // High-res @2x (256px, PPU=200) Uncompressed 9-Slice sprites for razor-sharp corners & borders
        SaveRoundedSprite("Panel_Cream", 256, 256, 56, 12, ColCream, ColCreamBorder, Color.clear, 0, new Vector4(72, 72, 72, 72));
        SaveRoundedSprite("Panel_CreamBlue", 256, 256, 56, 12, ColCream, ColBlueBtn, Color.clear, 0, new Vector4(72, 72, 72, 72));
        SaveRoundedSprite("Card_White", 256, 256, 48, 8, Color.white, ColCardBorder, Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("IconBox_Cream", 256, 256, 48, 10, ColIconBoxBg, ColIconBoxBorder, Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("QuickBtn_Cream", 256, 256, 48, 10, ColCream, ColIconBoxBorder, Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Header_Orange", 256, 200, 52, 8, ColOrangeHeader, Hex("#FFB37A"), ColOrangeHeaderLip, 20, new Vector4(64, 64, 64, 64));
        SaveRoundedSprite("Header_Blue", 256, 192, 48, 6, ColBlueHeader, Hex("#8CC8FF"), ColBlueHeaderLip, 16, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Green", 256, 200, 48, 6, ColGreenBtn, Hex("#9FF5AA"), ColGreenLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Orange", 256, 200, 48, 6, ColOrangeBtn, Hex("#FFD19C"), ColOrangeLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Blue", 256, 200, 48, 6, ColBlueBtn, Hex("#A8DCFF"), ColBlueLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Gray", 256, 200, 48, 6, ColGrayBtn, Hex("#D0D7DE"), ColGrayLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Purple", 256, 200, 48, 6, ColPurpleBtn, Hex("#C4B5FD"), ColPurpleLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Btn_Red", 256, 200, 48, 6, ColRedBtn, Hex("#FCA5A5"), ColRedLip, 20, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("Pill_White", 256, 144, 68, 8, Color.white, Hex("#D9B878"), Color.clear, 0, new Vector4(72, 0, 72, 0));
        SaveRoundedSprite("Progress_Track", 256, 144, 68, 8, Hex("#3A4640"), Color.white, Color.clear, 0, new Vector4(72, 0, 72, 0));
        SaveRoundedSprite("Progress_MiniTrack", 128, 56, 26, 4, Hex("#3A4640"), Hex("#24302B"), Color.clear, 0, new Vector4(28, 0, 28, 0));
        SaveRoundedSprite("Progress_MiniMask", 128, 48, 22, 0, Color.white, Color.clear, Color.clear, 0, new Vector4(24, 0, 24, 0));
        SaveRoundedSprite("Progress_FillGreen", 64, 64, 0, 0, Hex("#22C55E"), Color.clear, Color.clear, 0, Vector4.zero);
        SaveRoundedSprite("Badge_Red", 192, 112, 32, 6, Hex("#E53935"), Color.white, Color.clear, 0, new Vector4(40, 36, 40, 36));
        SaveCircleSprite("Btn_CloseRed", 256, Hex("#E53935"), Color.white, 16);
        SaveCircleSprite("Circle_Emblem", 512, ColCream, Hex("#FF8A1E"), 28);
        SaveScallopStripe("Awning_Blue", 192, 216, Hex("#1E88E5"));
        SaveScallopStripe("Awning_White", 192, 216, Color.white);
        SaveMainMenuSunburstBG("MainMenu_BG", 540, 960);
        SaveSunburstRaysOverlay("MainMenu_Rays", 512);

        // Theme 2: Tropical Beach (Turquoise Ocean -> Sunny Sand Gold -> Coral)
        SaveRoundedSprite("Header_BeachTeal", 256, 200, 52, 8, Hex("#00A8C6"), Hex("#7CEBFF"), Hex("#006D87"), 20, new Vector4(64, 64, 64, 64));
        SaveCircleSprite("Circle_BeachEmblem", 512, Hex("#FFF8E6"), Hex("#00B4D8"), 28);
        SaveCustomGradientSunburstBG("MainMenu_BeachBG", 540, 960, Hex("#FFE07D"), Hex("#00B4D8"), Hex("#0077B6"));
        SaveCustomSunburstRaysOverlay("MainMenu_BeachRays", 512, Hex("#B8F4FF"));

        // Theme 3: Cinema Lounge (Royal Velvet Purple -> Gold)
        SaveRoundedSprite("Header_CinemaPurple", 256, 200, 52, 8, Hex("#7B2CBF"), Hex("#D8B4FE"), Hex("#4C1D95"), 20, new Vector4(64, 64, 64, 64));
        SaveCircleSprite("Circle_CinemaEmblem", 512, Hex("#FFF8E6"), Hex("#9D4EDD"), 28);
        SaveCustomGradientSunburstBG("MainMenu_CinemaBG", 540, 960, Hex("#F59E0B"), Hex("#7B2CBF"), Hex("#3B0764"));
        SaveCustomSunburstRaysOverlay("MainMenu_CinemaRays", 512, Hex("#FDE68A"));
        SaveOrderBubbleSprite("OrderBubble_Rounded", 256, 224);

        // Theme-aware Rounded Square Floor Upgrade Pads (9-Slice)
        SaveRoundedSprite("FloorPad_Frame_T1", 256, 256, 48, 10, Hex("#20D456"), Hex("#FFF8E1"), Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("FloorPad_Frame_T2", 256, 256, 48, 10, Hex("#00C2D1"), Hex("#FFF3B0"), Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("FloorPad_Frame_T3", 256, 256, 48, 10, Hex("#8B5CF6"), Hex("#FFD166"), Color.clear, 0, new Vector4(60, 60, 60, 60));
        SaveRoundedSprite("FloorPad_Inner", 256, 256, 38, 0, Color.white, Color.clear, Color.clear, 0, new Vector4(50, 50, 50, 50));
    }

    private static void SaveOrderBubbleSprite(string name, int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color fill = Hex("#FFFDF7");
        Color border = Hex("#5D4037");

        float bodyBottom = 38f;
        float bodyH = h - bodyBottom;
        float bodyCY = bodyBottom + bodyH * 0.5f;
        float radius = 44f;
        float borderThick = 8f;

        // Tail triangle apex at bottom-center
        Vector2 apex = new Vector2(w * 0.5f, 6f);
        float tailHalfW = 28f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;

                // SDF of rounded body centered at (w*0.5f, bodyCY)
                float cx = Mathf.Abs(px - w * 0.5f) - ((w - 12f) * 0.5f - radius);
                float cy = Mathf.Abs(py - bodyCY) - ((bodyH - 8f) * 0.5f - radius);
                float dBox = Mathf.Sqrt(Mathf.Max(cx, 0f) * Mathf.Max(cx, 0f) + Mathf.Max(cy, 0f) * Mathf.Max(cy, 0f))
                           + Mathf.Min(Mathf.Max(cx, cy), 0f) - radius;

                // SDF of downward triangle tail
                float dTail = 999f;
                if (py <= bodyBottom + 18f && py >= apex.y - 2f)
                {
                    float t = Mathf.Clamp01((py - apex.y) / (bodyBottom + 14f - apex.y));
                    float halfW = tailHalfW * t;
                    float dx = Mathf.Abs(px - apex.x) - halfW;
                    float dy = apex.y - py;
                    dTail = Mathf.Max(dx * 0.85f, dy);
                }

                float d = Mathf.Min(dBox, dTail);
                float alpha = Mathf.Clamp01(0.5f - d);
                if (alpha <= 0.001f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                Color c = (d > -borderThick) ? border : fill;
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, new Vector4(48, 72, 48, 48));
    }

    private static void SaveMainMenuSunburstBG(string name, int w, int h)
    {
        SaveCustomGradientSunburstBG(name, w, h, Hex("#FFD147"), Hex("#FF8A1E"), Hex("#C93B14"));
    }

    private static void SaveCustomGradientSunburstBG(string name, int w, int h, Color colCenter, Color colMid, Color colEdge)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = w * 0.5f;
        float cy = h * 0.59f;
        float maxDist = Mathf.Sqrt(w * w * 0.5f + h * h * 0.5f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp01(dist / (maxDist * 0.85f));
                Color c = (t < 0.45f)
                    ? Color.Lerp(colCenter, colMid, t / 0.45f)
                    : Color.Lerp(colMid, colEdge, (t - 0.45f) / 0.55f);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, Vector4.zero);
    }

    private static void SaveSunburstRaysOverlay(string name, int size)
    {
        SaveCustomSunburstRaysOverlay(name, size, Hex("#FFF3B0"));
    }

    private static void SaveCustomSunburstRaysOverlay(string name, int size, Color rayCol)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float cxy = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - cxy;
                float dy = y + 0.5f - cxy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / cxy;
                if (dist > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float angle = Mathf.Atan2(dy, dx);
                // 14 soft glowing radial rays
                float wave = Mathf.Sin(angle * 14f) * 0.5f + 0.5f;
                float ray = Mathf.SmoothStep(0.32f, 0.72f, wave);
                float radialFade = (1f - Mathf.SmoothStep(0.55f, 1.0f, dist));
                float alpha = ray * radialFade * 0.28f;
                tex.SetPixel(x, y, new Color(rayCol.r, rayCol.g, rayCol.b, alpha));
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, Vector4.zero);
    }

    private static GameObject SetupLoadingScreenManager(Dictionary<string, Sprite> sp, Dictionary<string, Sprite> ic, bool keepVisible = false)
    {
        LoadingScreenManager lsm = Object.FindFirstObjectByType<LoadingScreenManager>();
        if (lsm == null)
        {
            GameObject go = new GameObject("LoadingScreenManager");
            lsm = go.AddComponent<LoadingScreenManager>();
        }
        if (lsm.transform.parent != null)
            lsm.transform.SetParent(null, false);

        string bgKey = activeThemeIndex == 2 ? "MainMenu_BeachBG" : (activeThemeIndex == 3 ? "MainMenu_CinemaBG" : "MainMenu_BG");
        string raysKey = activeThemeIndex == 2 ? "MainMenu_BeachRays" : (activeThemeIndex == 3 ? "MainMenu_CinemaRays" : "MainMenu_Rays");
        if (sp.ContainsKey(bgKey)) lsm.bgSprite = sp[bgKey];
        else if (sp.ContainsKey("MainMenu_BG")) lsm.bgSprite = sp["MainMenu_BG"];
        if (sp.ContainsKey(raysKey)) lsm.raysSprite = sp[raysKey];
        else if (sp.ContainsKey("MainMenu_Rays")) lsm.raysSprite = sp["MainMenu_Rays"];
        lsm.burgerIconSprite = GetThemeMainFoodSprite(ic);
        if (sp.ContainsKey("Progress_Track")) lsm.trackSprite = sp["Progress_Track"];
        if (sp.ContainsKey("Pill_White")) lsm.pillSprite = sp["Pill_White"];
        if (sp.ContainsKey("Progress_FillGreen")) lsm.fillSprite = sp["Progress_FillGreen"];
        lsm.titleFont = titleFontAsset;
        lsm.bodyFont = bodyFontAsset;
        lsm.titleOutlineMaterial = outlinedTitleMaterial;

        GameObject loadingCanvas = lsm.RebuildLoadingCanvas(keepVisible);
        if (loadingCanvas != null)
            EditorUtility.SetDirty(loadingCanvas);
        EditorUtility.SetDirty(lsm);
        return loadingCanvas;
    }

    private static void SaveRoundedSprite(string name, int w, int h, float radius, float border, Color fill, Color borderCol, Color lipCol, int lipH, Vector4 sliceBorder)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dOuter = RoundedRectSDF(x + 0.5f, y + 0.5f, w, h, radius);
                float alpha = Mathf.Clamp01(0.5f - dOuter);
                if (alpha <= 0.001f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                Color c = fill;
                if (lipH > 0 && y < lipH)
                {
                    c = lipCol;
                }
                else if (border > 0 && dOuter > -border)
                {
                    c = borderCol;
                }
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, sliceBorder);
    }

    private static void SaveCircleSprite(string name, int size, Color fill, Color borderCol, float borderW)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f - 1f;
        float cx = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cx));
                float alpha = Mathf.Clamp01(r - dist + 0.5f);
                if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color c = (dist > r - borderW) ? borderCol : fill;
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, Vector4.zero);
    }

    private static void SaveScallopStripe(string name, int w, int h, Color fill)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float r = w * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float alpha = 1f;
                if (y < r)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    alpha = Mathf.Clamp01(r - dist + 0.5f);
                }
                Color c = fill;
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        WritePngAndImport(name, tex, new Vector4(0, 96, 0, 24));
    }

    private static float RoundedRectSDF(float px, float py, float w, float h, float r)
    {
        float cx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - r);
        float cy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - r);
        float outside = Mathf.Sqrt(Mathf.Max(cx, 0f) * Mathf.Max(cx, 0f) + Mathf.Max(cy, 0f) * Mathf.Max(cy, 0f));
        float inside = Mathf.Min(Mathf.Max(cx, cy), 0f);
        return outside + inside - r;
    }

    private static void WritePngAndImport(string name, Texture2D tex, Vector4 border)
    {
        string path = $"{SPRITES_DIR}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 200f;
            imp.spriteBorder = border;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
    }

    private static Dictionary<string, Sprite> LoadSprites()
    {
        var dict = new Dictionary<string, Sprite>();
        foreach (string f in Directory.GetFiles(SPRITES_DIR, "*.png"))
        {
            string p = f.Replace("\\", "/");
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s != null) dict[Path.GetFileNameWithoutExtension(p)] = s;
        }
        return dict;
    }

    private static Dictionary<string, Sprite> LoadIcons()
    {
        var dict = new Dictionary<string, Sprite>();
        foreach (string dir in new[] { ICONS_DIR, FOOD_SPRITES_DIR })
        {
            if (!Directory.Exists(dir)) continue;
            foreach (string f in Directory.GetFiles(dir, "*.png"))
            {
                string p = f.Replace("\\", "/");
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (s != null) dict[Path.GetFileNameWithoutExtension(p)] = s;
            }
        }
        return dict;
    }

    private static int ResolveCurrentThemeIndex()
    {
        ProgressionManager pm = Object.FindFirstObjectByType<ProgressionManager>();
        if (pm != null && pm.themeIndex >= 1 && pm.themeIndex <= 3)
            return pm.themeIndex;

        string sceneName = EditorSceneManager.GetActiveScene().name.ToLowerInvariant();
        if (sceneName.Contains("2")) return 2;
        if (sceneName.Contains("3")) return 3;
        return 1;
    }

    private static Sprite GetThemeHeaderSprite(Dictionary<string, Sprite> sp)
    {
        if (activeThemeIndex == 2 && sp.ContainsKey("Header_BeachTeal")) return sp["Header_BeachTeal"];
        if (activeThemeIndex == 3 && sp.ContainsKey("Header_CinemaPurple")) return sp["Header_CinemaPurple"];
        return sp["Header_Orange"];
    }

    private static Sprite GetThemeMainFoodSprite(Dictionary<string, Sprite> ic)
    {
        if (activeThemeIndex == 2 && ic.ContainsKey("Food_BBQ")) return ic["Food_BBQ"];
        if (activeThemeIndex == 3 && ic.ContainsKey("Food_Popcorn")) return ic["Food_Popcorn"];
        if (ic.ContainsKey("Food_Burger")) return ic["Food_Burger"];
        return ic["Icon_Burger"];
    }

    private static Sprite GetThemeDrinkSprite(Dictionary<string, Sprite> ic)
    {
        if (activeThemeIndex == 2 && ic.ContainsKey("Food_IceCream")) return ic["Food_IceCream"];
        if (activeThemeIndex == 3 && ic.ContainsKey("Food_Cola")) return ic["Food_Cola"];
        if (ic.ContainsKey("Food_Coffee")) return ic["Food_Coffee"];
        return ic["Icon_Coffee"];
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
