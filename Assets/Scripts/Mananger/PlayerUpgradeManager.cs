using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn lên vùng Trigger trước UpgradeTable (BoxCollider IsTrigger = true).
/// Bước vào sẽ mở UpgradePanel; bước ra tự đóng.
/// Quản lý nâng cấp Move Speed và Stack Capacity cho Player.
/// </summary>
public class PlayerUpgradeManager : MonoBehaviour
{
    [Header("Tham chiếu Player (để trống sẽ tự tìm theo tag Player)")]
    public PlayerMovement playerMovement;
    public PlayerStacking playerStacking;

    [Header("Giao diện UI UpgradePanel")]
    public GameObject upgradePanel;
    public Button closeButton;

    [Header("UI Nâng cấp Tốc độ chạy (Move Speed)")]
    public TextMeshProUGUI speedInfoText;
    public Button speedUpgradeButton;
    public TextMeshProUGUI speedCostText;
    public float[] speedValues = new float[] { 5f, 6f, 7f, 8f, 9f };
    public int[] speedCosts = new int[] { 50, 100, 175, 250 };

    [Header("UI Nâng cấp Sức chứa tay (Stack Capacity)")]
    public TextMeshProUGUI capacityInfoText;
    public Button capacityUpgradeButton;
    public TextMeshProUGUI capacityCostText;
    public int[] capacityValues = new int[] { 3, 5, 7, 10, 15 };
    public int[] capacityCosts = new int[] { 60, 120, 200, 300 };

    private int speedLevel = 0;
    private int capacityLevel = 0;
    private int lastShownMoney = -1;

    private void Start()
    {
        ResolvePlayerRefs();
        ApplyCurrentStats();

        if (speedUpgradeButton != null)
        {
            speedUpgradeButton.onClick.AddListener(UpgradeSpeed);
        }
        if (capacityUpgradeButton != null)
        {
            capacityUpgradeButton.onClick.AddListener(UpgradeCapacity);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePanel);
        }

        if (upgradePanel != null)
        {
            upgradePanel.SetActive(false);
        }

        RefreshUI();
    }

    private void Update()
    {
        if (upgradePanel != null && upgradePanel.activeSelf && MoneyManager.Instance != null)
        {
            if (MoneyManager.Instance.totalMoney != lastShownMoney)
            {
                RefreshUI();
            }
        }
    }

    private void ResolvePlayerRefs()
    {
        if (playerMovement == null || playerStacking == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (playerMovement == null) playerMovement = player.GetComponent<PlayerMovement>();
                if (playerStacking == null) playerStacking = player.GetComponent<PlayerStacking>();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            OpenPanel();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ClosePanel();
        }
    }

    public void OpenPanel()
    {
        if (upgradePanel != null)
        {
            upgradePanel.SetActive(true);
            RefreshUI();
        }
    }

    public void ClosePanel()
    {
        if (upgradePanel != null)
        {
            upgradePanel.SetActive(false);
        }
    }

    public void UpgradeSpeed()
    {
        int maxLevel = GetMaxSpeedLevel();
        if (speedLevel >= maxLevel || MoneyManager.Instance == null) return;

        int cost = speedCosts[speedLevel];
        if (MoneyManager.Instance.totalMoney < cost) return;

        MoneyManager.Instance.AddMoney(-cost);
        speedLevel++;
        ApplyCurrentStats();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSound();
        RefreshUI();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
    }

    public void UpgradeCapacity()
    {
        int maxLevel = GetMaxCapacityLevel();
        if (capacityLevel >= maxLevel || MoneyManager.Instance == null) return;

        int cost = capacityCosts[capacityLevel];
        if (MoneyManager.Instance.totalMoney < cost) return;

        MoneyManager.Instance.AddMoney(-cost);
        capacityLevel++;
        ApplyCurrentStats();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSound();
        RefreshUI();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
    }

    public void FillSaveData(out int savedSpeedLv, out int savedCapacityLv)
    {
        savedSpeedLv = speedLevel;
        savedCapacityLv = capacityLevel;
    }

    public void LoadSavedState(int savedSpeedLv, int savedCapacityLv)
    {
        speedLevel = Mathf.Clamp(savedSpeedLv, 0, GetMaxSpeedLevel());
        capacityLevel = Mathf.Clamp(savedCapacityLv, 0, GetMaxCapacityLevel());
        ApplyCurrentStats();
        RefreshUI();
    }

    private void ApplyCurrentStats()
    {
        ResolvePlayerRefs();

        if (playerMovement != null && speedValues != null && speedValues.Length > 0)
        {
            int idx = Mathf.Clamp(speedLevel, 0, speedValues.Length - 1);
            playerMovement.moveSpeed = speedValues[idx];
        }

        if (playerStacking != null && capacityValues != null && capacityValues.Length > 0)
        {
            int idx = Mathf.Clamp(capacityLevel, 0, capacityValues.Length - 1);
            playerStacking.maxCapacity = capacityValues[idx];
        }
    }

    public void RefreshUI()
    {
        int currentMoney = MoneyManager.Instance != null ? MoneyManager.Instance.totalMoney : 0;
        lastShownMoney = currentMoney;

        // Speed UI
        int maxSpeedLv = GetMaxSpeedLevel();
        float curSpeed = (speedValues != null && speedValues.Length > 0)
            ? speedValues[Mathf.Clamp(speedLevel, 0, speedValues.Length - 1)]
            : 0f;

        if (speedInfoText != null)
        {
            speedInfoText.text = $"Move Speed (Lv.{speedLevel + 1}): {curSpeed:0.#}";
        }

        if (speedLevel >= maxSpeedLv)
        {
            if (speedCostText != null) speedCostText.text = "MAX";
            if (speedUpgradeButton != null) speedUpgradeButton.interactable = false;
        }
        else
        {
            int cost = speedCosts[speedLevel];
            if (speedCostText != null) speedCostText.text = "$" + cost;
            if (speedUpgradeButton != null) speedUpgradeButton.interactable = currentMoney >= cost;
        }

        // Capacity UI
        int maxCapLv = GetMaxCapacityLevel();
        int curCap = (capacityValues != null && capacityValues.Length > 0)
            ? capacityValues[Mathf.Clamp(capacityLevel, 0, capacityValues.Length - 1)]
            : 0;

        if (capacityInfoText != null)
        {
            capacityInfoText.text = $"Stack Cap (Lv.{capacityLevel + 1}): {curCap}";
        }

        if (capacityLevel >= maxCapLv)
        {
            if (capacityCostText != null) capacityCostText.text = "MAX";
            if (capacityUpgradeButton != null) capacityUpgradeButton.interactable = false;
        }
        else
        {
            int cost = capacityCosts[capacityLevel];
            if (capacityCostText != null) capacityCostText.text = "$" + cost;
            if (capacityUpgradeButton != null) capacityUpgradeButton.interactable = currentMoney >= cost;
        }
    }

    private int GetMaxSpeedLevel()
    {
        int byVal = speedValues != null ? Mathf.Max(0, speedValues.Length - 1) : 0;
        int byCost = speedCosts != null ? speedCosts.Length : 0;
        return Mathf.Min(byVal, byCost);
    }

    private int GetMaxCapacityLevel()
    {
        int byVal = capacityValues != null ? Mathf.Max(0, capacityValues.Length - 1) : 0;
        int byCost = capacityCosts != null ? capacityCosts.Length : 0;
        return Mathf.Min(byVal, byCost);
    }
}
