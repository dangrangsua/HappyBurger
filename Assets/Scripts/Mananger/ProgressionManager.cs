using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Quản lý toàn bộ tiến độ Theme 1 (Nhà Hàng Burger Cổ Điển):
/// 10 Level - 70 Bước xây dựng & nâng cấp tuần tự - 210 Sao (3 sao / bước).
/// Tự mở khóa từng ô BuildingUpgrade, cập nhật HUD Level/Sao/Mục tiêu và chỉ dẫn 3D.
/// </summary>
public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance;

    [Serializable]
    public struct StepGoal
    {
        public int levelNumber;
        public string nodeId;
        public int targetLevel;
        public string description;
        public int starReward;

        public StepGoal(int lv, string id, int targetLv, string desc, int stars = 3)
        {
            levelNumber = lv;
            nodeId = id;
            targetLevel = targetLv;
            description = desc;
            starReward = stars;
        }
    }

    [Header("Cấu hình Theme (1: Burger | 2: Bãi Biển | 3: Rạp Phim)")]
    public int themeIndex = 1;
    [Tooltip("Bật để mở khóa sẵn tất cả Theme trên nút Chi Nhánh (dùng khi test chuyển map)")]
    public bool unlockAllThemesForTesting = false;

    [Header("HUD Tiến độ (Trên UICanvas)")]
    public TextMeshProUGUI levelBadgeText;
    public Image starFillImage;
    public TextMeshProUGUI starCountText;
    public TextMeshProUGUI currentGoalText;
    public GameObject levelUpBanner;
    public TextMeshProUGUI levelUpBannerText;

    [Header("Chỉ dẫn 3D trên ô mục tiêu")]
    public bool show3DGoalPointer = true;
    public float pointerHeight = 2.6f;

    [Header("Test nhanh (Tuỳ chọn)")]
    [Tooltip("Bật để dùng phím F9 bỏ qua bước hiện tại hoặc F10 cộng +$1000 khi test")]
    public bool enableDebugHotkeys = false;

    private readonly List<StepGoal> steps = new List<StepGoal>();
    private readonly Dictionary<string, BuildingUpgrade> nodeMap = new Dictionary<string, BuildingUpgrade>();
    private readonly Dictionary<int, int> levelTotalStars = new Dictionary<int, int>();

    private int currentStepIndex = 0;
    private int currentLevel = 1;
    private int currentLevelStars = 0;
    private int totalStars = 0;

    public int CurrentLevel => currentLevel;
    public bool IsAllDone => currentStepIndex >= steps.Count;

    private Transform goalPointerTransform;
    private Coroutine bannerCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        BuildStepsForCurrentTheme();
    }

    private void BuildStepsForCurrentTheme()
    {
        switch (themeIndex)
        {
            case 2:
                BuildTheme2Steps();
                break;
            case 3:
                BuildTheme3Steps();
                break;
            default:
                BuildTheme1Steps();
                break;
        }
    }

    private void OnEnable()
    {
        BuildingUpgrade.OnUpgradeCompleted += HandleBuildingUpgraded;
    }

    private void OnDisable()
    {
        BuildingUpgrade.OnUpgradeCompleted -= HandleBuildingUpgraded;
    }

    private void Start()
    {
        RegisterAllBuildingNodes();

        if (levelUpBanner != null) levelUpBanner.SetActive(false);

        if (show3DGoalPointer)
        {
            CreateGoalPointer();
        }

        // Đảm bảo có ThemeManager trên scene và đồng bộ chế độ test
        if (ThemeManager.Instance == null)
        {
            ThemeManager tm = gameObject.AddComponent<ThemeManager>();
            tm.unlockAllThemesForTesting = unlockAllThemesForTesting;
            tm.autoCreateMapUI = (HappyBurgerUIController.Instance == null);
        }
        else if (unlockAllThemesForTesting)
        {
            ThemeManager.Instance.unlockAllThemesForTesting = true;
        }

        // Tải dữ liệu Save (nếu có) trước khi mở ô mục tiêu hiện tại
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.TryLoadGame();
        }

        // Nếu file save đã hoàn thành Theme hiện tại -> đảm bảo Theme kế tiếp đã mở khóa (không bật popup lặp lại)
        if (currentStepIndex >= steps.Count && ThemeManager.Instance != null)
        {
            ThemeManager.Instance.OnThemeCompleted(themeIndex, showPopup: false);
        }

        ActivateCurrentStep();
    }

    public void FillSaveData(out int stepIdx, out int lv, out int lvStars, out int allStars)
    {
        stepIdx = currentStepIndex;
        lv = currentLevel;
        lvStars = currentLevelStars;
        allStars = totalStars;
    }

    public void LoadSavedProgress(int stepIdx, int lv, int lvStars, int allStars)
    {
        currentStepIndex = Mathf.Clamp(stepIdx, 0, steps.Count);
        currentLevel = Mathf.Max(1, lv);
        currentLevelStars = Mathf.Max(0, lvStars);
        totalStars = Mathf.Max(0, allStars);
    }

    private void Update()
    {
        // Nhấp nhô mũi tên chỉ dẫn 3D trên ô mục tiêu đang mở
        if (goalPointerTransform != null && goalPointerTransform.gameObject.activeSelf)
        {
            Vector3 p = goalPointerTransform.position;
            p.y = pointerHeight + Mathf.Sin(Time.time * 4f) * 0.35f;
            goalPointerTransform.position = p;
            goalPointerTransform.Rotate(Vector3.up, 120f * Time.deltaTime, Space.World);
        }

        if (enableDebugHotkeys)
        {
            if (Input.GetKeyDown(KeyCode.F10) && MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(1000);
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                SkipCurrentStepForDebug();
            }
        }
    }

    private void RegisterAllBuildingNodes()
    {
        nodeMap.Clear();
        BuildingUpgrade[] allNodes = FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // Pass 1: Ưu tiên các công trình đang Active trong scene (tránh object Theme cũ đã ẩn chiếm nodeId)
        for (int i = 0; i < allNodes.Length; i++)
        {
            BuildingUpgrade node = allNodes[i];
            if (node == null || string.IsNullOrEmpty(node.nodeId)) continue;
            if (!node.gameObject.activeInHierarchy) continue;

            node.InitializeState();
            node.SetPurchaseUnlocked(false, 0);

            if (!nodeMap.ContainsKey(node.nodeId))
            {
                nodeMap.Add(node.nodeId, node);
            }
        }

        // Pass 2: Fallback cho node chưa có trong map (giữ tương thích nếu có node đặc biệt khởi đầu ẩn)
        for (int i = 0; i < allNodes.Length; i++)
        {
            BuildingUpgrade node = allNodes[i];
            if (node == null || string.IsNullOrEmpty(node.nodeId)) continue;
            if (nodeMap.ContainsKey(node.nodeId)) continue;

            node.InitializeState();
            node.SetPurchaseUnlocked(false, 0);
            nodeMap.Add(node.nodeId, node);
        }
    }

    private void ActivateCurrentStep()
    {
        // Khóa toàn bộ ô trước, sau đó chỉ mở đúng ô của bước hiện tại
        foreach (var kv in nodeMap)
        {
            kv.Value.SetPurchaseUnlocked(false, kv.Value.currentLevel);
        }

        // Bỏ qua các bước bị thiếu nodeId (phòng ngừa nếu người dùng xóa 1 object)
        while (currentStepIndex < steps.Count)
        {
            StepGoal step = steps[currentStepIndex];
            if (!nodeMap.TryGetValue(step.nodeId, out BuildingUpgrade node))
            {
                Debug.LogWarning($"[ProgressionManager] Không tìm thấy BuildingUpgrade có nodeId='{step.nodeId}', tự bỏ qua bước này.");
                AwardStepStarsAndAdvance(step);
                continue;
            }

            if (node.currentLevel >= step.targetLevel)
            {
                AwardStepStarsAndAdvance(step);
                continue;
            }

            // Mở khóa duy nhất công trình của bước hiện tại tới đúng targetLevel
            node.SetPurchaseUnlocked(true, step.targetLevel);
            MovePointerTo(node.transform.position);
            RefreshHUD();
            return;
        }

        // Hoàn thành toàn bộ 10 Level Theme 1!
        if (goalPointerTransform != null) goalPointerTransform.gameObject.SetActive(false);
        RefreshHUD();
    }

    private void HandleBuildingUpgraded(BuildingUpgrade node, int newLevel)
    {
        if (currentStepIndex >= steps.Count) return;

        StepGoal step = steps[currentStepIndex];
        if (node.nodeId != step.nodeId || newLevel < step.targetLevel) return;

        AwardStepStarsAndAdvance(step);
        ActivateCurrentStep();
    }

    private void AwardStepStarsAndAdvance(StepGoal completedStep)
    {
        int prevLevel = completedStep.levelNumber;
        totalStars += completedStep.starReward;
        currentLevelStars += completedStep.starReward;
        currentStepIndex++;

        bool didLevelUp = false;

        if (currentStepIndex < steps.Count)
        {
            int nextLevel = steps[currentStepIndex].levelNumber;
            if (nextLevel > prevLevel)
            {
                didLevelUp = true;
                currentLevel = nextLevel;
                currentLevelStars = 0;
                ShowLevelUpBanner($"LEVEL {currentLevel}!");
                if (HappyBurgerUIController.Instance != null)
                {
                    HappyBurgerUIController.Instance.ShowLevelUpPopup(currentLevel);
                }
            }
        }
        else
        {
            didLevelUp = true;
            ShowLevelUpBanner($"THEME {themeIndex} HOÀN THÀNH!");
            if (HappyBurgerUIController.Instance != null)
            {
                HappyBurgerUIController.Instance.OpenWinScreen();
            }
            if (ThemeManager.Instance != null)
            {
                ThemeManager.Instance.OnThemeCompleted(themeIndex, showPopup: HappyBurgerUIController.Instance == null);
            }
        }

        // Tự động mở Pop-up Unlock CHỈ cho 5 mốc chính (targetLevel == 1)
        if (!didLevelUp && completedStep.targetLevel == 1 && HappyBurgerUIController.Instance != null)
        {
            TryShowMachineUnlockPopup(completedStep);
        }
    }

    private void TryShowMachineUnlockPopup(StepGoal step)
    {
        string id = (step.nodeId ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(id)) return;

        switch (id)
        {
            // Theme 1: Classic Diner
            case "may_burger_1":
                HappyBurgerUIController.Instance.OpenUnlockBurgerMachine();
                break;

            case "may_cafe_1":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "COFFEE MACHINE #1",
                    "Brew fresh coffee automatically & serve customers!",
                    FoodType.Coffee);
                break;

            case "drive_thru_counter":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "DRIVE-THRU UNLOCKED!",
                    "Serve cars quickly right at the Drive-Thru lane!",
                    FoodType.Burger);
                break;

            case "take_away":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "TAKE-AWAY COUNTER!",
                    "Customers can pick up quick orders to go!",
                    themeIndex == 2 ? FoodType.BBQ : FoodType.Coffee);
                break;

            case "wc":
            case "passive_income":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "PASSIVE INCOME ZONE!",
                    "Earn automatic passive cash from happy guests!",
                    FoodType.Burger);
                break;

            // Theme 2: Tropical Beach
            case "may_bbq_1":
                HappyBurgerUIController.Instance.OpenUnlockBurgerMachine();
                break;

            case "may_kem_1":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "ICE CREAM MACHINE!",
                    "Scoop sweet tropical ice cream for beach guests!",
                    FoodType.IceCream);
                break;

            case "may_mocktail_1":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "MOCKTAIL BAR!",
                    "Mix refreshing beach mocktails for VIP guests!",
                    FoodType.Mocktail);
                break;

            case "van_luot_song":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "SURFBOARD RENTAL!",
                    "Earn automatic passive cash from happy surfers!",
                    FoodType.Mocktail);
                break;

            // Theme 3: Cinema Lounge
            case "may_popcorn_1":
                HappyBurgerUIController.Instance.OpenUnlockBurgerMachine();
                break;

            case "may_hotdog_1":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "HOTDOG STAND!",
                    "Serve classic hotdogs to cinema guests!",
                    FoodType.Hotdog);
                break;

            case "may_cola_1":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "COLA FOUNTAIN!",
                    "Pour ice-cold cola for moviegoers!",
                    FoodType.Cola);
                break;

            case "quay_ve":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "TICKET & SNACK COUNTER!",
                    "Serve quick snacks to cinema guests!",
                    FoodType.Popcorn);
                break;

            case "khu_gap_thu":
                HappyBurgerUIController.Instance.ShowUnlockPopup(
                    "ARCADE CLAW ZONE!",
                    "Earn automatic passive cash from arcade guests!",
                    FoodType.Popcorn);
                break;
        }
    }

    private void RefreshHUD()
    {
        bool isAllDone = currentStepIndex >= steps.Count;

        if (levelBadgeText != null)
        {
            levelBadgeText.text = currentLevel.ToString();
        }

        int reqStars = levelTotalStars.ContainsKey(currentLevel) ? levelTotalStars[currentLevel] : 12;

        if (starFillImage != null)
        {
            starFillImage.fillAmount = isAllDone ? 1f : Mathf.Clamp01((float)currentLevelStars / Mathf.Max(1, reqStars));
        }

        if (starCountText != null)
        {
            starCountText.text = isAllDone ? "MAX" : $"{currentLevelStars} / {reqStars}";
        }

        if (currentGoalText != null)
        {
            if (isAllDone)
            {
                string themeTitle = themeIndex == 2 ? "Bãi Biển" : (themeIndex == 3 ? "Rạp Phim" : "Nhà Hàng Burger Cổ Điển");
                currentGoalText.text = $"Chúc mừng! {themeTitle} đã nâng cấp tối đa!";
            }
            else
            {
                StepGoal step = steps[currentStepIndex];
                int cost = 0;
                if (nodeMap.TryGetValue(step.nodeId, out BuildingUpgrade node))
                {
                    cost = node.RemainingCost > 0 ? node.RemainingCost : node.GetCostForLevel(step.targetLevel);
                }
                currentGoalText.text = $"Mục tiêu: {step.description} (${cost})";
            }
        }
    }

    private void ShowLevelUpBanner(string message)
    {
        if (levelUpBanner == null) return;

        if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
        bannerCoroutine = StartCoroutine(ShowBannerRoutine(message));
    }

    private IEnumerator ShowBannerRoutine(string message)
    {
        if (levelUpBannerText != null) levelUpBannerText.text = message;
        levelUpBanner.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        levelUpBanner.SetActive(false);
        bannerCoroutine = null;
    }

    private void CreateGoalPointer()
    {
        GameObject pointer = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pointer.name = "GoalPointer3D";
        pointer.transform.SetParent(transform, false);
        pointer.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
        pointer.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);

        Collider col = pointer.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = pointer.GetComponent<Renderer>();
        if (r != null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material mat = new Material(urpLit);
                mat.color = new Color(1f, 0.85f, 0.1f, 1f);
                r.material = mat;
            }
        }

        goalPointerTransform = pointer.transform;
    }

    private void MovePointerTo(Vector3 targetPos)
    {
        if (goalPointerTransform == null) return;
        goalPointerTransform.gameObject.SetActive(true);
        goalPointerTransform.position = new Vector3(targetPos.x, pointerHeight, targetPos.z);
    }

    [ContextMenu("Skip Current Step (Debug)")]
    public void SkipCurrentStepForDebug()
    {
        if (currentStepIndex >= steps.Count) return;
        StepGoal step = steps[currentStepIndex];
        if (nodeMap.TryGetValue(step.nodeId, out BuildingUpgrade node))
        {
            node.UpgradeToNextLevel();
        }
    }

    /// <summary>
    /// 70 bước chuẩn theo bảng thiết kế Theme 1 (Nhà Hàng Burger Cổ Điển) - Tổng 210 Sao.
    /// </summary>
    private void BuildTheme1Steps()
    {
        steps.Clear();

        // LEVEL 1 (4 bước = 12 sao)
        steps.Add(new StepGoal(1, "quay_thanh_toan", 1, "Xây Quầy Thanh Toán"));
        steps.Add(new StepGoal(1, "may_burger_1",    1, "Xây Máy Burger #1"));
        steps.Add(new StepGoal(1, "ban_don_1",       1, "Xây Bàn Đơn #1"));
        steps.Add(new StepGoal(1, "ban_don_2",       1, "Xây Bàn Đơn #2"));

        // LEVEL 2 (6 bước = 18 sao)
        steps.Add(new StepGoal(2, "ban_don_3",       1, "Xây Bàn Đơn #3"));
        steps.Add(new StepGoal(2, "ban_2_1",         1, "Xây Bàn 2 #1"));
        steps.Add(new StepGoal(2, "ban_2_2",         1, "Xây Bàn 2 #2"));
        steps.Add(new StepGoal(2, "ban_don_1",       2, "Nâng Bàn Đơn #1 lên Lv2"));
        steps.Add(new StepGoal(2, "ban_don_2",       2, "Nâng Bàn Đơn #2 lên Lv2"));
        steps.Add(new StepGoal(2, "may_burger_1",    2, "Nâng Máy Burger #1 lên Lv2"));

        // LEVEL 3 (8 bước = 24 sao)
        steps.Add(new StepGoal(3, "phong_upgrade",   1, "Xây Phòng Upgrade"));
        steps.Add(new StepGoal(3, "may_burger_2",    1, "Xây Máy Burger #2"));
        steps.Add(new StepGoal(3, "ban_2_3",         1, "Xây Bàn 2 #3"));
        steps.Add(new StepGoal(3, "ban_4_1",         1, "Xây Bàn 4 #1"));
        steps.Add(new StepGoal(3, "ban_don_3",       2, "Nâng Bàn Đơn #3 lên Lv2"));
        steps.Add(new StepGoal(3, "ban_don_1",       3, "Nâng Bàn Đơn #1 lên Lv3"));
        steps.Add(new StepGoal(3, "ban_don_2",       3, "Nâng Bàn Đơn #2 lên Lv3"));
        steps.Add(new StepGoal(3, "ban_don_3",       3, "Nâng Bàn Đơn #3 lên Lv3"));

        // LEVEL 4 (8 bước = 24 sao)
        steps.Add(new StepGoal(4, "phong_hr",        1, "Xây Phòng HR"));
        steps.Add(new StepGoal(4, "ban_4_2",         1, "Xây Bàn 4 #2"));
        steps.Add(new StepGoal(4, "ban_4_3",         1, "Xây Bàn 4 #3"));
        steps.Add(new StepGoal(4, "may_burger_2",    2, "Nâng Máy Burger #2 lên Lv2"));
        steps.Add(new StepGoal(4, "may_burger_1",    3, "Nâng Máy Burger #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(4, "ban_2_1",         2, "Nâng Bàn 2 #1 lên Lv2"));
        steps.Add(new StepGoal(4, "ban_2_2",         2, "Nâng Bàn 2 #2 lên Lv2"));
        steps.Add(new StepGoal(4, "ban_2_3",         2, "Nâng Bàn 2 #3 lên Lv2"));

        // LEVEL 5 (8 bước = 24 sao)
        steps.Add(new StepGoal(5, "drive_thru_counter", 1, "Xây Quầy xếp Drive-Thru"));
        steps.Add(new StepGoal(5, "drive_thru_window",  1, "Xây Quầy giao Drive-Thru"));
        steps.Add(new StepGoal(5, "may_burger_3",       1, "Xây Máy Burger #3"));
        steps.Add(new StepGoal(5, "may_burger_2",       3, "Nâng Máy Burger #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "may_burger_3",       2, "Nâng Máy Burger #3 lên Lv2"));
        steps.Add(new StepGoal(5, "ban_2_1",            3, "Nâng Bàn 2 #1 lên Lv3"));
        steps.Add(new StepGoal(5, "ban_2_2",            3, "Nâng Bàn 2 #2 lên Lv3"));
        steps.Add(new StepGoal(5, "ban_2_3",            3, "Nâng Bàn 2 #3 lên Lv3"));

        // LEVEL 6 (8 bước = 24 sao)
        steps.Add(new StepGoal(6, "may_cafe_1",      1, "Xây Máy Cafe #1"));
        steps.Add(new StepGoal(6, "ban_cafe_1",      1, "Xây Bàn Cafe #1"));
        steps.Add(new StepGoal(6, "ban_cafe_2",      1, "Xây Bàn Cafe #2"));
        steps.Add(new StepGoal(6, "ban_cafe_3",      1, "Xây Bàn Cafe #3"));
        steps.Add(new StepGoal(6, "may_burger_3",    3, "Nâng Máy Burger #3 lên Lv3 (Max)"));
        steps.Add(new StepGoal(6, "ban_4_1",         2, "Nâng Bàn 4 #1 lên Lv2"));
        steps.Add(new StepGoal(6, "ban_4_2",         2, "Nâng Bàn 4 #2 lên Lv2"));
        steps.Add(new StepGoal(6, "ban_4_3",         2, "Nâng Bàn 4 #3 lên Lv2"));

        // LEVEL 7 (9 bước = 27 sao)
        steps.Add(new StepGoal(7, "may_cafe_2",      1, "Xây Máy Cafe #2"));
        steps.Add(new StepGoal(7, "ban_cafe_4",      1, "Xây Bàn Cafe #4"));
        steps.Add(new StepGoal(7, "ban_cafe_5",      1, "Xây Bàn Cafe #5"));
        steps.Add(new StepGoal(7, "ban_cafe_6",      1, "Xây Bàn Cafe #6"));
        steps.Add(new StepGoal(7, "ban_cafe_7",      1, "Xây Bàn Cafe #7"));
        steps.Add(new StepGoal(7, "may_cafe_1",      2, "Nâng Máy Cafe #1 lên Lv2"));
        steps.Add(new StepGoal(7, "ban_4_1",         3, "Nâng Bàn 4 #1 lên Lv3"));
        steps.Add(new StepGoal(7, "ban_4_2",         3, "Nâng Bàn 4 #2 lên Lv3"));
        steps.Add(new StepGoal(7, "ban_4_3",         3, "Nâng Bàn 4 #3 lên Lv3"));

        // LEVEL 8 (8 bước = 24 sao)
        steps.Add(new StepGoal(8, "take_away",       1, "Xây Khu đồ uống mang đi"));
        steps.Add(new StepGoal(8, "wc",              1, "Xây Nhà vệ sinh"));
        steps.Add(new StepGoal(8, "may_cafe_2",      2, "Nâng Máy Cafe #2 lên Lv2"));
        steps.Add(new StepGoal(8, "may_cafe_1",      3, "Nâng Máy Cafe #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(8, "ban_cafe_1",      2, "Nâng Bàn Cafe #1 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_cafe_2",      2, "Nâng Bàn Cafe #2 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_cafe_3",      2, "Nâng Bàn Cafe #3 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_cafe_4",      2, "Nâng Bàn Cafe #4 lên Lv2"));

        // LEVEL 9 (7 bước = 21 sao)
        steps.Add(new StepGoal(9, "may_cafe_2",      3, "Nâng Máy Cafe #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(9, "ban_cafe_5",      2, "Nâng Bàn Cafe #5 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_cafe_6",      2, "Nâng Bàn Cafe #6 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_cafe_7",      2, "Nâng Bàn Cafe #7 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_cafe_1",      3, "Nâng Bàn Cafe #1 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_cafe_2",      3, "Nâng Bàn Cafe #2 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_cafe_3",      3, "Nâng Bàn Cafe #3 lên Lv3"));

        // LEVEL 10 (4 bước = 12 sao)
        steps.Add(new StepGoal(10, "ban_cafe_4",     3, "Nâng Bàn Cafe #4 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_cafe_5",     3, "Nâng Bàn Cafe #5 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_cafe_6",     3, "Nâng Bàn Cafe #6 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_cafe_7",     3, "Nâng Bàn Cafe #7 lên Lv3"));

        RecalculateLevelStars();
    }

    /// <summary>
    /// Tiến độ Theme 2 (Bãi Biển): 10 Level, 26 công trình xây dựng + 42 lượt nâng cấp (mọi bàn & máy lên tối đa Lv3).
    /// Khớp nodeId dùng cho scene Theme2_Beach.
    /// </summary>
    private void BuildTheme2Steps()
    {
        steps.Clear();

        // LEVEL 1 (5 bước = 15 sao)
        steps.Add(new StepGoal(1, "quay_thanh_toan", 1, "Xây Quầy Thanh Toán"));
        steps.Add(new StepGoal(1, "may_bbq_1",       1, "Xây Máy nướng BBQ #1"));
        steps.Add(new StepGoal(1, "sunbed_1",        1, "Xây Ghế Sunbed #1"));
        steps.Add(new StepGoal(1, "sunbed_2",        1, "Xây Ghế Sunbed #2"));
        steps.Add(new StepGoal(1, "sunbed_3",        1, "Xây Ghế Sunbed #3"));

        // LEVEL 2 (7 bước = 21 sao)
        steps.Add(new StepGoal(2, "may_kem_1",       1, "Xây Máy làm Kem"));
        steps.Add(new StepGoal(2, "ban_o_1",         1, "Xây Bàn Ô che nắng #1"));
        steps.Add(new StepGoal(2, "ban_o_2",         1, "Xây Bàn Ô che nắng #2"));
        steps.Add(new StepGoal(2, "sunbed_1",        2, "Nâng Ghế Sunbed #1 lên Lv2"));
        steps.Add(new StepGoal(2, "sunbed_2",        2, "Nâng Ghế Sunbed #2 lên Lv2"));
        steps.Add(new StepGoal(2, "sunbed_3",        2, "Nâng Ghế Sunbed #3 lên Lv2"));
        steps.Add(new StepGoal(2, "may_bbq_1",       2, "Nâng Máy nướng BBQ #1 lên Lv2"));

        // LEVEL 3 (7 bước = 21 sao)
        steps.Add(new StepGoal(3, "phong_upgrade",   1, "Xây Phòng Upgrade"));
        steps.Add(new StepGoal(3, "ban_tiec_1",      1, "Xây Bàn tiệc #1"));
        steps.Add(new StepGoal(3, "ban_o_1",         2, "Nâng Bàn Ô che nắng #1 lên Lv2"));
        steps.Add(new StepGoal(3, "ban_o_2",         2, "Nâng Bàn Ô che nắng #2 lên Lv2"));
        steps.Add(new StepGoal(3, "sunbed_1",        3, "Nâng Ghế Sunbed #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(3, "sunbed_2",        3, "Nâng Ghế Sunbed #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(3, "sunbed_3",        3, "Nâng Ghế Sunbed #3 lên Lv3 (Max)"));

        // LEVEL 4 (7 bước = 21 sao)
        steps.Add(new StepGoal(4, "phong_hr",        1, "Xây Phòng HR"));
        steps.Add(new StepGoal(4, "ban_o_3",         1, "Xây Bàn Ô che nắng #3"));
        steps.Add(new StepGoal(4, "ban_o_4",         1, "Xây Bàn Ô che nắng #4"));
        steps.Add(new StepGoal(4, "may_kem_1",       2, "Nâng Máy làm Kem lên Lv2"));
        steps.Add(new StepGoal(4, "ban_o_3",         2, "Nâng Bàn Ô che nắng #3 lên Lv2"));
        steps.Add(new StepGoal(4, "ban_o_4",         2, "Nâng Bàn Ô che nắng #4 lên Lv2"));
        steps.Add(new StepGoal(4, "may_bbq_1",       3, "Nâng Máy nướng BBQ #1 lên Lv3 (Max)"));

        // LEVEL 5 (7 bước = 21 sao)
        steps.Add(new StepGoal(5, "take_away",       1, "Xây Quầy Take-Away ven biển"));
        steps.Add(new StepGoal(5, "may_bbq_2",       1, "Xây Máy nướng BBQ #2"));
        steps.Add(new StepGoal(5, "may_bbq_2",       2, "Nâng Máy nướng BBQ #2 lên Lv2"));
        steps.Add(new StepGoal(5, "ban_o_1",         3, "Nâng Bàn Ô che nắng #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "ban_o_2",         3, "Nâng Bàn Ô che nắng #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "ban_o_3",         3, "Nâng Bàn Ô che nắng #3 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "ban_o_4",         3, "Nâng Bàn Ô che nắng #4 lên Lv3 (Max)"));

        // LEVEL 6 (7 bước = 21 sao)
        steps.Add(new StepGoal(6, "may_mocktail_1",  1, "Xây Máy pha Mocktail"));
        steps.Add(new StepGoal(6, "ban_bar_1",       1, "Xây Bàn Bar #1"));
        steps.Add(new StepGoal(6, "ban_bar_2",       1, "Xây Bàn Bar #2"));
        steps.Add(new StepGoal(6, "ban_bar_3",       1, "Xây Bàn Bar #3"));
        steps.Add(new StepGoal(6, "may_kem_1",       3, "Nâng Máy làm Kem lên Lv3 (Max)"));
        steps.Add(new StepGoal(6, "ban_tiec_1",      2, "Nâng Bàn tiệc #1 lên Lv2"));
        steps.Add(new StepGoal(6, "may_mocktail_1",  2, "Nâng Máy pha Mocktail lên Lv2"));

        // LEVEL 7 (7 bước = 21 sao)
        steps.Add(new StepGoal(7, "ban_bar_4",       1, "Xây Bàn Bar #4"));
        steps.Add(new StepGoal(7, "ban_bar_5",       1, "Xây Bàn Bar #5"));
        steps.Add(new StepGoal(7, "ban_bar_6",       1, "Xây Bàn Bar #6"));
        steps.Add(new StepGoal(7, "ban_bar_7",       1, "Xây Bàn Bar #7"));
        steps.Add(new StepGoal(7, "ban_tiec_2",      1, "Xây Bàn tiệc #2"));
        steps.Add(new StepGoal(7, "ban_tiec_3",      1, "Xây Bàn tiệc #3"));
        steps.Add(new StepGoal(7, "may_bbq_2",       3, "Nâng Máy nướng BBQ #2 lên Lv3 (Max)"));

        // LEVEL 8 (8 bước = 24 sao)
        steps.Add(new StepGoal(8, "van_luot_song",   1, "Xây Quầy cho thuê Ván lướt sóng"));
        steps.Add(new StepGoal(8, "ban_bar_1",       2, "Nâng Bàn Bar #1 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_2",       2, "Nâng Bàn Bar #2 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_3",       2, "Nâng Bàn Bar #3 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_4",       2, "Nâng Bàn Bar #4 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_5",       2, "Nâng Bàn Bar #5 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_6",       2, "Nâng Bàn Bar #6 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_bar_7",       2, "Nâng Bàn Bar #7 lên Lv2"));

        // LEVEL 9 (7 bước = 21 sao)
        steps.Add(new StepGoal(9, "may_mocktail_1",  3, "Nâng Máy pha Mocktail lên Lv3 (Max)"));
        steps.Add(new StepGoal(9, "ban_bar_1",       3, "Nâng Bàn Bar #1 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_bar_2",       3, "Nâng Bàn Bar #2 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_bar_3",       3, "Nâng Bàn Bar #3 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_bar_4",       3, "Nâng Bàn Bar #4 lên Lv3"));
        steps.Add(new StepGoal(9, "ban_tiec_2",      2, "Nâng Bàn tiệc #2 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_tiec_3",      2, "Nâng Bàn tiệc #3 lên Lv2"));

        // LEVEL 10 (6 bước = 18 sao)
        steps.Add(new StepGoal(10, "ban_bar_5",      3, "Nâng Bàn Bar #5 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_bar_6",      3, "Nâng Bàn Bar #6 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_bar_7",      3, "Nâng Bàn Bar #7 lên Lv3"));
        steps.Add(new StepGoal(10, "ban_tiec_1",     3, "Nâng Bàn tiệc #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tiec_2",     3, "Nâng Bàn tiệc #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tiec_3",     3, "Nâng Bàn tiệc #3 lên Lv3 (Max)"));

        RecalculateLevelStars();
    }

    /// <summary>
    /// Tiến độ Theme 3 (Rạp Phim): 10 Level khớp bảng thiết kế Rạp Phim (scene Theme3_Cinema).
    /// </summary>
    private void BuildTheme3Steps()
    {
        steps.Clear();

        // LEVEL 1 (4 bước = 12 sao)
        steps.Add(new StepGoal(1, "quay_thanh_toan", 1, "Xây Quầy Thanh Toán"));
        steps.Add(new StepGoal(1, "may_popcorn_1",   1, "Xây Máy làm Bắp rang #1"));
        steps.Add(new StepGoal(1, "ban_dung_1",      1, "Xây Bàn đứng #1"));
        steps.Add(new StepGoal(1, "ban_dung_2",      1, "Xây Bàn đứng #2"));

        // LEVEL 2 (6 bước = 18 sao)
        steps.Add(new StepGoal(2, "may_hotdog_1",    1, "Xây Máy làm Hotdog"));
        steps.Add(new StepGoal(2, "ban_2_1",         1, "Xây Bàn 2 #1"));
        steps.Add(new StepGoal(2, "ban_2_2",         1, "Xây Bàn 2 #2"));
        steps.Add(new StepGoal(2, "ban_dung_1",      2, "Nâng Bàn đứng #1 lên Lv2"));
        steps.Add(new StepGoal(2, "ban_dung_3",      1, "Xây Bàn đứng #3"));
        steps.Add(new StepGoal(2, "may_popcorn_1",   2, "Nâng Máy Bắp rang #1 lên Lv2"));

        // LEVEL 3 (8 bước = 24 sao)
        steps.Add(new StepGoal(3, "phong_upgrade",   1, "Xây Phòng Upgrade"));
        steps.Add(new StepGoal(3, "sofa_1",          1, "Xây Ghế Sofa đôi #1"));
        steps.Add(new StepGoal(3, "ban_dung_2",      2, "Nâng Bàn đứng #2 lên Lv2"));
        steps.Add(new StepGoal(3, "ban_dung_3",      2, "Nâng Bàn đứng #3 lên Lv2"));
        steps.Add(new StepGoal(3, "ban_dung_1",      3, "Nâng Bàn đứng #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(3, "ban_dung_2",      3, "Nâng Bàn đứng #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(3, "ban_dung_3",      3, "Nâng Bàn đứng #3 lên Lv3 (Max)"));
        steps.Add(new StepGoal(3, "may_hotdog_1",    2, "Nâng Máy Hotdog lên Lv2"));

        // LEVEL 4 (5 bước = 15 sao)
        steps.Add(new StepGoal(4, "quay_ve",         1, "Xây Quầy Vé / Snack (Take-Away)"));
        steps.Add(new StepGoal(4, "ban_2_3",         1, "Xây Bàn 2 #3"));
        steps.Add(new StepGoal(4, "ban_2_1",         2, "Nâng Bàn 2 #1 lên Lv2"));
        steps.Add(new StepGoal(4, "sofa_1",          2, "Nâng Ghế Sofa đôi #1 lên Lv2"));
        steps.Add(new StepGoal(4, "may_popcorn_1",   3, "Nâng Máy Bắp rang #1 lên Lv3 (Max)"));

        // LEVEL 5 (7 bước = 21 sao)
        steps.Add(new StepGoal(5, "phong_hr",        1, "Xây Phòng HR"));
        steps.Add(new StepGoal(5, "may_popcorn_2",   1, "Xây Máy làm Bắp rang #2"));
        steps.Add(new StepGoal(5, "ban_2_2",         2, "Nâng Bàn 2 #2 lên Lv2"));
        steps.Add(new StepGoal(5, "ban_2_3",         2, "Nâng Bàn 2 #3 lên Lv2"));
        steps.Add(new StepGoal(5, "ban_2_1",         3, "Nâng Bàn 2 #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "ban_2_2",         3, "Nâng Bàn 2 #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(5, "sofa_2",          1, "Xây Ghế Sofa đôi #2"));

        // LEVEL 6 (7 bước = 21 sao)
        steps.Add(new StepGoal(6, "may_cola_1",      1, "Xây Máy rót Nước ngọt"));
        steps.Add(new StepGoal(6, "ban_tron_1",      1, "Xây Bàn tròn #1"));
        steps.Add(new StepGoal(6, "ban_tron_2",      1, "Xây Bàn tròn #2"));
        steps.Add(new StepGoal(6, "ban_tron_3",      1, "Xây Bàn tròn #3"));
        steps.Add(new StepGoal(6, "sofa_3",          1, "Xây Ghế Sofa đôi #3"));
        steps.Add(new StepGoal(6, "may_hotdog_1",    3, "Nâng Máy Hotdog lên Lv3 (Max)"));
        steps.Add(new StepGoal(6, "ban_2_3",         3, "Nâng Bàn 2 #3 lên Lv3 (Max)"));

        // LEVEL 7 (7 bước = 21 sao)
        steps.Add(new StepGoal(7, "ban_tron_4",      1, "Xây Bàn tròn #4"));
        steps.Add(new StepGoal(7, "ban_tron_5",      1, "Xây Bàn tròn #5"));
        steps.Add(new StepGoal(7, "ban_tron_6",      1, "Xây Bàn tròn #6"));
        steps.Add(new StepGoal(7, "ban_tron_7",      1, "Xây Bàn tròn #7"));
        steps.Add(new StepGoal(7, "may_popcorn_2",   2, "Nâng Máy Bắp rang #2 lên Lv2"));
        steps.Add(new StepGoal(7, "sofa_1",          3, "Nâng Ghế Sofa đôi #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(7, "may_popcorn_2",   3, "Nâng Máy Bắp rang #2 lên Lv3 (Max)"));

        // LEVEL 8 (5 bước = 15 sao)
        steps.Add(new StepGoal(8, "khu_gap_thu",     1, "Xây Khu Máy Gắp Thú (Arcade)"));
        steps.Add(new StepGoal(8, "ban_tron_1",      2, "Nâng Bàn tròn #1 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_tron_2",      2, "Nâng Bàn tròn #2 lên Lv2"));
        steps.Add(new StepGoal(8, "ban_tron_3",      2, "Nâng Bàn tròn #3 lên Lv2"));
        steps.Add(new StepGoal(8, "may_cola_1",      2, "Nâng Máy Nước ngọt lên Lv2"));

        // LEVEL 9 (9 bước = 27 sao)
        steps.Add(new StepGoal(9, "ban_tron_4",      2, "Nâng Bàn tròn #4 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_tron_5",      2, "Nâng Bàn tròn #5 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_tron_6",      2, "Nâng Bàn tròn #6 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_tron_7",      2, "Nâng Bàn tròn #7 lên Lv2"));
        steps.Add(new StepGoal(9, "sofa_2",          2, "Nâng Ghế Sofa đôi #2 lên Lv2"));
        steps.Add(new StepGoal(9, "sofa_3",          2, "Nâng Ghế Sofa đôi #3 lên Lv2"));
        steps.Add(new StepGoal(9, "ban_tron_1",      3, "Nâng Bàn tròn #1 lên Lv3 (Max)"));
        steps.Add(new StepGoal(9, "ban_tron_2",      3, "Nâng Bàn tròn #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(9, "ban_tron_3",      3, "Nâng Bàn tròn #3 lên Lv3 (Max)"));

        // LEVEL 10 (7 bước = 21 sao)
        steps.Add(new StepGoal(10, "may_cola_1",     3, "Nâng Máy Nước ngọt lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "sofa_2",         3, "Nâng Ghế Sofa đôi #2 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "sofa_3",         3, "Nâng Ghế Sofa đôi #3 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tron_4",     3, "Nâng Bàn tròn #4 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tron_5",     3, "Nâng Bàn tròn #5 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tron_6",     3, "Nâng Bàn tròn #6 lên Lv3 (Max)"));
        steps.Add(new StepGoal(10, "ban_tron_7",     3, "Nâng Bàn tròn #7 lên Lv3 (Max)"));

        RecalculateLevelStars();
    }

    private void RecalculateLevelStars()
    {
        levelTotalStars.Clear();
        for (int i = 0; i < steps.Count; i++)
        {
            int lv = steps[i].levelNumber;
            if (!levelTotalStars.ContainsKey(lv)) levelTotalStars[lv] = 0;
            levelTotalStars[lv] += steps[i].starReward;
        }
    }
}
