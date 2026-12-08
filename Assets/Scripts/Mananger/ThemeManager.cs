using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý mở khóa và chuyển đổi giữa các Theme / Chi nhánh (Scene riêng cho mỗi Theme):
/// - Theme 1: Nhà Hàng Burger Cổ Điển (Theme 1_v2)
/// - Theme 2: Bãi Biển (Theme 2)
/// - Theme 3: Rạp Phim (Theme 3)
/// Tự động tạo nút "MAP" ở góc dưới-phải UICanvas + Bảng chọn Theme + Popup chúc mừng khi xong Lv10.
/// </summary>
public class ThemeManager : MonoBehaviour
{
    public static ThemeManager Instance;

    private const string UNLOCKED_THEME_KEY = "HB_UNLOCKED_THEME_INDEX";

    [Serializable]
    public struct ThemeEntry
    {
        public int themeIndex;
        public string displayName;
        public string subtitle;
        public string sceneName;
        public Color accentColor;
    }

    [Header("Chế độ Test nhanh")]
    [Tooltip("Bật để mở khóa sẵn tất cả các Theme trong bảng chọn Map (dùng khi test)")]
    public bool unlockAllThemesForTesting = false;

    [Header("Tự tạo nút Map & Bảng chọn Theme trên UICanvas")]
    public bool autoCreateMapUI = true;

    [Header("Danh sách Theme (Tên Scene phải trùng khớp trong Build Settings)")]
    public ThemeEntry[] themes = new ThemeEntry[]
    {
        new ThemeEntry
        {
            themeIndex = 1,
            displayName = "Theme 1: Nhà Hàng Burger",
            subtitle = "Burger, Cafe, Drive-Thru & Take-Away",
            sceneName = "Theme 1_v2",
            accentColor = new Color(0.90f, 0.45f, 0.16f, 1f)
        },
        new ThemeEntry
        {
            themeIndex = 2,
            displayName = "Theme 2: Bãi Biển",
            subtitle = "BBQ, Kem, Mocktail, Take-Away & Ván lướt",
            sceneName = "Theme 2",
            accentColor = new Color(0.14f, 0.65f, 0.85f, 1f)
        },
        new ThemeEntry
        {
            themeIndex = 3,
            displayName = "Theme 3: Rạp Phim",
            subtitle = "Bắp rang, Hotdog, Cola & Khu Gắp Thú",
            sceneName = "Theme 3",
            accentColor = new Color(0.62f, 0.24f, 0.78f, 1f)
        }
    };

    private GameObject selectorPanel;
    private GameObject completePopup;
    private Text statusMessageText;
    private Text completeBodyText;
    private Button completeNextBtn;
    private int pendingNextThemeIndex = 2;
    private Button[] themeButtons;
    private Text[] themeBtnLabels;
    private Font uiFont;

    public int UnlockedThemeIndex => Mathf.Max(1, PlayerPrefs.GetInt(UNLOCKED_THEME_KEY, 1));

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(this);
            return;
        }
    }

    private void Start()
    {
        if (autoCreateMapUI && HappyBurgerUIController.Instance == null)
        {
            BuildRuntimeUI();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }

    public bool IsThemeUnlocked(int themeIndex)
    {
        if (unlockAllThemesForTesting) return true;
        return themeIndex <= UnlockedThemeIndex;
    }

    public void UnlockUpToTheme(int themeIndex)
    {
        if (themeIndex > UnlockedThemeIndex)
        {
            PlayerPrefs.SetInt(UNLOCKED_THEME_KEY, themeIndex);
            PlayerPrefs.Save();
        }
        RefreshThemeButtons();
    }

    /// <summary>
    /// Được ProgressionManager gọi khi người chơi hoàn thành 100% các bước của Theme hiện tại.
    /// </summary>
    public void OnThemeCompleted(int completedThemeIndex, bool showPopup = true)
    {
        int nextIdx = completedThemeIndex + 1;
        UnlockUpToTheme(nextIdx);

        if (showPopup && HasTheme(nextIdx))
        {
            ShowThemeCompletePopup(completedThemeIndex, nextIdx);
        }
    }

    public bool HasTheme(int themeIndex)
    {
        for (int i = 0; i < themes.Length; i++)
        {
            if (themes[i].themeIndex == themeIndex) return true;
        }
        return false;
    }

    public void SwitchToTheme(int themeIndex)
    {
        ThemeEntry? found = null;
        for (int i = 0; i < themes.Length; i++)
        {
            if (themes[i].themeIndex == themeIndex)
            {
                found = themes[i];
                break;
            }
        }

        if (!found.HasValue)
        {
            SetStatus($"Không tìm thấy cấu hình cho Theme {themeIndex}.");
            return;
        }

        ThemeEntry entry = found.Value;

        if (!IsThemeUnlocked(entry.themeIndex))
        {
            SetStatus($"Cần hoàn thành Level 10 của Theme {entry.themeIndex - 1} để mở khóa!");
            return;
        }

        if (SceneManager.GetActiveScene().name == entry.sceneName)
        {
            CloseSelectorPanel();
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(entry.sceneName))
        {
            SetStatus($"Scene '{entry.sceneName}' chưa được tạo hoặc chưa thêm vào File -> Build Settings!");
            Debug.LogWarning($"[ThemeManager] Không thể tải scene '{entry.sceneName}'. Hãy tạo scene này và thêm vào Build Settings.");
            return;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();

        Time.timeScale = 1f;
        LoadingScreenManager.LoadScene(entry.sceneName, entry.displayName);
    }

    public void ToggleSelectorPanel()
    {
        if (selectorPanel == null) return;

        bool nextState = !selectorPanel.activeSelf;
        selectorPanel.SetActive(nextState);
        if (completePopup != null) completePopup.SetActive(false);

        Time.timeScale = 1f;
        if (nextState)
        {
            SetStatus("");
            RefreshThemeButtons();
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }

    public void CloseSelectorPanel()
    {
        if (selectorPanel != null) selectorPanel.SetActive(false);
        Time.timeScale = 1f;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }

    private void ShowThemeCompletePopup(int completedIdx, int nextIdx)
    {
        if (completePopup == null) return;

        pendingNextThemeIndex = nextIdx;
        string nextName = $"Theme {nextIdx}";
        for (int i = 0; i < themes.Length; i++)
        {
            if (themes[i].themeIndex == nextIdx)
            {
                nextName = themes[i].displayName;
                break;
            }
        }

        if (completeBodyText != null)
        {
            completeBodyText.text = $"Bạn đã hoàn thành 100% Theme {completedIdx}!\nĐã mở khóa: {nextName}";
        }

        if (selectorPanel != null) selectorPanel.SetActive(false);
        completePopup.SetActive(true);
    }

    private void RefreshThemeButtons()
    {
        if (themeButtons == null || themeBtnLabels == null) return;

        string activeScene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < themes.Length && i < themeButtons.Length; i++)
        {
            ThemeEntry entry = themes[i];
            bool isCurrent = activeScene == entry.sceneName;
            bool isUnlocked = IsThemeUnlocked(entry.themeIndex);
            bool sceneReady = Application.CanStreamedLevelBeLoaded(entry.sceneName);

            string tag;
            if (isCurrent) tag = "[ĐANG CHƠI]";
            else if (!isUnlocked) tag = $"[KHÓA - Xong Theme {entry.themeIndex - 1}]";
            else if (!sceneReady) tag = "[CHƯA CÓ MAP]";
            else tag = unlockAllThemesForTesting && entry.themeIndex > UnlockedThemeIndex
                ? "[TEST - VÀO NGAY]"
                : "[VÀO NGAY]";

            themeBtnLabels[i].text = $"{entry.displayName}  {tag}\n{entry.subtitle}";

            Image bg = themeButtons[i].GetComponent<Image>();
            if (bg != null)
            {
                if (isCurrent) bg.color = new Color(0.20f, 0.68f, 0.34f, 1f);
                else if (isUnlocked) bg.color = entry.accentColor;
                else bg.color = new Color(0.35f, 0.35f, 0.38f, 0.95f);
            }
        }
    }

    private void SetStatus(string msg)
    {
        if (statusMessageText != null) statusMessageText.text = msg;
    }

    // =========================================================================
    // TẠO UI RUNTIME GỌN NHẸ TRÊN UICANVAS (KHÔNG CẦN SỬA SCENE THỦ CÔNG)
    // =========================================================================
    private void BuildRuntimeUI()
    {
        Canvas targetCanvas = FindTargetUICanvas();
        if (targetCanvas == null) return;

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Nút MAP ở góc dưới-phải màn hình (không đè các nút HUD phía trên)
        GameObject mapBtnObj = CreateUIObject("Btn_ThemeMap", targetCanvas.transform);
        RectTransform mapRt = mapBtnObj.GetComponent<RectTransform>();
        mapRt.anchorMin = new Vector2(1f, 0f);
        mapRt.anchorMax = new Vector2(1f, 0f);
        mapRt.pivot = new Vector2(1f, 0f);
        mapRt.anchoredPosition = new Vector2(-24f, 24f);
        mapRt.sizeDelta = new Vector2(138f, 48f);

        Image mapImg = mapBtnObj.AddComponent<Image>();
        mapImg.color = new Color(0.14f, 0.56f, 0.86f, 0.96f);

        Button mapBtn = mapBtnObj.AddComponent<Button>();
        mapBtn.targetGraphic = mapImg;
        mapBtn.onClick.AddListener(ToggleSelectorPanel);

        CreateLabel("Label", mapBtnObj.transform, "CHI NHÁNH", 18, FontStyle.Bold, Color.white);

        // 2. Bảng chọn Theme (ẩn mặc định)
        selectorPanel = CreateUIObject("ThemeSelectorPanel", targetCanvas.transform);
        StretchFull(selectorPanel.GetComponent<RectTransform>());
        Image overlay = selectorPanel.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.65f);

        GameObject card = CreateUIObject("Card", selectorPanel.transform);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(520f, 430f);
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.13f, 0.15f, 0.20f, 0.98f);

        Text title = CreateLabel("Title", card.transform, "CHỌN CHI NHÁNH / MAP", 24, FontStyle.Bold, new Color(1f, 0.88f, 0.32f, 1f));
        RectTransform titleRt = title.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -14f);
        titleRt.sizeDelta = new Vector2(-40f, 42f);

        themeButtons = new Button[themes.Length];
        themeBtnLabels = new Text[themes.Length];

        for (int i = 0; i < themes.Length; i++)
        {
            int capturedThemeIdx = themes[i].themeIndex;
            GameObject btnObj = CreateUIObject($"Btn_Theme_{capturedThemeIdx}", card.transform);
            RectTransform brt = btnObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -72f - i * 86f);
            brt.sizeDelta = new Vector2(460f, 74f);

            Image bImg = btnObj.AddComponent<Image>();
            bImg.color = themes[i].accentColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = bImg;
            btn.onClick.AddListener(() => SwitchToTheme(capturedThemeIdx));

            Text lbl = CreateLabel("Text", btnObj.transform, themes[i].displayName, 17, FontStyle.Bold, Color.white);
            themeButtons[i] = btn;
            themeBtnLabels[i] = lbl;
        }

        statusMessageText = CreateLabel("StatusText", card.transform, "", 15, FontStyle.Normal, new Color(1f, 0.78f, 0.35f, 1f));
        RectTransform stRt = statusMessageText.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(0f, 0f);
        stRt.anchorMax = new Vector2(1f, 0f);
        stRt.pivot = new Vector2(0.5f, 0f);
        stRt.anchoredPosition = new Vector2(0f, 64f);
        stRt.sizeDelta = new Vector2(-36f, 44f);

        GameObject closeObj = CreateUIObject("Btn_Close", card.transform);
        RectTransform crt = closeObj.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0f);
        crt.anchorMax = new Vector2(0.5f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0f, 16f);
        crt.sizeDelta = new Vector2(180f, 42f);

        Image cImg = closeObj.AddComponent<Image>();
        cImg.color = new Color(0.76f, 0.24f, 0.24f, 1f);
        Button cBtn = closeObj.AddComponent<Button>();
        cBtn.targetGraphic = cImg;
        cBtn.onClick.AddListener(CloseSelectorPanel);
        CreateLabel("CloseLabel", closeObj.transform, "ĐÓNG", 18, FontStyle.Bold, Color.white);

        selectorPanel.SetActive(false);

        // 3. Popup Chúc mừng hoàn thành Theme (ẩn mặc định)
        completePopup = CreateUIObject("ThemeCompletePopup", targetCanvas.transform);
        StretchFull(completePopup.GetComponent<RectTransform>());
        Image popOverlay = completePopup.AddComponent<Image>();
        popOverlay.color = new Color(0f, 0f, 0f, 0.65f);

        GameObject popCard = CreateUIObject("PopupCard", completePopup.transform);
        RectTransform prt = popCard.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f);
        prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(460f, 250f);
        Image pImg = popCard.AddComponent<Image>();
        pImg.color = new Color(0.14f, 0.17f, 0.22f, 0.98f);

        Text pTitle = CreateLabel("PopTitle", popCard.transform, "CHÚC MỪNG HOÀN THÀNH!", 22, FontStyle.Bold, new Color(1f, 0.86f, 0.25f, 1f));
        RectTransform ptRt = pTitle.GetComponent<RectTransform>();
        ptRt.anchorMin = new Vector2(0f, 1f);
        ptRt.anchorMax = new Vector2(1f, 1f);
        ptRt.pivot = new Vector2(0.5f, 1f);
        ptRt.anchoredPosition = new Vector2(0f, -18f);
        ptRt.sizeDelta = new Vector2(-30f, 40f);

        completeBodyText = CreateLabel("PopBody", popCard.transform, "", 17, FontStyle.Normal, Color.white);
        RectTransform pbRt = completeBodyText.GetComponent<RectTransform>();
        pbRt.anchorMin = new Vector2(0f, 0.5f);
        pbRt.anchorMax = new Vector2(1f, 0.5f);
        pbRt.anchoredPosition = new Vector2(0f, 6f);
        pbRt.sizeDelta = new Vector2(-40f, 80f);

        GameObject nextObj = CreateUIObject("Btn_NextTheme", popCard.transform);
        RectTransform nrt = nextObj.GetComponent<RectTransform>();
        nrt.anchorMin = new Vector2(0.5f, 0f);
        nrt.anchorMax = new Vector2(0.5f, 0f);
        nrt.pivot = new Vector2(0.5f, 0f);
        nrt.anchoredPosition = new Vector2(95f, 22f);
        nrt.sizeDelta = new Vector2(185f, 44f);
        Image nImg = nextObj.AddComponent<Image>();
        nImg.color = new Color(0.20f, 0.72f, 0.36f, 1f);
        completeNextBtn = nextObj.AddComponent<Button>();
        completeNextBtn.targetGraphic = nImg;
        completeNextBtn.onClick.AddListener(() => SwitchToTheme(pendingNextThemeIndex));
        CreateLabel("NextLbl", nextObj.transform, "SANG THEME MỚI", 16, FontStyle.Bold, Color.white);

        GameObject stayObj = CreateUIObject("Btn_Stay", popCard.transform);
        RectTransform srt = stayObj.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 0f);
        srt.anchorMax = new Vector2(0.5f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(-95f, 22f);
        srt.sizeDelta = new Vector2(165f, 44f);
        Image sImg = stayObj.AddComponent<Image>();
        sImg.color = new Color(0.45f, 0.48f, 0.55f, 1f);
        Button stayBtn = stayObj.AddComponent<Button>();
        stayBtn.targetGraphic = sImg;
        stayBtn.onClick.AddListener(() => completePopup.SetActive(false));
        CreateLabel("StayLbl", stayObj.transform, "Ở LẠI QUÁN", 16, FontStyle.Bold, Color.white);

        completePopup.SetActive(false);
        RefreshThemeButtons();
    }

    private Canvas FindTargetUICanvas()
    {
        GameObject named = GameObject.Find("UICanvas");
        if (named != null)
        {
            Canvas c = named.GetComponent<Canvas>();
            if (c != null) return c;
        }

        Canvas[] all = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return all[i];
            }
        }
        return null;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return go;
    }

    private void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }

    private Text CreateLabel(string name, Transform parent, string text, int fontSize, FontStyle style, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        StretchFull(go.GetComponent<RectTransform>());
        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        return t;
    }
}
