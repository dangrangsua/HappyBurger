using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý Lưu / Tải toàn bộ tiến trình game ra file JSON (Application.persistentDataPath/happyburger_save.json).
/// Tự động lưu khi xây/nâng cấp công trình, mua nâng cấp Player/HR, đổi tiền (mỗi 5s), tạm dừng hoặc thoát game.
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    [Header("Cài đặt Lưu game")]
    public bool enableSaveLoad = true;
    public float moneyAutoSaveInterval = 5f;

    [Serializable]
    public class BuildingSaveEntry
    {
        public string nodeId;
        public int level;
        public int remainingCost;
    }

    [Serializable]
    public class GameSaveData
    {
        public int totalMoney;
        public int currentStepIndex;
        public int currentLevel;
        public int currentLevelStars;
        public int totalStars;

        public int playerSpeedLevel;
        public int playerCapacityLevel;

        public int hiredStaffCount;
        public int staffSpeedLevel;
        public int staffCapacityLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();
    }

    private string CurrentSceneName => SceneManager.GetActiveScene().name;
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, $"happyburger_save_{CurrentSceneName}.json");
    private string LegacySaveFilePath => Path.Combine(Application.persistentDataPath, "happyburger_save.json");

    private int lastSavedMoney = -1;
    private float moneySaveTimer;
    private bool isResetting;
    private bool hasLoaded;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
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

    private void Update()
    {
        if (!enableSaveLoad || !hasLoaded || isResetting) return;
        if (MoneyManager.Instance == null) return;

        if (MoneyManager.Instance.totalMoney != lastSavedMoney)
        {
            moneySaveTimer += Time.deltaTime;
            if (moneySaveTimer >= moneyAutoSaveInterval)
            {
                moneySaveTimer = 0f;
                SaveGame();
            }
        }
    }

    private void HandleBuildingUpgraded(BuildingUpgrade node, int newLevel)
    {
        if (hasLoaded && !isResetting)
        {
            SaveGame();
        }
    }

    /// <summary>
    /// Được ProgressionManager gọi ngay sau khi đã đăng ký hết các BuildingUpgrade, trước khi mở ô bước đầu tiên.
    /// </summary>
    public bool TryLoadGame()
    {
        hasLoaded = true;
        string pathToLoad = SaveFilePath;

        // Tương thích file save cũ của Theme 1 (SampleScene) nếu có
        if (!File.Exists(pathToLoad) && CurrentSceneName == "SampleScene" && File.Exists(LegacySaveFilePath))
        {
            pathToLoad = LegacySaveFilePath;
        }

        if (!enableSaveLoad || !File.Exists(pathToLoad))
        {
            if (MoneyManager.Instance != null) lastSavedMoney = MoneyManager.Instance.totalMoney;
            return false;
        }

        try
        {
            string json = File.ReadAllText(pathToLoad);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null) return false;

            // 1. Tiền
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.SetMoney(data.totalMoney);
                lastSavedMoney = data.totalMoney;
            }

            // 2. Các công trình BuildingUpgrade (khôi phục cấp & số tiền đang nạp dở)
            if (data.buildings != null && data.buildings.Count > 0)
            {
                Dictionary<string, BuildingSaveEntry> map = new Dictionary<string, BuildingSaveEntry>();
                for (int i = 0; i < data.buildings.Count; i++)
                {
                    BuildingSaveEntry e = data.buildings[i];
                    if (e != null && !string.IsNullOrEmpty(e.nodeId) && !map.ContainsKey(e.nodeId))
                    {
                        map.Add(e.nodeId, e);
                    }
                }

                BuildingUpgrade[] allNodes = FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                HashSet<string> loadedIds = new HashSet<string>();
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < allNodes.Length; i++)
                    {
                        BuildingUpgrade node = allNodes[i];
                        if (node == null || string.IsNullOrEmpty(node.nodeId)) continue;
                        if (pass == 0 && !node.gameObject.activeInHierarchy) continue;
                        if (loadedIds.Contains(node.nodeId)) continue;

                        if (map.TryGetValue(node.nodeId, out BuildingSaveEntry saved))
                        {
                            node.LoadSavedState(saved.level, saved.remainingCost);
                            loadedIds.Add(node.nodeId);
                        }
                    }
                }
            }

            // 3. Tiến độ Level & Sao
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.LoadSavedProgress(
                    data.currentStepIndex,
                    data.currentLevel,
                    data.currentLevelStars,
                    data.totalStars
                );
            }

            // 4. Nâng cấp Player
            PlayerUpgradeManager playerUp = FindFirstObjectByType<PlayerUpgradeManager>(FindObjectsInactive.Include);
            if (playerUp != null)
            {
                playerUp.LoadSavedState(data.playerSpeedLevel, data.playerCapacityLevel);
            }

            // 5. Phòng HR & Số Bot đã thuê
            HRManager hr = FindFirstObjectByType<HRManager>(FindObjectsInactive.Include);
            if (hr != null)
            {
                hr.LoadSavedState(data.hiredStaffCount, data.staffSpeedLevel, data.staffCapacityLevel);
            }

            Debug.Log($"[SaveManager] Đã tải tiến trình từ {SaveFilePath} (Lv.{data.currentLevel}, ${data.totalMoney}, {data.hiredStaffCount} Bot).");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Không thể đọc file save: {ex.Message}");
            return false;
        }
    }

    public void SaveGame()
    {
        if (!enableSaveLoad || isResetting) return;

        try
        {
            GameSaveData data = new GameSaveData();

            if (MoneyManager.Instance != null)
            {
                data.totalMoney = MoneyManager.Instance.totalMoney;
                lastSavedMoney = data.totalMoney;
            }

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.FillSaveData(
                    out data.currentStepIndex,
                    out data.currentLevel,
                    out data.currentLevelStars,
                    out data.totalStars
                );
            }

            BuildingUpgrade[] allNodes = FindObjectsByType<BuildingUpgrade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            HashSet<string> savedIds = new HashSet<string>();
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < allNodes.Length; i++)
                {
                    BuildingUpgrade node = allNodes[i];
                    if (node == null || string.IsNullOrEmpty(node.nodeId)) continue;
                    if (pass == 0 && !node.gameObject.activeInHierarchy) continue;
                    if (savedIds.Contains(node.nodeId)) continue;

                    savedIds.Add(node.nodeId);
                    data.buildings.Add(new BuildingSaveEntry
                    {
                        nodeId = node.nodeId,
                        level = node.currentLevel,
                        remainingCost = node.RemainingCost
                    });
                }
            }

            PlayerUpgradeManager playerUp = FindFirstObjectByType<PlayerUpgradeManager>(FindObjectsInactive.Include);
            if (playerUp != null)
            {
                playerUp.FillSaveData(out data.playerSpeedLevel, out data.playerCapacityLevel);
            }

            HRManager hr = FindFirstObjectByType<HRManager>(FindObjectsInactive.Include);
            if (hr != null)
            {
                hr.FillSaveData(out data.hiredStaffCount, out data.staffSpeedLevel, out data.staffCapacityLevel);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Lỗi khi lưu game: {ex.Message}");
        }
    }

    /// <summary>
    /// Xóa file save của Scene/Theme hiện tại và tải lại màn chơi từ đầu (không ảnh hưởng các Theme khác).
    /// </summary>
    public void ResetSaveAndReloadScene()
    {
        isResetting = true;
        try
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
            if (CurrentSceneName == "SampleScene" && File.Exists(LegacySaveFilePath))
            {
                File.Delete(LegacySaveFilePath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Không thể xóa file save: {ex.Message}");
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && hasLoaded && !isResetting)
        {
            SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        if (hasLoaded && !isResetting)
        {
            SaveGame();
        }
    }
}
