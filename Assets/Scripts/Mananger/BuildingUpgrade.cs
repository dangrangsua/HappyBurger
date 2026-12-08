using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Quản lý xây dựng (Lv0 -> Lv1) và nâng cấp (Lv1 -> Lv2 -> Lv3) cho từng công trình trong quán.
/// Hỗ trợ:
/// - Trạng thái Lv0 = Chưa xây (ẩn model & tắt chức năng của bàn/máy/khu vực)
/// - Mở khóa tuần tự qua ProgressionManager (isUnlockedForPurchase + allowedMaxLevel)
/// - Tăng chỉ số gameplay thật (tiền bàn Lv1/2/3, tốc độ nhả máy Lv1/2/3)
/// - Hiệu ứng Pop Scale khi xây/lên cấp và tự tạo Pad UI gọn đẹp trên sàn nếu chưa gán upgradeCanvas
/// </summary>
public class BuildingUpgrade : MonoBehaviour
{
    public static event Action<BuildingUpgrade, int> OnUpgradeCompleted;

    [Header("Định danh & Tiến độ (Khớp ProgressionManager)")]
    public string nodeId;
    public string displayName;
    [Tooltip("Bật = Level 0 là chưa xây (ẩn hết model, nạp tiền lần đầu mới lên Lv1)")]
    public bool startUnbuilt = true;
    public bool isUnlockedForPurchase = true;

    [Header("Cài đặt Cấp độ (Level)")]
    public int currentLevel = 0;
    public int[] upgradeCosts;
    public GameObject[] levelModels;

    [Header("Kết nối Gameplay (Tự bật/tắt & Scale chỉ số theo cấp)")]
    public DiningTable targetTable;
    public int[] tableMoneyPerLevel = new int[] { 15, 22, 30 };

    public InteractableZone targetMachineZone;
    public float[] machineCooldownPerLevel = new float[] { 1.0f, 0.65f, 0.35f };

    [Tooltip("Các GameObject chức năng sẽ ẩn khi Lv0 và tự bật khi đã xây xong Lv1")]
    public GameObject[] objectsToEnableWhenBuilt;

    [Header("Giao diện (UI) Nâng cấp trên sàn")]
    public GameObject upgradeCanvas;
    public TextMeshProUGUI costText;
    public TextMeshProUGUI labelText;
    public Image progressFillImage;
    public bool autoCreateFloorPad = true;
    public Vector3 padLocalOffset = new Vector3(0f, 0.06f, 0f);
    public Vector2 padWorldSize = new Vector2(1.9f, 1.9f);

    [Header("Tốc độ hút tiền")]
    public float payTickRate = 0.05f;
    public int payAmountPerTick = 5;

    [Header("Hiệu ứng VFX Xây / Nâng cấp (Tuỳ chọn)")]
    public GameObject upgradeVfxPrefab;
    public ParticleSystem upgradeVfxInstance;
    public Vector3 vfxOffset = new Vector3(0f, 0.5f, 0f);
    public float vfxLifetime = 2.5f;

    private int remainingCost;
    private int currentStepTotalCost;
    private int allowedMaxLevel = 99;
    private bool playerInside;
    private float payTimer;
    private float lastSoundTime = -1f;
    private Vector3[] originalModelScales;
    private Vector3 padBaseScale;
    private bool initialized;

    public int RemainingCost => remainingCost;

    public int GetMaxLevel()
    {
        int costMax = upgradeCosts != null ? upgradeCosts.Length : 0;
        if (startUnbuilt)
        {
            int modelMax = (levelModels != null && levelModels.Length > 0) ? levelModels.Length : costMax;
            return Mathf.Min(modelMax, costMax);
        }
        else
        {
            int modelMax = levelModels != null ? Mathf.Max(0, levelModels.Length - 1) : 0;
            return Mathf.Min(modelMax, costMax);
        }
    }

    private void Awake()
    {
        CacheOriginalScales();
        if (autoCreateFloorPad && upgradeCanvas == null)
        {
            CreateDefaultFloorPad();
        }
        CachePadReferences();
    }

    private void CachePadReferences()
    {
        if (upgradeCanvas != null)
        {
            if (padBaseScale.sqrMagnitude < 0.000001f)
                padBaseScale = upgradeCanvas.transform.localScale;
            if (progressFillImage == null)
            {
                Transform fillTr = upgradeCanvas.transform.Find("PadBG/InnerMask/ProgressFill");
                if (fillTr != null) progressFillImage = fillTr.GetComponent<Image>();
            }
        }
    }

    private void Start()
    {
        InitializeState();
    }

    public void InitializeState()
    {
        if (initialized) return;
        initialized = true;

        CacheOriginalScales();
        if (autoCreateFloorPad && upgradeCanvas == null)
        {
            CreateDefaultFloorPad();
        }

        LoadRemainingCostForCurrentLevel();
        ApplyVisuals(playPopAnimation: false);
        ApplyGameplayStats();
        UpdateUI();
    }

    /// <summary>
    /// ProgressionManager gọi để khóa/mở khóa ô mua cho đúng bước hiện tại.
    /// </summary>
    public void SetPurchaseUnlocked(bool unlocked, int maxAllowedLevel = 99)
    {
        InitializeState();
        isUnlockedForPurchase = unlocked;
        allowedMaxLevel = maxAllowedLevel;
        if (!unlocked)
        {
            playerInside = false;
        }
        UpdateUI();
    }

    public int GetCostForLevel(int nextLevel)
    {
        int idx = startUnbuilt ? (nextLevel - 1) : nextLevel;
        if (upgradeCosts != null && idx >= 0 && idx < upgradeCosts.Length)
        {
            return upgradeCosts[idx];
        }
        return 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            payTimer = payTickRate;
            lastSoundTime = -1f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            payTimer = 0f;
        }
    }

    private void Update()
    {
        UpdatePadPulseAnimation();

        if (!playerInside || !CanCurrentlyPay()) return;
        if (MoneyManager.Instance == null || MoneyManager.Instance.totalMoney <= 0) return;

        payTimer += Time.deltaTime;
        if (payTimer < payTickRate) return;
        payTimer = 0f;

        // Tự điều chỉnh tốc độ trừ tiền để nâng cấp đắt ($800-$1125) hoàn thành mượt trong ~1.5-2s
        int dynamicStep = Mathf.Max(payAmountPerTick, Mathf.CeilToInt(currentStepTotalCost / 30f));
        int amountToPay = Mathf.Min(dynamicStep, remainingCost);
        amountToPay = Mathf.Min(amountToPay, MoneyManager.Instance.totalMoney);

        if (amountToPay <= 0) return;

        MoneyManager.Instance.AddMoney(-amountToPay);
        remainingCost -= amountToPay;
        UpdateUI();

        if (remainingCost <= 0)
        {
            UpgradeToNextLevel();
        }
        else
        {
            const float soundCooldown = 0.15f;
            if (Time.time >= lastSoundTime + soundCooldown)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayPayMoneySound();
                }
                lastSoundTime = Time.time;
            }
        }
    }

    private void UpdatePadPulseAnimation()
    {
        if (upgradeCanvas == null || !upgradeCanvas.activeSelf || padBaseScale.sqrMagnitude < 0.000001f)
            return;

        bool activeStanding = playerInside && CanCurrentlyPay();
        Vector3 targetScale = activeStanding
            ? padBaseScale * (1.06f + 0.02f * Mathf.Sin(Time.time * 10f))
            : padBaseScale;

        upgradeCanvas.transform.localScale = Vector3.Lerp(
            upgradeCanvas.transform.localScale,
            targetScale,
            Time.deltaTime * 12f
        );
    }

    private bool CanCurrentlyPay()
    {
        return isUnlockedForPurchase
            && remainingCost > 0
            && currentLevel < GetMaxLevel()
            && currentLevel < allowedMaxLevel;
    }

    public void UpgradeToNextLevel()
    {
        InitializeState();
        if (currentLevel >= GetMaxLevel()) return;

        currentLevel++;
        LoadRemainingCostForCurrentLevel();

        ApplyVisuals(playPopAnimation: true);
        ApplyGameplayStats();
        UpdateUI();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUpgradeSound();
        }

        PlayUpgradeVfx();
        OnUpgradeCompleted?.Invoke(this, currentLevel);
    }

    /// <summary>
    /// SaveManager gọi khi tải game để khôi phục cấp công trình và số tiền đang nạp dở.
    /// </summary>
    public void LoadSavedState(int savedLevel, int savedRemainingCost)
    {
        InitializeState();
        currentLevel = Mathf.Clamp(savedLevel, 0, GetMaxLevel());
        LoadRemainingCostForCurrentLevel();

        if (savedRemainingCost > 0 && savedRemainingCost <= remainingCost)
        {
            remainingCost = savedRemainingCost;
        }

        ApplyVisuals(playPopAnimation: false);
        ApplyGameplayStats();
        UpdateUI();
    }

    private void PlayUpgradeVfx()
    {
        if (upgradeVfxInstance != null)
        {
            upgradeVfxInstance.Play();
        }

        if (upgradeVfxPrefab != null)
        {
            Vector3 spawnPos = transform.position + vfxOffset;
            int activeIdx = startUnbuilt ? (currentLevel - 1) : currentLevel;
            if (levelModels != null && activeIdx >= 0 && activeIdx < levelModels.Length && levelModels[activeIdx] != null)
            {
                spawnPos = levelModels[activeIdx].transform.position + vfxOffset;
            }
            GameObject vfx = Instantiate(upgradeVfxPrefab, spawnPos, Quaternion.identity);
            Destroy(vfx, Mathf.Max(0.2f, vfxLifetime));
        }
    }

    private void LoadRemainingCostForCurrentLevel()
    {
        if (upgradeCosts != null && currentLevel < upgradeCosts.Length)
        {
            remainingCost = upgradeCosts[currentLevel];
            currentStepTotalCost = Mathf.Max(1, remainingCost);
        }
        else
        {
            remainingCost = 0;
            currentStepTotalCost = 1;
        }
    }

    private void CacheOriginalScales()
    {
        if (levelModels == null) return;
        if (originalModelScales != null && originalModelScales.Length == levelModels.Length) return;

        originalModelScales = new Vector3[levelModels.Length];
        for (int i = 0; i < levelModels.Length; i++)
        {
            originalModelScales[i] = levelModels[i] != null ? levelModels[i].transform.localScale : Vector3.one;
        }
    }

    private void ApplyVisuals(bool playPopAnimation)
    {
        if (levelModels == null || levelModels.Length == 0) return;

        int activeIndex = startUnbuilt ? (currentLevel - 1) : currentLevel;

        for (int i = 0; i < levelModels.Length; i++)
        {
            if (levelModels[i] == null) continue;

            bool shouldShow = (i == activeIndex);
            levelModels[i].SetActive(shouldShow);

            if (shouldShow && playPopAnimation && gameObject.activeInHierarchy)
            {
                Vector3 targetScale = (originalModelScales != null && i < originalModelScales.Length)
                    ? originalModelScales[i]
                    : Vector3.one;
                StartCoroutine(PopScaleRoutine(levelModels[i].transform, targetScale));
            }
        }
    }

    private IEnumerator PopScaleRoutine(Transform target, Vector3 endScale)
    {
        if (target == null) yield break;

        float duration = 0.32f;
        float elapsed = 0f;
        Vector3 startScale = endScale * 0.25f;
        Vector3 overshootScale = endScale * 1.12f;

        target.localScale = startScale;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (t < 0.65f)
            {
                float k = t / 0.65f;
                target.localScale = Vector3.Lerp(startScale, overshootScale, k);
            }
            else
            {
                float k = (t - 0.65f) / 0.35f;
                target.localScale = Vector3.Lerp(overshootScale, endScale, k);
            }
            yield return null;
        }

        if (target != null) target.localScale = endScale;
    }

    private void ApplyGameplayStats()
    {
        bool isBuilt = !startUnbuilt || currentLevel > 0;
        int statIndex = startUnbuilt ? Mathf.Max(0, currentLevel - 1) : Mathf.Max(0, currentLevel);

        // 1. Bàn ăn (DiningTable): bật/tắt chức năng + tăng giá tiền theo cấp Lv1/Lv2/Lv3 + bật/tắt NavMeshObstacle
        if (targetTable != null)
        {
            targetTable.isBuilt = isBuilt;
            NavMeshObstacle tableObstacle = targetTable.GetComponent<NavMeshObstacle>();
            if (tableObstacle != null)
            {
                tableObstacle.enabled = isBuilt;
            }
            if (isBuilt && tableMoneyPerLevel != null && tableMoneyPerLevel.Length > 0)
            {
                int idx = Mathf.Clamp(statIndex, 0, tableMoneyPerLevel.Length - 1);
                targetTable.overrideMoneyValue = tableMoneyPerLevel[idx];
            }
        }

        // 2. Máy nhả đồ (InteractableZone): bật/tắt + giảm cooldown xả bánh theo cấp Lv1/Lv2/Lv3
        if (targetMachineZone != null)
        {
            targetMachineZone.gameObject.SetActive(isBuilt);
            if (targetMachineZone.transform.parent != null)
            {
                NavMeshObstacle machineObstacle = targetMachineZone.transform.parent.GetComponent<NavMeshObstacle>();
                if (machineObstacle != null)
                {
                    machineObstacle.enabled = isBuilt;
                }
            }
            if (isBuilt && machineCooldownPerLevel != null && machineCooldownPerLevel.Length > 0)
            {
                int idx = Mathf.Clamp(statIndex, 0, machineCooldownPerLevel.Length - 1);
                targetMachineZone.requiredTime = machineCooldownPerLevel[idx];
            }
        }

        // 3. Các công trình / spawner / trigger chức năng liên quan (Drive-Thru, TakeAway, HR, Upgrade, WC...)
        if (objectsToEnableWhenBuilt != null)
        {
            for (int i = 0; i < objectsToEnableWhenBuilt.Length; i++)
            {
                if (objectsToEnableWhenBuilt[i] == null) continue;
                objectsToEnableWhenBuilt[i].SetActive(isBuilt);

                if (isBuilt)
                {
                    DriveThruManager dt = objectsToEnableWhenBuilt[i].GetComponent<DriveThruManager>();
                    if (dt != null) dt.UnlockDriveThru();

                    DriveThruCounter dtc = objectsToEnableWhenBuilt[i].GetComponent<DriveThruCounter>();
                    if (dtc != null) dtc.UnlockCounter();

                    TakeAwayStation ta = objectsToEnableWhenBuilt[i].GetComponent<TakeAwayStation>();
                    if (ta != null) ta.UnlockStation();
                }
            }
        }
    }

    private void UpdateUI()
    {
        bool shouldShowPad = isUnlockedForPurchase
            && currentLevel < GetMaxLevel()
            && currentLevel < allowedMaxLevel
            && remainingCost > 0;

        if (upgradeCanvas != null)
        {
            upgradeCanvas.SetActive(shouldShowPad);
        }

        if (!shouldShowPad) return;

        if (costText != null)
        {
            costText.text = "$" + FormatMoney(remainingCost);
        }

        if (labelText != null)
        {
            int nextLv = startUnbuilt ? (currentLevel + 1) : (currentLevel + 2);
            string action = (startUnbuilt && currentLevel == 0) ? "XÂY" : $"LV.{nextLv}";
            labelText.text = string.IsNullOrEmpty(displayName) ? action : $"{action}\n{displayName}";
        }

        if (progressFillImage != null)
        {
            float progress = 1f - Mathf.Clamp01((float)remainingCost / Mathf.Max(1, currentStepTotalCost));
            progressFillImage.fillAmount = progress;
        }
    }

    private string FormatMoney(int amount)
    {
        if (amount >= 1000)
        {
            return (amount / 1000f).ToString("0.##") + "K";
        }
        return amount.ToString();
    }

    private void CreateDefaultFloorPad()
    {
        GameObject canvasObj = new GameObject("AutoUpgradePad");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = padLocalOffset;
        canvasObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        canvasObj.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(padWorldSize.x * 100f, padWorldSize.y * 100f);

        // Nền viền xanh lá phát sáng
        GameObject bgObj = new GameObject("PadBG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.12f, 0.78f, 0.36f, 0.85f);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        // Lõi trong tối hơn để nổi chữ
        GameObject innerObj = new GameObject("InnerBG");
        innerObj.transform.SetParent(bgObj.transform, false);
        Image innerImg = innerObj.AddComponent<Image>();
        innerImg.color = new Color(0.08f, 0.14f, 0.12f, 0.82f);
        RectTransform innerRt = innerObj.GetComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(12f, 12f);
        innerRt.offsetMax = new Vector2(-12f, -12f);

        // Dòng tên công trình
        GameObject lblObj = new GameObject("LabelText");
        lblObj.transform.SetParent(innerObj.transform, false);
        TextMeshProUGUI lblTmp = lblObj.AddComponent<TextMeshProUGUI>();
        lblTmp.alignment = TextAlignmentOptions.Center;
        lblTmp.fontSize = 24f;
        lblTmp.fontStyle = FontStyles.Bold;
        lblTmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        lblTmp.textWrappingMode = TextWrappingModes.Normal;
        RectTransform lblRt = lblObj.GetComponent<RectTransform>();
        lblRt.anchorMin = new Vector2(0.05f, 0.48f);
        lblRt.anchorMax = new Vector2(0.95f, 0.94f);
        lblRt.offsetMin = Vector2.zero;
        lblRt.offsetMax = Vector2.zero;

        // Dòng giá tiền
        GameObject costObj = new GameObject("CostText");
        costObj.transform.SetParent(innerObj.transform, false);
        TextMeshProUGUI cTmp = costObj.AddComponent<TextMeshProUGUI>();
        cTmp.alignment = TextAlignmentOptions.Center;
        cTmp.fontSize = 38f;
        cTmp.fontStyle = FontStyles.Bold;
        cTmp.color = new Color(1f, 0.9f, 0.25f, 1f);
        RectTransform costRt = costObj.GetComponent<RectTransform>();
        costRt.anchorMin = new Vector2(0.05f, 0.08f);
        costRt.anchorMax = new Vector2(0.95f, 0.5f);
        costRt.offsetMin = Vector2.zero;
        costRt.offsetMax = Vector2.zero;

        upgradeCanvas = canvasObj;
        costText = cTmp;
        labelText = lblTmp;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (Application.isPlaying || !autoCreateFloorPad || upgradeCanvas != null) return;
        DrawPadGizmo(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying || !autoCreateFloorPad || upgradeCanvas != null) return;
        DrawPadGizmo(selected: true);

        Vector3 labelPos = transform.TransformPoint(padLocalOffset) + Vector3.up * 0.25f;
        int lv1Cost = GetCostForLevel(1);
        string title = string.IsNullOrEmpty(displayName) ? nodeId : displayName;
        UnityEditor.Handles.Label(labelPos, $"{title}\n${FormatMoney(lv1Cost)} ({padWorldSize.x:0.#}x{padWorldSize.y:0.#})");
    }

    private void DrawPadGizmo(bool selected)
    {
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(padLocalOffset), transform.rotation, Vector3.one);

        Gizmos.color = selected
            ? new Color(0.18f, 0.95f, 0.45f, 0.48f)
            : new Color(0.12f, 0.78f, 0.36f, 0.28f);
        Gizmos.DrawCube(Vector3.zero, new Vector3(padWorldSize.x, 0.02f, padWorldSize.y));

        Gizmos.color = selected
            ? new Color(1.00f, 0.92f, 0.28f, 1.00f)
            : new Color(0.18f, 0.95f, 0.45f, 0.90f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(padWorldSize.x, 0.02f, padWorldSize.y));

        Gizmos.matrix = oldMatrix;
    }
#endif
}
