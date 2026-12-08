using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn lên vùng Trigger trước HrTable (BoxCollider IsTrigger = true).
/// Bước vào sẽ mở HRPanel; bước ra tự đóng.
/// Quản lý thuê thêm Bot nhân viên (StaffAI) và nâng cấp tốc độ / sức chứa cho toàn bộ Bot.
/// </summary>
public class HRManager : MonoBehaviour
{
    [Header("Cài đặt Spawn Bot")]
    public GameObject staffPrefab;
    public Transform staffSpawnPoint;
    public Transform staffRestPoint;
    public DriveThruCounter driveThruCounter;

    [Header("Giao diện UI HRPanel")]
    public GameObject hrPanel;
    public Button closeButton;

    [Header("UI Thuê Bot (Hire Staff)")]
    public TextMeshProUGUI hireInfoText;
    public Button hireButton;
    public TextMeshProUGUI hireCostText;
    public int maxStaff = 4;
    public int[] hireCosts = new int[] { 100, 175, 250, 350 };

    [Header("UI Tốc độ Bot (Staff Speed)")]
    public TextMeshProUGUI speedInfoText;
    public Button speedUpgradeButton;
    public TextMeshProUGUI speedCostText;
    public float[] staffSpeedValues = new float[] { 3.5f, 4.5f, 5.5f, 6.5f };
    public int[] staffSpeedCosts = new int[] { 80, 150, 240 };

    [Header("UI Sức chứa Bot (Staff Capacity)")]
    public TextMeshProUGUI capacityInfoText;
    public Button capacityUpgradeButton;
    public TextMeshProUGUI capacityCostText;
    public int[] staffCapacityValues = new int[] { 2, 3, 4, 6 };
    public int[] staffCapacityCosts = new int[] { 80, 160, 260 };

    private readonly List<StaffAI> hiredStaff = new List<StaffAI>();
    private int staffSpeedLevel = 0;
    private int staffCapacityLevel = 0;
    private int lastShownMoney = -1;

    private void Start()
    {
        if (hireButton != null)
        {
            hireButton.onClick.AddListener(HireStaff);
        }
        if (speedUpgradeButton != null)
        {
            speedUpgradeButton.onClick.AddListener(UpgradeStaffSpeed);
        }
        if (capacityUpgradeButton != null)
        {
            capacityUpgradeButton.onClick.AddListener(UpgradeStaffCapacity);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePanel);
        }

        if (hrPanel != null)
        {
            hrPanel.SetActive(false);
        }

        RefreshUI();
    }

    private void Update()
    {
        if (hrPanel != null && hrPanel.activeSelf && MoneyManager.Instance != null)
        {
            if (MoneyManager.Instance.totalMoney != lastShownMoney)
            {
                RefreshUI();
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
        if (hrPanel != null)
        {
            hrPanel.SetActive(true);
            RefreshUI();
        }
    }

    public void ClosePanel()
    {
        if (hrPanel != null)
        {
            hrPanel.SetActive(false);
        }
    }

    public void HireStaff()
    {
        CleanupNullStaff();
        int cap = GetMaxHireCount();
        if (hiredStaff.Count >= cap || staffPrefab == null || MoneyManager.Instance == null) return;

        int cost = hireCosts[hiredStaff.Count];
        if (MoneyManager.Instance.totalMoney < cost) return;

        MoneyManager.Instance.AddMoney(-cost);
        SpawnOneBot();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSound();
        RefreshUI();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
    }

    private void SpawnOneBot()
    {
        if (staffPrefab == null) return;

        Vector3 spawnPos = staffSpawnPoint != null ? staffSpawnPoint.position : transform.position;
        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
        }

        GameObject botObj = Instantiate(staffPrefab, spawnPos, Quaternion.identity);
        StaffAI bot = botObj.GetComponent<StaffAI>();
        if (bot != null)
        {
            bot.Init(staffRestPoint != null ? staffRestPoint : staffSpawnPoint, driveThruCounter);
            bot.ApplyStats(GetCurrentStaffSpeed(), GetCurrentStaffCapacity());
            hiredStaff.Add(bot);
        }
        else
        {
            Debug.LogWarning("[HRManager] staffPrefab chưa gắn script StaffAI!", botObj);
        }
    }

    public void UpgradeStaffSpeed()
    {
        int maxLv = GetMaxSpeedLevel();
        if (staffSpeedLevel >= maxLv || MoneyManager.Instance == null) return;

        int cost = staffSpeedCosts[staffSpeedLevel];
        if (MoneyManager.Instance.totalMoney < cost) return;

        MoneyManager.Instance.AddMoney(-cost);
        staffSpeedLevel++;
        ApplyStatsToAllStaff();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSound();
        RefreshUI();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
    }

    public void UpgradeStaffCapacity()
    {
        int maxLv = GetMaxCapacityLevel();
        if (staffCapacityLevel >= maxLv || MoneyManager.Instance == null) return;

        int cost = staffCapacityCosts[staffCapacityLevel];
        if (MoneyManager.Instance.totalMoney < cost) return;

        MoneyManager.Instance.AddMoney(-cost);
        staffCapacityLevel++;
        ApplyStatsToAllStaff();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSound();
        RefreshUI();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
    }

    public void FillSaveData(out int savedStaffCount, out int savedSpeedLv, out int savedCapacityLv)
    {
        CleanupNullStaff();
        savedStaffCount = hiredStaff.Count;
        savedSpeedLv = staffSpeedLevel;
        savedCapacityLv = staffCapacityLevel;
    }

    public void LoadSavedState(int savedStaffCount, int savedSpeedLv, int savedCapacityLv)
    {
        staffSpeedLevel = Mathf.Clamp(savedSpeedLv, 0, GetMaxSpeedLevel());
        staffCapacityLevel = Mathf.Clamp(savedCapacityLv, 0, GetMaxCapacityLevel());

        CleanupNullStaff();
        int targetCount = Mathf.Clamp(savedStaffCount, 0, GetMaxHireCount());
        while (hiredStaff.Count < targetCount)
        {
            SpawnOneBot();
        }

        ApplyStatsToAllStaff();
        RefreshUI();
    }

    private void ApplyStatsToAllStaff()
    {
        CleanupNullStaff();
        float spd = GetCurrentStaffSpeed();
        int cap = GetCurrentStaffCapacity();

        for (int i = 0; i < hiredStaff.Count; i++)
        {
            hiredStaff[i].ApplyStats(spd, cap);
        }
    }

    public void RefreshUI()
    {
        CleanupNullStaff();
        int currentMoney = MoneyManager.Instance != null ? MoneyManager.Instance.totalMoney : 0;
        lastShownMoney = currentMoney;

        // 1. Hire Staff UI
        int maxHire = GetMaxHireCount();
        if (hireInfoText != null)
        {
            hireInfoText.text = $"Hire Staff: {hiredStaff.Count}/{maxHire}";
        }

        if (hiredStaff.Count >= maxHire)
        {
            if (hireCostText != null) hireCostText.text = "MAX";
            if (hireButton != null) hireButton.interactable = false;
        }
        else
        {
            int cost = hireCosts[hiredStaff.Count];
            if (hireCostText != null) hireCostText.text = "$" + cost;
            if (hireButton != null) hireButton.interactable = currentMoney >= cost;
        }

        // 2. Staff Speed UI
        int maxSpdLv = GetMaxSpeedLevel();
        float curSpd = GetCurrentStaffSpeed();
        if (speedInfoText != null)
        {
            speedInfoText.text = $"Staff Speed (Lv.{staffSpeedLevel + 1}): {curSpd:0.#}";
        }

        if (staffSpeedLevel >= maxSpdLv)
        {
            if (speedCostText != null) speedCostText.text = "MAX";
            if (speedUpgradeButton != null) speedUpgradeButton.interactable = false;
        }
        else
        {
            int cost = staffSpeedCosts[staffSpeedLevel];
            if (speedCostText != null) speedCostText.text = "$" + cost;
            if (speedUpgradeButton != null) speedUpgradeButton.interactable = currentMoney >= cost;
        }

        // 3. Staff Capacity UI
        int maxCapLv = GetMaxCapacityLevel();
        int curCap = GetCurrentStaffCapacity();
        if (capacityInfoText != null)
        {
            capacityInfoText.text = $"Staff Cap (Lv.{staffCapacityLevel + 1}): {curCap}";
        }

        if (staffCapacityLevel >= maxCapLv)
        {
            if (capacityCostText != null) capacityCostText.text = "MAX";
            if (capacityUpgradeButton != null) capacityUpgradeButton.interactable = false;
        }
        else
        {
            int cost = staffCapacityCosts[staffCapacityLevel];
            if (capacityCostText != null) capacityCostText.text = "$" + cost;
            if (capacityUpgradeButton != null) capacityUpgradeButton.interactable = currentMoney >= cost;
        }
    }

    private float GetCurrentStaffSpeed()
    {
        if (staffSpeedValues == null || staffSpeedValues.Length == 0) return 3.5f;
        return staffSpeedValues[Mathf.Clamp(staffSpeedLevel, 0, staffSpeedValues.Length - 1)];
    }

    private int GetCurrentStaffCapacity()
    {
        if (staffCapacityValues == null || staffCapacityValues.Length == 0) return 2;
        return staffCapacityValues[Mathf.Clamp(staffCapacityLevel, 0, staffCapacityValues.Length - 1)];
    }

    private int GetMaxHireCount()
    {
        int byCosts = hireCosts != null ? hireCosts.Length : 0;
        return Mathf.Min(maxStaff, byCosts);
    }

    private int GetMaxSpeedLevel()
    {
        int byVal = staffSpeedValues != null ? Mathf.Max(0, staffSpeedValues.Length - 1) : 0;
        int byCost = staffSpeedCosts != null ? staffSpeedCosts.Length : 0;
        return Mathf.Min(byVal, byCost);
    }

    private int GetMaxCapacityLevel()
    {
        int byVal = staffCapacityValues != null ? Mathf.Max(0, staffCapacityValues.Length - 1) : 0;
        int byCost = staffCapacityCosts != null ? staffCapacityCosts.Length : 0;
        return Mathf.Min(byVal, byCost);
    }

    private void CleanupNullStaff()
    {
        for (int i = hiredStaff.Count - 1; i >= 0; i--)
        {
            if (hiredStaff[i] == null) hiredStaff.RemoveAt(i);
        }
    }
}
