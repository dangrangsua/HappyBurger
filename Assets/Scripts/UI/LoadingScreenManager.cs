using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Màn hình Loading toàn cục (DontDestroyOnLoad) khi chuyển giữa các Map (Theme 1_v2 / Theme 2 / Theme 3).
/// Dùng SceneManager.LoadSceneAsync kèm thanh tiến độ mượt, tia nắng xoay tỏa và icon Burger nhún nhảy.
/// </summary>
public class LoadingScreenManager : MonoBehaviour
{
    public static LoadingScreenManager Instance;

    [Header("Tài nguyên giao diện (được HappyBurgerUIBuilder tự gán)")]
    public Sprite bgSprite;
    public Sprite raysSprite;
    public Sprite burgerIconSprite;
    public Sprite trackSprite;
    public Sprite pillSprite;
    public Sprite fillSprite;
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    public Material titleOutlineMaterial;

    [Header("Cấu hình")]
    public float minLoadingDuration = 0.85f;

    [Header("UI trong Hierarchy (tự tạo hoặc gắn sẵn để chỉnh sửa/thuyết trình)")]
    [SerializeField] private GameObject canvasRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform raysRect;
    [SerializeField] private RectTransform burgerRect;
    [SerializeField] private Image progressFill;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI percentText;
    [SerializeField] private TextMeshProUGUI tipText;
    private bool isLoading = false;

    private static readonly string[] Tips = new[]
    {
        "TIP: Hire Staff at the HR Office to serve & clean automatically!",
        "TIP: Upgrade Move Speed & Stack Capacity to earn cash faster!",
        "TIP: Complete Level 10 to unlock Tropical Beach & Cinema Lounge!",
        "TIP: Claim Daily Rewards & Super Boosters on the left HUD!"
    };

    private void Awake()
    {
        if (canvasRoot == null)
        {
            Transform existing = transform.Find("LoadingCanvas");
            if (existing != null) canvasRoot = existing.gameObject;
        }

        if (Instance == null)
        {
            Instance = this;
            if (transform.parent != null)
                transform.SetParent(null, false);
            DontDestroyOnLoad(gameObject);

            // An toàn tuyệt đối: nếu quên tắt LoadingCanvas sau khi bật thuyết trình trong Editor,
            // tự ẩn ngay khi vào Play Mode để không che game hoặc chặn click.
            if (canvasRoot != null && !isLoading)
                canvasRoot.SetActive(false);
        }
        else if (Instance != this)
        {
            // Keep existing persistent instance, refresh sprites if needed
            if (Instance.bgSprite == null && bgSprite != null) Instance.bgSprite = bgSprite;
            if (Instance.raysSprite == null && raysSprite != null) Instance.raysSprite = raysSprite;
            if (Instance.burgerIconSprite == null && burgerIconSprite != null) Instance.burgerIconSprite = burgerIconSprite;
            if (Instance.trackSprite == null && trackSprite != null) Instance.trackSprite = trackSprite;
            if (Instance.pillSprite == null && pillSprite != null) Instance.pillSprite = pillSprite;
            if (Instance.fillSprite == null && fillSprite != null) Instance.fillSprite = fillSprite;
            if (Instance.titleFont == null && titleFont != null) Instance.titleFont = titleFont;
            if (Instance.bodyFont == null && bodyFont != null) Instance.bodyFont = bodyFont;
            if (Instance.titleOutlineMaterial == null && titleOutlineMaterial != null) Instance.titleOutlineMaterial = titleOutlineMaterial;

            if (canvasRoot != null)
                canvasRoot.SetActive(false);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Gọi từ bất kỳ đâu để chuyển Scene kèm màn hình Loading mượt.
    /// </summary>
    public static void LoadScene(string sceneName, string displayLabel = "")
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("LoadingScreenManager");
            Instance = go.AddComponent<LoadingScreenManager>();
            DontDestroyOnLoad(go);
        }
        Instance.StartLoad(sceneName, displayLabel);
    }

    private void StartLoad(string sceneName, string displayLabel)
    {
        if (isLoading) return;
        EnsureLoadingUI();
        StartCoroutine(LoadSceneRoutine(sceneName, displayLabel));
    }

    private IEnumerator LoadSceneRoutine(string sceneName, string displayLabel)
    {
        isLoading = true;
        Time.timeScale = 1f;

        canvasRoot.SetActive(true);
        canvasGroup.alpha = 0f;

        string label = string.IsNullOrEmpty(displayLabel) ? $"LOADING {sceneName.ToUpperInvariant()}..." : $"LOADING {displayLabel.ToUpperInvariant()}...";
        if (titleText != null) titleText.text = label;
        if (tipText != null) tipText.text = Tips[Random.Range(0, Tips.Length)];
        if (progressFill != null) progressFill.fillAmount = 0f;
        if (percentText != null) percentText.text = "0%";

        // Fade in quickly (0.18s)
        float fadeIn = 0f;
        while (fadeIn < 0.18f)
        {
            fadeIn += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(fadeIn / 0.18f);
            AnimateVisuals();
            yield return null;
        }
        canvasGroup.alpha = 1f;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            canvasRoot.SetActive(false);
            isLoading = false;
            yield break;
        }
        op.allowSceneActivation = false;

        float elapsed = 0f;
        float shownProgress = 0f;

        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;
            float realProgress = Mathf.Clamp01(op.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.25f, minLoadingDuration));
            float targetProgress = Mathf.Min(realProgress, timeProgress);
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, Time.unscaledDeltaTime * 2.2f);

            if (progressFill != null) progressFill.fillAmount = shownProgress;
            if (percentText != null) percentText.text = $"{Mathf.RoundToInt(shownProgress * 100f)}%";
            AnimateVisuals();

            if (realProgress >= 1f && elapsed >= minLoadingDuration && shownProgress >= 0.99f)
            {
                if (progressFill != null) progressFill.fillAmount = 1f;
                if (percentText != null) percentText.text = "100%";
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        // Brief settle frame then fade out (0.22s)
        yield return null;
        float fadeOut = 0f;
        while (fadeOut < 0.22f)
        {
            fadeOut += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(fadeOut / 0.22f);
            AnimateVisuals();
            yield return null;
        }

        canvasRoot.SetActive(false);
        isLoading = false;
    }

    private void AnimateVisuals()
    {
        float t = Time.unscaledTime;
        if (raysRect != null)
        {
            raysRect.Rotate(0f, 0f, -18f * Time.unscaledDeltaTime);
            float s = 1f + 0.08f * Mathf.Sin(t * 2.4f);
            raysRect.localScale = new Vector3(s, s, 1f);
        }
        if (burgerRect != null)
        {
            float bounce = 1f + 0.08f * Mathf.Sin(t * 5.2f);
            burgerRect.localScale = new Vector3(bounce, bounce, 1f);
            burgerRect.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(t * 3.1f));
        }
    }

    public GameObject GetCanvasRoot() => canvasRoot;

    /// <summary>
    /// Dựng lại LoadingCanvas ngay dưới LoadingScreenManager (dùng được cả ở Editor Hierarchy lẫn runtime fallback).
    /// </summary>
    public GameObject RebuildLoadingCanvas(bool keepVisible = false)
    {
        Transform existing = transform.Find("LoadingCanvas");
        if (existing != null)
        {
            if (Application.isPlaying)
                Destroy(existing.gameObject);
            else
                DestroyImmediate(existing.gameObject);
        }
        canvasRoot = null;
        canvasGroup = null;
        raysRect = null;
        burgerRect = null;
        progressFill = null;
        titleText = null;
        percentText = null;
        tipText = null;

        EnsureLoadingUI();
        if (canvasRoot != null)
        {
            canvasRoot.SetActive(keepVisible);
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;
        }
        return canvasRoot;
    }

    private void EnsureLoadingUI()
    {
        if (canvasRoot == null)
        {
            Transform existing = transform.Find("LoadingCanvas");
            if (existing != null)
                canvasRoot = existing.gameObject;
        }

        if (canvasRoot != null)
        {
            ResolveLoadingUIReferences();
            return;
        }

        canvasRoot = new GameObject("LoadingCanvas");
        canvasRoot.transform.SetParent(transform, false);

        Canvas c = canvasRoot.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 999;

        CanvasScaler cs = canvasRoot.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080f, 1920f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        canvasRoot.AddComponent<GraphicRaycaster>();
        canvasRoot.AddComponent<RectMask2D>();
        canvasGroup = canvasRoot.AddComponent<CanvasGroup>();

        // Full opaque background
        GameObject bgObj = CreateFull("BG", canvasRoot.transform);
        Image bgImg = bgObj.AddComponent<Image>();
        if (bgSprite != null)
        {
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.95f, 0.45f, 0.12f, 1f);
        }

        // Animated sunburst rays (oversized 4800x4800 so ultrawide 21:9 screens stay fully covered)
        if (raysSprite != null)
        {
            GameObject raysObj = CreateRect("SunburstRays", canvasRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(4800, 4800));
            Image rImg = raysObj.AddComponent<Image>();
            rImg.sprite = raysSprite;
            rImg.raycastTarget = false;
            raysRect = raysObj.GetComponent<RectTransform>();
        }

        // Center Burger Icon
        GameObject bObj = CreateRect("LoadingBurger", canvasRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(230, 230));
        Image bImg = bObj.AddComponent<Image>();
        if (burgerIconSprite != null)
        {
            bImg.sprite = burgerIconSprite;
            bImg.preserveAspect = true;
        }
        else
        {
            bImg.color = new Color(1f, 0.85f, 0.25f, 1f);
        }
        burgerRect = bObj.GetComponent<RectTransform>();

        // Title
        GameObject tObj = CreateRect("LoadingTitle", canvasRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(900, 76));
        titleText = tObj.AddComponent<TextMeshProUGUI>();
        if (titleFont != null) titleText.font = titleFont;
        if (titleOutlineMaterial != null) titleText.fontSharedMaterial = titleOutlineMaterial;
        titleText.text = "LOADING...";
        titleText.fontSize = 44;
        titleText.color = Color.white;
        titleText.alignment = TextAlignmentOptions.Center;

        // Progress Bar Track
        GameObject barObj = CreateRect("ProgressBar", canvasRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -165), new Vector2(720, 62));
        Image trackImg = barObj.AddComponent<Image>();
        if (trackSprite != null)
        {
            trackImg.sprite = trackSprite;
            trackImg.type = Image.Type.Sliced;
        }
        else
        {
            trackImg.color = new Color(0.22f, 0.27f, 0.25f, 1f);
        }

        // Mask + Fill
        GameObject maskObj = CreateFull("FillMask", barObj.transform);
        RectTransform mRt = maskObj.GetComponent<RectTransform>();
        mRt.offsetMin = new Vector2(6, 6);
        mRt.offsetMax = new Vector2(-6, -6);
        Image mImg = maskObj.AddComponent<Image>();
        if (pillSprite != null)
        {
            mImg.sprite = pillSprite;
            mImg.type = Image.Type.Sliced;
        }
        Mask mask = maskObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject fillObj = CreateFull("Fill", maskObj.transform);
        progressFill = fillObj.AddComponent<Image>();
        if (fillSprite != null) progressFill.sprite = fillSprite;
        progressFill.color = new Color(0.13f, 0.82f, 0.28f, 1f);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressFill.fillAmount = 0.65f;

        GameObject pctObj = CreateFull("PercentText", barObj.transform);
        percentText = pctObj.AddComponent<TextMeshProUGUI>();
        if (titleFont != null) percentText.font = titleFont;
        if (titleOutlineMaterial != null) percentText.fontSharedMaterial = titleOutlineMaterial;
        percentText.text = "65%";
        percentText.fontSize = 28;
        percentText.color = Color.white;
        percentText.alignment = TextAlignmentOptions.Center;

        // Tip text
        GameObject tipObj = CreateRect("TipText", canvasRoot.transform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(920, 80));
        tipText = tipObj.AddComponent<TextMeshProUGUI>();
        if (bodyFont != null) tipText.font = bodyFont;
        tipText.text = Tips[0];
        tipText.fontSize = 26;
        tipText.color = new Color(1f, 0.96f, 0.84f, 1f);
        tipText.alignment = TextAlignmentOptions.Center;

        canvasRoot.SetActive(false);
    }

    private void ResolveLoadingUIReferences()
    {
        if (canvasRoot == null) return;
        if (canvasGroup == null)
        {
            canvasGroup = canvasRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = canvasRoot.AddComponent<CanvasGroup>();
        }
        if (raysRect == null)
        {
            Transform r = canvasRoot.transform.Find("SunburstRays");
            if (r != null) raysRect = r.GetComponent<RectTransform>();
        }
        if (burgerRect == null)
        {
            Transform b = canvasRoot.transform.Find("LoadingBurger");
            if (b != null) burgerRect = b.GetComponent<RectTransform>();
        }
        if (progressFill == null)
        {
            Transform f = canvasRoot.transform.Find("ProgressBar/FillMask/Fill");
            if (f != null) progressFill = f.GetComponent<Image>();
        }
        if (titleText == null)
        {
            Transform t = canvasRoot.transform.Find("LoadingTitle");
            if (t != null) titleText = t.GetComponent<TextMeshProUGUI>();
        }
        if (percentText == null)
        {
            Transform p = canvasRoot.transform.Find("ProgressBar/PercentText");
            if (p != null) percentText = p.GetComponent<TextMeshProUGUI>();
        }
        if (tipText == null)
        {
            Transform tip = canvasRoot.transform.Find("TipText");
            if (tip != null) tipText = tip.GetComponent<TextMeshProUGUI>();
        }
    }

    private static GameObject CreateFull(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }
}
