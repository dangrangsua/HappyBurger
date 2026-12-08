using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Điều khiển toàn bộ 14 màn hình UI (Home, HUD, Upgrade, HR, Settings + Save/Load, Shop,
/// Offline Reward, Branch Map, Win, Lose, Unlock, Introduction, Mechanic, Booster).
/// Hỗ trợ phím tắt F1-F6 để mở nhanh các Popup / Win / Lose khi test hoặc demo đồ án.
/// </summary>
public class HappyBurgerUIController : MonoBehaviour
{
    public static HappyBurgerUIController Instance;

    [Header("Tùy chọn khởi động & Demo")]
    [Tooltip("Bật nếu muốn hiện màn Main Menu phủ lên khi bắt đầu Scene")]
    public bool showMainMenuOnStart = false;
    [Tooltip("Tự động hiện Main Menu 1 lần đầu khi mở game ở Theme 1_v2")]
    public bool autoShowMainMenuInTheme1 = true;
    [Tooltip("Bật phím tắt F1: Intro | F2: Mechanic | F3: Unlock Coffee | F4: Booster | F5: Win | F6: Unlock Burger | F7: Level Up")]
    public bool enableShowcaseHotkeys = true;

    [Header("01 - Main Menu")]
    public GameObject mainMenuPanel;
    public RectTransform mainMenuRaysRect;
    public RectTransform mainMenuEmblemRect;
    public Button mainPlayButton;
    public Button mainBranchesButton;
    public Button mainShopButton;
    public Button mainDailyButton;
    public Button mainSettingsButton;

    [Header("02 - HUD Quick Buttons")]
    public Button hudSettingsButton;
    public Button hudShopButton;
    public Button hudBranchesButton;
    public Button hudDailyButton;
    public Button hudMissionButton;
    public Button hudBoosterButton;
    public Button hudGuideButton;
    public Button hudProgressBarButton;
    public Button settingsCloseButton;
    public GameObject giftNotificationBadge;
    public GameObject missionNotificationBadge;
    public TextMeshProUGUI gemCountText;

    [Header("05 - System UI (Save / Load trong Settings)")]
    public Button settingsSaveButton;
    public Button settingsLoadButton;
    public TextMeshProUGUI settingsSaveStatusText;

    [Header("06 - Shop Popup")]
    public GameObject shopPanel;
    public Button shopCloseButton;
    public Button shopStarterPackButton;
    public Button shopCashPackButton;
    public Button shopGemsPackButton;
    public Button shopRemoveAdsButton;
    public Button shopChefHatButton;

    [Header("07 - Offline Reward Popup (Pop-up #1)")]
    public GameObject offlineRewardPanel;
    public Button offlineCloseButton;
    public Button offlineClaimButton;
    public Button offlineClaimX2Button;
    public TextMeshProUGUI offlineAmountText;
    public int offlineBaseReward = 2480;

    [Header("08 - Branch Map Popup (Level Selection)")]
    public GameObject branchMapPanel;
    public Button branchCloseButton;
    public TextMeshProUGUI branchStatusText;
    public Button[] branchActionButtons;
    public TextMeshProUGUI[] branchActionLabels;
    public TextMeshProUGUI[] branchCardStatusTexts;
    public Sprite btnGreenSprite;
    public Sprite btnOrangeSprite;
    public Sprite btnGraySprite;

    [Header("09 - Win / Branch Complete")]
    public GameObject winPanel;
    public Button winCloseButton;
    public Button winReplayButton;
    public Button winNextBranchButton;
    public TextMeshProUGUI winSummaryText;

    [Header("10 - Unlock Burger Machine")]
    public GameObject unlockBurgerPanel;
    public Button unlockBurgerCloseButton;
    public Button unlockBurgerStartButton;

    [Header("15 - Level Up Popup (Tự hiện mỗi khi lên Level)")]
    public GameObject levelUpPanel;
    public Button levelUpCloseButton;
    public Button levelUpClaimButton;
    public TextMeshProUGUI levelUpTitleText;
    public TextMeshProUGUI levelUpBonusText;

    [Header("VFX Ăn mừng (Level Up / Win)")]
    public GameObject celebrateVfxPrefab;

    [Header("16 - Daily Mission Popup")]
    public GameObject dailyMissionPanel;
    public Button dailyMissionCloseButton;
    public TextMeshProUGUI[] missionProgressTexts;
    public Image[] missionProgressFills;
    public Button[] missionClaimButtons;
    public TextMeshProUGUI[] missionClaimLabels;

    [Header("17 - Level Rewards Popup (10 Levels)")]
    public GameObject levelRewardsPanel;
    public Button levelRewardsCloseButton;
    public Button[] levelRewardButtons;
    public TextMeshProUGUI[] levelRewardLabels;
    public TextMeshProUGUI[] levelRewardStatusTexts;

    [Header("11 - Unlock Popup (Pop-up #2)")]
    public GameObject unlockPanel;
    public Button unlockCloseButton;
    public Button unlockAwesomeButton;
    public TextMeshProUGUI unlockTitleText;
    public TextMeshProUGUI unlockDescText;
    public Image unlockIconImage;
    public Sprite[] unlockFoodSprites; // Indexed by FoodType (0=Burger..7=Cola)

    [Header("12 - Introduction Popup (Pop-up #3)")]
    public GameObject introPanel;
    public Button introCloseButton;
    public Button introStartButton;

    [Header("13 - Mechanic Popup (Pop-up #4)")]
    public GameObject mechanicPanel;
    public Button mechanicCloseButton;
    public Button mechanicGotItButton;

    [Header("14 - Booster Popup (Pop-up #5)")]
    public GameObject boosterPanel;
    public Button boosterCloseButton;
    public Button boosterSpeedButton;
    public Button boosterCashButton;
    public TextMeshProUGUI boosterStatusText;

    private bool offlineClaimed = false;
    private int currentOfflineReward = 250;
    private float nextGiftReadyTime = 0f;
    private bool speedBoostActive = false;
    private int pendingLevelUpBonus = 0;
    private static bool hasShownMainMenuThisSession = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionFlags()
    {
        hasShownMainMenuThisSession = false;
    }

    private const string LAST_SEEN_KEY = "HB_LAST_SEEN_UTC";
    private const string SHOP_STARTER_KEY = "HB_SHOP_STARTER_OWNED";
    private const string SHOP_NOADS_KEY = "HB_SHOP_NOADS_OWNED";
    private const string SHOP_CHEFHAT_KEY = "HB_SHOP_CHEFHAT_OWNED";

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        DailyMissionManager.OnMissionsChanged += RefreshDailyMissionsUI;
    }

    private void OnDisable()
    {
        DailyMissionManager.OnMissionsChanged -= RefreshDailyMissionsUI;
    }

    private void Start()
    {
        // Main Menu
        if (mainPlayButton != null) mainPlayButton.onClick.AddListener(CloseMainMenu);
        if (mainBranchesButton != null) mainBranchesButton.onClick.AddListener(OpenBranchMap);
        if (mainShopButton != null) mainShopButton.onClick.AddListener(OpenShop);
        if (mainDailyButton != null) mainDailyButton.onClick.AddListener(OpenOfflineReward);
        if (mainSettingsButton != null) mainSettingsButton.onClick.AddListener(OpenSettings);

        // HUD Quick Buttons
        if (hudSettingsButton != null) hudSettingsButton.onClick.AddListener(OpenSettings);
        if (hudShopButton != null) hudShopButton.onClick.AddListener(OpenShop);
        if (hudBranchesButton != null) hudBranchesButton.onClick.AddListener(OpenBranchMap);
        if (hudDailyButton != null) hudDailyButton.onClick.AddListener(OpenOfflineReward);
        if (hudMissionButton != null) hudMissionButton.onClick.AddListener(OpenDailyMissions);
        if (hudBoosterButton != null) hudBoosterButton.onClick.AddListener(OpenBooster);
        if (hudGuideButton != null) hudGuideButton.onClick.AddListener(OpenIntroduction);
        if (hudProgressBarButton != null) hudProgressBarButton.onClick.AddListener(OpenLevelRewards);

        // Daily Mission Popup
        if (dailyMissionCloseButton != null) dailyMissionCloseButton.onClick.AddListener(CloseAllPopups);
        if (missionClaimButtons != null)
        {
            for (int i = 0; i < missionClaimButtons.Length; i++)
            {
                int idx = i;
                if (missionClaimButtons[i] != null)
                    missionClaimButtons[i].onClick.AddListener(() => OnClaimMissionClicked(idx));
            }
        }

        // Level Rewards Popup (10 Levels)
        if (levelRewardsCloseButton != null) levelRewardsCloseButton.onClick.AddListener(CloseAllPopups);
        if (levelRewardButtons != null)
        {
            for (int i = 0; i < levelRewardButtons.Length; i++)
            {
                int lv = i + 1;
                if (levelRewardButtons[i] != null)
                    levelRewardButtons[i].onClick.AddListener(() => OnClaimLevelRewardClicked(lv));
            }
        }

        if (settingsCloseButton != null)
        {
            settingsCloseButton.onClick.AddListener(() =>
            {
                SettingsManager sm = FindFirstObjectByType<SettingsManager>();
                if (sm != null) sm.ResumeGame();
            });
        }

        // System UI Save / Load
        if (settingsSaveButton != null) settingsSaveButton.onClick.AddListener(OnSaveGameClicked);
        if (settingsLoadButton != null) settingsLoadButton.onClick.AddListener(OnLoadGameClicked);

        // Shop
        if (shopCloseButton != null) shopCloseButton.onClick.AddListener(CloseAllPopups);
        if (shopStarterPackButton != null) shopStarterPackButton.onClick.AddListener(OnBuyStarterPack);
        if (shopCashPackButton != null) shopCashPackButton.onClick.AddListener(() => GrantShopCash(5000));
        if (shopGemsPackButton != null) shopGemsPackButton.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBuySound();
            AddGems(250);
        });
        if (shopRemoveAdsButton != null) shopRemoveAdsButton.onClick.AddListener(OnBuyRemoveAds);
        if (shopChefHatButton != null) shopChefHatButton.onClick.AddListener(OnBuyChefHat);

        // Offline Reward
        if (offlineCloseButton != null) offlineCloseButton.onClick.AddListener(CloseAllPopups);
        if (offlineClaimButton != null) offlineClaimButton.onClick.AddListener(() => ClaimOfflineReward(1));
        if (offlineClaimX2Button != null) offlineClaimX2Button.onClick.AddListener(() => ClaimOfflineReward(2));

        // Branch Map
        if (branchCloseButton != null) branchCloseButton.onClick.AddListener(CloseAllPopups);
        if (branchActionButtons != null)
        {
            for (int i = 0; i < branchActionButtons.Length; i++)
            {
                int themeIdx = i + 1;
                if (branchActionButtons[i] != null)
                    branchActionButtons[i].onClick.AddListener(() => OnBranchButtonClicked(themeIdx));
            }
        }

        // Win & Unlock Burger Machine & Level Up
        if (winCloseButton != null) winCloseButton.onClick.AddListener(CloseAllPopups);
        if (winReplayButton != null) winReplayButton.onClick.AddListener(ReloadCurrentScene);
        if (winNextBranchButton != null) winNextBranchButton.onClick.AddListener(GoToNextBranch);

        if (unlockBurgerCloseButton != null) unlockBurgerCloseButton.onClick.AddListener(CloseAllPopups);
        if (unlockBurgerStartButton != null) unlockBurgerStartButton.onClick.AddListener(CloseAllPopups);

        if (levelUpCloseButton != null) levelUpCloseButton.onClick.AddListener(ClaimLevelUpBonus);
        if (levelUpClaimButton != null) levelUpClaimButton.onClick.AddListener(ClaimLevelUpBonus);

        // 4 Extra Popups (Unlock, Intro, Mechanic, Booster)
        if (unlockCloseButton != null) unlockCloseButton.onClick.AddListener(CloseAllPopups);
        if (unlockAwesomeButton != null) unlockAwesomeButton.onClick.AddListener(CloseAllPopups);

        if (introCloseButton != null) introCloseButton.onClick.AddListener(CloseAllPopups);
        if (introStartButton != null) introStartButton.onClick.AddListener(OpenMechanic);

        if (mechanicCloseButton != null) mechanicCloseButton.onClick.AddListener(CloseAllPopups);
        if (mechanicGotItButton != null) mechanicGotItButton.onClick.AddListener(CloseAllPopups);

        if (boosterCloseButton != null) boosterCloseButton.onClick.AddListener(CloseAllPopups);
        if (boosterSpeedButton != null) boosterSpeedButton.onClick.AddListener(ActivateSpeedBoost);
        if (boosterCashButton != null) boosterCashButton.onClick.AddListener(ActivateCashBoost);

        // Initial states
        bool isTheme1Scene = string.Equals(SceneManager.GetActiveScene().name, "Theme 1_v2", System.StringComparison.OrdinalIgnoreCase);
        bool shouldShowMainMenu = showMainMenuOnStart || (autoShowMainMenuInTheme1 && isTheme1Scene && !hasShownMainMenuThisSession);
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(shouldShowMainMenu);
            if (shouldShowMainMenu) hasShownMainMenuThisSession = true;
        }
        HideAllOverlayPopups();

        // Compute dynamic offline/welcome gift amount based on time away + current level
        GenerateDynamicOfflineReward();

        RefreshBranchMapUI();
        RefreshDailyMissionsUI();
        RefreshLevelRewardsUI();
        RefreshGemUI();
        RefreshShopUI();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveLastSeenTimestamp();
    }

    private void OnApplicationQuit()
    {
        SaveLastSeenTimestamp();
    }

    private void SaveLastSeenTimestamp()
    {
        PlayerPrefs.SetString(LAST_SEEN_KEY, System.DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.Save();
    }

    private void Update()
    {
        // Animate Main Menu sunburst rays (rotating + pulsing outward) & burger emblem
        if (mainMenuPanel != null && mainMenuPanel.activeInHierarchy)
        {
            float t = Time.unscaledTime;
            if (mainMenuRaysRect != null)
            {
                mainMenuRaysRect.Rotate(0f, 0f, -14f * Time.unscaledDeltaTime);
                float pulse = 1.0f + 0.09f * Mathf.Sin(t * 2.2f);
                mainMenuRaysRect.localScale = new Vector3(pulse, pulse, 1f);
            }
            if (mainMenuEmblemRect != null)
            {
                float bScale = 1.0f + 0.045f * Mathf.Sin(t * 2.6f);
                mainMenuEmblemRect.localScale = new Vector3(bScale, bScale, 1f);
            }
        }

        // Refresh Gift availability after cooldown (60s in-game)
        if (offlineClaimed && Time.unscaledTime >= nextGiftReadyTime)
        {
            GenerateDynamicOfflineReward();
        }

        if (!enableShowcaseHotkeys) return;
        if (Input.GetKeyDown(KeyCode.F1)) OpenIntroduction();
        else if (Input.GetKeyDown(KeyCode.F2)) OpenMechanic();
        else if (Input.GetKeyDown(KeyCode.F3)) ShowUnlockPopup("COFFEE MACHINE #1", "Serve fresh coffee to earn +$15 per cup!");
        else if (Input.GetKeyDown(KeyCode.F4)) OpenBooster();
        else if (Input.GetKeyDown(KeyCode.F5)) OpenWinScreen();
        else if (Input.GetKeyDown(KeyCode.F6)) OpenUnlockBurgerMachine();
        else if (Input.GetKeyDown(KeyCode.F7)) ShowLevelUpPopup(2);
    }

    // --- PUBLIC NAVIGATION ---
    public void OpenMainMenu()
    {
        PlayClick();
        HideAllOverlayPopups();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        Time.timeScale = 1f;
    }

    public void CloseMainMenu()
    {
        PlayClick();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void OpenSettings()
    {
        PlayClick();
        HideAllOverlayPopups(includeSettings: false);
        SettingsManager sm = FindFirstObjectByType<SettingsManager>();
        if (sm != null)
        {
            sm.ToggleSettingsPanel();
            if (sm.settingsPanel != null && sm.settingsPanel.activeSelf)
                sm.settingsPanel.transform.SetAsLastSibling();
        }
    }

    public void OpenShop()
    {
        RefreshShopUI();
        ShowSinglePopup(shopPanel);
    }

    public void OpenOfflineReward()
    {
        RefreshOfflineRewardUI();
        ShowSinglePopup(offlineRewardPanel);
    }
    public void OpenIntroduction() => ShowSinglePopup(introPanel);
    public void OpenMechanic() => ShowSinglePopup(mechanicPanel);
    public void OpenBooster() => ShowSinglePopup(boosterPanel);
    public void OpenUnlockBurgerMachine()
    {
        ShowSinglePopup(unlockBurgerPanel, pauseGame: false);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayAchievementCompleteSound();
    }

    public void OpenDailyMissions()
    {
        RefreshDailyMissionsUI();
        ShowSinglePopup(dailyMissionPanel);
    }

    public void OpenLevelRewards()
    {
        RefreshLevelRewardsUI();
        ShowSinglePopup(levelRewardsPanel);
    }

    public void ShowLevelUpPopup(int newLevel)
    {
        pendingLevelUpBonus += Mathf.Max(1, newLevel) * 100;
        if (levelUpTitleText != null) levelUpTitleText.text = $"LEVEL {newLevel} REACHED!";
        if (levelUpBonusText != null) levelUpBonusText.text = $"LEVEL BONUS: +$ {pendingLevelUpBonus:N0}";
        ShowSinglePopup(levelUpPanel, pauseGame: false);
        SpawnCelebrateVfx();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayAchievementCompleteSound();
    }

    private void ClaimLevelUpBonus()
    {
        if (pendingLevelUpBonus > 0 && MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(pendingLevelUpBonus);
            pendingLevelUpBonus = 0;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClaimRewardSound();
        }
        CloseAllPopups();
    }

    public void OpenWinScreen()
    {
        if (winSummaryText != null)
        {
            int money = MoneyManager.Instance != null ? MoneyManager.Instance.totalMoney : 0;
            winSummaryText.text = $"TOTAL CASH EARNED: $ {money:N0}";
        }
        ShowSinglePopup(winPanel);
        SpawnCelebrateVfx();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayAchievementCompleteSound();
    }

    private void SpawnCelebrateVfx()
    {
        // Pháo giấy UI bắn bung ngay trên cùng của UICanvas (không bao giờ bị Popup che)
        UIConfettiBurst.Spawn(transform, 78);

        if (celebrateVfxPrefab == null) return;
        Vector3 spawnPos = Vector3.zero;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            spawnPos = player.transform.position + Vector3.up * 1.3f;
        else if (Camera.main != null)
            spawnPos = Camera.main.transform.position + Camera.main.transform.forward * 6f;

        GameObject vfx = Instantiate(celebrateVfxPrefab, spawnPos, Quaternion.identity);
        Destroy(vfx, 2.5f);
    }

    public void ShowUnlockPopup(string itemName, string description, FoodType foodType = FoodType.Coffee)
    {
        if (unlockTitleText != null) unlockTitleText.text = itemName;
        if (unlockDescText != null) unlockDescText.text = description;
        int idx = (int)foodType;
        if (unlockIconImage != null && unlockFoodSprites != null && idx >= 0 && idx < unlockFoodSprites.Length && unlockFoodSprites[idx] != null)
        {
            unlockIconImage.sprite = unlockFoodSprites[idx];
        }
        ShowSinglePopup(unlockPanel, pauseGame: false);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayAchievementCompleteSound();
    }

    public void OpenBranchMap()
    {
        RefreshBranchMapUI();
        ShowSinglePopup(branchMapPanel);
    }

    public bool HasAnyOverlayPopupOpen()
    {
        return (shopPanel != null && shopPanel.activeSelf)
            || (offlineRewardPanel != null && offlineRewardPanel.activeSelf)
            || (branchMapPanel != null && branchMapPanel.activeSelf)
            || (winPanel != null && winPanel.activeSelf)
            || (unlockBurgerPanel != null && unlockBurgerPanel.activeSelf)
            || (levelUpPanel != null && levelUpPanel.activeSelf)
            || (unlockPanel != null && unlockPanel.activeSelf)
            || (introPanel != null && introPanel.activeSelf)
            || (mechanicPanel != null && mechanicPanel.activeSelf)
            || (boosterPanel != null && boosterPanel.activeSelf)
            || (dailyMissionPanel != null && dailyMissionPanel.activeSelf)
            || (levelRewardsPanel != null && levelRewardsPanel.activeSelf);
    }

    public void CloseAllPopups()
    {
        PlayClick();
        HideAllOverlayPopups();
        Time.timeScale = 1f;
    }

    private void ShowSinglePopup(GameObject target, bool pauseGame = false)
    {
        PlayClick();
        HideAllOverlayPopups();
        if (target != null)
        {
            target.transform.SetAsLastSibling();
            target.SetActive(true);
            Time.timeScale = pauseGame ? 0f : 1f;
        }
    }

    private void HideAllOverlayPopups(bool includeSettings = true)
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (offlineRewardPanel != null) offlineRewardPanel.SetActive(false);
        if (branchMapPanel != null) branchMapPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (unlockBurgerPanel != null) unlockBurgerPanel.SetActive(false);
        if (levelUpPanel != null) levelUpPanel.SetActive(false);
        if (unlockPanel != null) unlockPanel.SetActive(false);
        if (introPanel != null) introPanel.SetActive(false);
        if (mechanicPanel != null) mechanicPanel.SetActive(false);
        if (boosterPanel != null) boosterPanel.SetActive(false);
        if (dailyMissionPanel != null) dailyMissionPanel.SetActive(false);
        if (levelRewardsPanel != null) levelRewardsPanel.SetActive(false);

        if (includeSettings)
        {
            SettingsManager sm = FindFirstObjectByType<SettingsManager>();
            if (sm != null && sm.settingsPanel != null && sm.settingsPanel.activeSelf)
            {
                sm.settingsPanel.SetActive(false);
            }
        }
    }

    // --- SYSTEM UI SAVE / LOAD ---
    private void OnSaveGameClicked()
    {
        PlayClick();
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SaveGame();
            if (settingsSaveStatusText != null)
                settingsSaveStatusText.text = $"Saved at {System.DateTime.Now:HH:mm:ss}";
        }
        else if (settingsSaveStatusText != null)
        {
            settingsSaveStatusText.text = "SaveManager not found in scene";
        }
    }

    private void OnLoadGameClicked()
    {
        PlayClick();
        if (settingsSaveStatusText != null)
            settingsSaveStatusText.text = "Loading saved progress...";
        Time.timeScale = 1f;
        LoadingScreenManager.LoadScene(SceneManager.GetActiveScene().name, "SAVED PROGRESS");
    }

    // --- BOOSTERS & REWARDS ---
    private void ActivateSpeedBoost()
    {
        PlayClick();
        if (!speedBoostActive)
        {
            StartCoroutine(SpeedBoostRoutine(30f, 1.5f));
        }
        CloseAllPopups();
    }

    private IEnumerator SpeedBoostRoutine(float duration, float mult)
    {
        speedBoostActive = true;
        if (boosterSpeedButton != null)
        {
            boosterSpeedButton.interactable = false;
            var lbl = boosterSpeedButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "ACTIVE";
        }
        if (boosterStatusText != null)
            boosterStatusText.text = $"{mult:0.#}X MOVE SPEED ACTIVE ({duration:0}s)!";

        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) pm.speedMultiplier = mult;

        yield return new WaitForSeconds(duration);

        if (pm != null) pm.speedMultiplier = 1f;

        speedBoostActive = false;
        if (boosterSpeedButton != null)
        {
            boosterSpeedButton.interactable = true;
            var lbl = boosterSpeedButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "ACTIVATE";
        }
        if (boosterStatusText != null)
            boosterStatusText.text = "Activate temporary power-ups to grow faster!";
    }

    private void ActivateCashBoost()
    {
        PlayClick();
        if (MoneyManager.Instance != null) MoneyManager.Instance.AddMoney(500);
        if (boosterStatusText != null)
            boosterStatusText.text = "CASH BOOST ACTIVATED (+$500)!";
        CloseAllPopups();
    }

    // --- SHOP LOGIC ---
    private void OnBuyStarterPack()
    {
        if (PlayerPrefs.GetInt(SHOP_STARTER_KEY, 0) == 1) return;
        PlayerPrefs.SetInt(SHOP_STARTER_KEY, 1);
        PlayerPrefs.Save();
        if (MoneyManager.Instance != null) MoneyManager.Instance.AddMoney(5000);
        AddGems(50);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBuySound();
        RefreshShopUI();
    }

    private void OnBuyRemoveAds()
    {
        if (PlayerPrefs.GetInt(SHOP_NOADS_KEY, 0) == 1) return;
        PlayerPrefs.SetInt(SHOP_NOADS_KEY, 1);
        PlayerPrefs.Save();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBuySound();
        RefreshShopUI();
    }

    private void OnBuyChefHat()
    {
        if (PlayerPrefs.GetInt(SHOP_CHEFHAT_KEY, 0) == 1) return;
        if (SpendGems(100))
        {
            PlayerPrefs.SetInt(SHOP_CHEFHAT_KEY, 1);
            PlayerPrefs.Save();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBuySound();
            RefreshShopUI();
        }
        else if (shopChefHatButton != null)
        {
            PlayClick();
            var lbl = shopChefHatButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "NEED 100";
        }
    }

    public void RefreshShopUI()
    {
        if (shopStarterPackButton != null && PlayerPrefs.GetInt(SHOP_STARTER_KEY, 0) == 1)
        {
            shopStarterPackButton.interactable = false;
            var img = shopStarterPackButton.GetComponent<Image>();
            if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
            var lbl = shopStarterPackButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "OWNED";
        }

        if (shopRemoveAdsButton != null && PlayerPrefs.GetInt(SHOP_NOADS_KEY, 0) == 1)
        {
            shopRemoveAdsButton.interactable = false;
            var img = shopRemoveAdsButton.GetComponent<Image>();
            if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
            var lbl = shopRemoveAdsButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "OWNED";
        }

        if (shopChefHatButton != null && PlayerPrefs.GetInt(SHOP_CHEFHAT_KEY, 0) == 1)
        {
            shopChefHatButton.interactable = false;
            var img = shopChefHatButton.GetComponent<Image>();
            if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
            var lbl = shopChefHatButton.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = "EQUIPPED";
        }
    }

    private void GrantShopCash(int amount)
    {
        if (MoneyManager.Instance != null) MoneyManager.Instance.AddMoney(amount);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBuySound();
    }

    // --- DYNAMIC OFFLINE / GIFT REWARD ---
    private void GenerateDynamicOfflineReward()
    {
        ProgressionManager pm = ProgressionManager.Instance != null ? ProgressionManager.Instance : FindFirstObjectByType<ProgressionManager>();
        int curLv = pm != null ? Mathf.Max(1, pm.CurrentLevel) : 1;

        double minutesAway = 0;
        string savedTicks = PlayerPrefs.GetString(LAST_SEEN_KEY, "");
        if (!string.IsNullOrEmpty(savedTicks) && long.TryParse(savedTicks, out long ticks))
        {
            System.TimeSpan diff = System.DateTime.UtcNow - new System.DateTime(ticks, System.DateTimeKind.Utc);
            minutesAway = System.Math.Max(0, diff.TotalMinutes);
        }

        int rawReward;
        if (minutesAway >= 1.0)
        {
            int perMin = 30 + curLv * 25;
            rawReward = Mathf.RoundToInt((float)(minutesAway * perMin)) + Random.Range(20, 120);
        }
        else
        {
            // Fresh session / short return gift scales with current level + random variety
            rawReward = Random.Range(120, 260) * curLv + Random.Range(10, 95);
        }

        // Round to clean multiple of 10 and clamp to sensible range
        currentOfflineReward = Mathf.Clamp((rawReward / 10) * 10, 100 * curLv, 5000);
        offlineClaimed = false;
        RefreshOfflineRewardUI();
    }

    public void RefreshOfflineRewardUI()
    {
        if (giftNotificationBadge != null)
            giftNotificationBadge.SetActive(!offlineClaimed);

        if (offlineAmountText != null)
            offlineAmountText.text = offlineClaimed ? "CLAIMED!" : "+$ " + currentOfflineReward.ToString("N0");

        if (offlineClaimButton != null)
            offlineClaimButton.interactable = !offlineClaimed;
        if (offlineClaimX2Button != null)
            offlineClaimX2Button.interactable = !offlineClaimed;
    }

    private void ClaimOfflineReward(int multiplier)
    {
        if (!offlineClaimed && MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(currentOfflineReward * multiplier);
            offlineClaimed = true;
            nextGiftReadyTime = Time.unscaledTime + 60f; // Next gift ready in 60s of play
            SaveLastSeenTimestamp();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClaimRewardSound();
            RefreshOfflineRewardUI();
        }
        CloseAllPopups();
    }

    private void ReloadCurrentScene()
    {
        PlayClick();
        Time.timeScale = 1f;
        LoadingScreenManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToNextBranch()
    {
        PlayClick();
        ProgressionManager pm = FindFirstObjectByType<ProgressionManager>();
        int nextTheme = (pm != null) ? Mathf.Min(3, pm.themeIndex + 1) : 2;
        if (ThemeManager.Instance != null)
        {
            ThemeManager.Instance.UnlockUpToTheme(nextTheme);
            ThemeManager.Instance.SwitchToTheme(nextTheme);
        }
    }

    private void OnBranchButtonClicked(int themeIndex)
    {
        PlayClick();
        if (ThemeManager.Instance != null)
        {
            ThemeManager.Instance.SwitchToTheme(themeIndex);
            RefreshBranchMapUI();
        }
    }

    public void RefreshBranchMapUI()
    {
        ThemeManager tm = ThemeManager.Instance != null ? ThemeManager.Instance : FindFirstObjectByType<ThemeManager>();
        if (tm == null || branchActionButtons == null) return;

        string activeScene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < branchActionButtons.Length && i < tm.themes.Length; i++)
        {
            var entry = tm.themes[i];
            bool isCurrent = string.Equals(activeScene, entry.sceneName, System.StringComparison.OrdinalIgnoreCase);
            bool isUnlocked = tm.IsThemeUnlocked(entry.themeIndex);

            Button btn = branchActionButtons[i];
            if (btn == null) continue;

            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI lbl = (branchActionLabels != null && i < branchActionLabels.Length) ? branchActionLabels[i] : null;
            TextMeshProUGUI statusTxt = (branchCardStatusTexts != null && i < branchCardStatusTexts.Length) ? branchCardStatusTexts[i] : null;

            if (isCurrent)
            {
                btn.interactable = true;
                if (img != null && btnGreenSprite != null) img.sprite = btnGreenSprite;
                if (lbl != null) lbl.text = "ACTIVE";
                if (statusTxt != null) statusTxt.text = "Current Branch";
            }
            else if (isUnlocked)
            {
                btn.interactable = true;
                if (img != null && btnOrangeSprite != null) img.sprite = btnOrangeSprite;
                if (lbl != null) lbl.text = "TRAVEL";
                if (statusTxt != null) statusTxt.text = "Unlocked!";
            }
            else
            {
                btn.interactable = false;
                if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
                if (lbl != null) lbl.text = "LOCKED";
                if (statusTxt != null) statusTxt.text = $"Complete Theme {entry.themeIndex - 1} Lv.10";
            }
        }
    }

    // --- DAILY MISSIONS & 10-LEVEL REWARDS ---
    private void OnClaimMissionClicked(int index)
    {
        if (DailyMissionManager.TryClaim(index))
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClaimRewardSound();
            RefreshDailyMissionsUI();
        }
    }

    public void RefreshDailyMissionsUI()
    {
        if (missionNotificationBadge != null)
            missionNotificationBadge.SetActive(DailyMissionManager.HasAnyClaimable());

        if (missionClaimButtons == null) return;

        int count = Mathf.Min(missionClaimButtons.Length, DailyMissionManager.Missions.Length);
        for (int i = 0; i < count; i++)
        {
            var m = DailyMissionManager.Missions[i];
            int prog = DailyMissionManager.GetProgress(i);
            bool claimed = DailyMissionManager.IsClaimed(i);
            bool canClaim = DailyMissionManager.CanClaim(i);

            if (missionProgressTexts != null && i < missionProgressTexts.Length && missionProgressTexts[i] != null)
            {
                missionProgressTexts[i].text = (i == 2)
                    ? $"${prog:N0} / ${m.target:N0}  (Reward: +${m.rewardCash})"
                    : $"{prog} / {m.target}  (Reward: +${m.rewardCash})";
            }

            if (missionProgressFills != null && i < missionProgressFills.Length && missionProgressFills[i] != null)
            {
                missionProgressFills[i].fillAmount = Mathf.Clamp01((float)prog / Mathf.Max(1, m.target));
            }

            Button btn = missionClaimButtons[i];
            if (btn == null) continue;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI lbl = (missionClaimLabels != null && i < missionClaimLabels.Length) ? missionClaimLabels[i] : null;

            if (claimed)
            {
                btn.interactable = false;
                if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
                if (lbl != null) lbl.text = "CLAIMED";
            }
            else if (canClaim)
            {
                btn.interactable = true;
                if (img != null && btnGreenSprite != null) img.sprite = btnGreenSprite;
                if (lbl != null) lbl.text = $"CLAIM";
            }
            else
            {
                btn.interactable = false;
                if (img != null && btnOrangeSprite != null) img.sprite = btnOrangeSprite;
                if (lbl != null) lbl.text = $"+${m.rewardCash}";
            }
        }
    }

    // --- GEM CURRENCY ---
    private const string GEM_KEY = "HB_TOTAL_GEMS";

    public int GetGems() => Mathf.Max(0, PlayerPrefs.GetInt(GEM_KEY, 0));

    public void AddGems(int amount)
    {
        if (amount <= 0) return;
        int next = GetGems() + amount;
        PlayerPrefs.SetInt(GEM_KEY, next);
        PlayerPrefs.Save();
        RefreshGemUI();
    }

    public bool SpendGems(int amount)
    {
        int cur = GetGems();
        if (amount <= 0 || cur < amount) return false;
        PlayerPrefs.SetInt(GEM_KEY, cur - amount);
        PlayerPrefs.Save();
        RefreshGemUI();
        return true;
    }

    public void RefreshGemUI()
    {
        if (gemCountText != null)
            gemCountText.text = GetGems().ToString("N0");
    }

    private string LevelRewardKey(int level)
    {
        int themeIdx = ProgressionManager.Instance != null ? ProgressionManager.Instance.themeIndex : 1;
        return $"HB_LVREWARD_T{themeIdx}_LV{level}";
    }

    private void OnClaimLevelRewardClicked(int level)
    {
        PlayClick();
        ProgressionManager pm = ProgressionManager.Instance != null ? ProgressionManager.Instance : FindFirstObjectByType<ProgressionManager>();
        int curLv = pm != null ? pm.CurrentLevel : 1;
        bool reached = curLv >= level || (pm != null && pm.IsAllDone);
        if (!reached) return;

        string key = LevelRewardKey(level);
        if (PlayerPrefs.GetInt(key, 0) == 1) return;

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();

        int rewardGems = level * 10;
        AddGems(rewardGems);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClaimRewardSound();

        RefreshLevelRewardsUI();
    }

    public void RefreshLevelRewardsUI()
    {
        if (levelRewardButtons == null) return;

        ProgressionManager pm = ProgressionManager.Instance != null ? ProgressionManager.Instance : FindFirstObjectByType<ProgressionManager>();
        int curLv = pm != null ? pm.CurrentLevel : 1;
        bool allDone = pm != null && pm.IsAllDone;

        for (int i = 0; i < levelRewardButtons.Length; i++)
        {
            int lv = i + 1;
            int rewardGems = lv * 10;
            bool reached = curLv >= lv || allDone;
            bool claimed = PlayerPrefs.GetInt(LevelRewardKey(lv), 0) == 1;

            Button btn = levelRewardButtons[i];
            if (btn == null) continue;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI lbl = (levelRewardLabels != null && i < levelRewardLabels.Length) ? levelRewardLabels[i] : null;
            TextMeshProUGUI status = (levelRewardStatusTexts != null && i < levelRewardStatusTexts.Length) ? levelRewardStatusTexts[i] : null;

            if (claimed)
            {
                btn.interactable = false;
                if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
                if (lbl != null) lbl.text = "CLAIMED";
                if (status != null) status.text = $"Reward: +{rewardGems} Gems (Claimed)";
            }
            else if (reached)
            {
                btn.interactable = true;
                if (img != null && btnGreenSprite != null) img.sprite = btnGreenSprite;
                if (lbl != null) lbl.text = "CLAIM";
                if (status != null) status.text = lv == 10 ? $"Reward: +{rewardGems} Gems + Next Branch!" : $"Reward: +{rewardGems} Gems (Ready!)";
            }
            else
            {
                btn.interactable = false;
                if (img != null && btnGraySprite != null) img.sprite = btnGraySprite;
                if (lbl != null) lbl.text = "LOCKED";
                if (status != null) status.text = lv == 10 ? $"Reward: +{rewardGems} Gems + Unlock Branch" : $"Reward: +{rewardGems} Gems";
            }
        }
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }
}
